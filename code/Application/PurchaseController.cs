namespace FootballSystem.Application;
using FootballSystem.Analytics;
using FootballSystem.Banking;
using FootballSystem.Events;
using FootballSystem.Passes;
using FootballSystem.Turnstiles;
using FootballSystem.UI;
using FootballSystem.Utils;

using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

public class PurchaseController
{
    private readonly IUserInterface io;

    private const int BookingTimeoutSeconds = 300;

    private readonly PassRepository passRepo;
    private readonly EventRepository eventRepo;
    private readonly IBankAdapter bank;
    private readonly EmailService emailService;

    public PurchaseController(PassRepository passRepo, EventRepository eventRepo,
        IBankAdapter bank, EmailService emailService, IUserInterface io)
    {
        this.io = io;
        this.passRepo = passRepo;
        this.eventRepo = eventRepo;
        this.bank = bank;
        this.emailService = emailService;
    }

    public async Task startPurchase()
    {
        ConsolePanes.log("PurchaseController.startPurchase()");

        List<Event> events = getAvailableEvents();
        if (events.Count == 0)
        {
            Console.WriteLine("No events are open for sale right now.");
            io.pause();
            return;
        }

        Event? ev = selectEvent(events);
        if (ev == null) return;

        bool? isSubscription = requestPurchaseType();
        if (isSubscription == null) return;

        PurchaseStrategy purchaseStrategy = isSubscription.Value
            ? new SubscriptionPurchaseStrategy()
            : new TicketPurchaseStrategy();

        Match? match = null;
        if (purchaseStrategy.needsMatchSelection())
        {
            match = selectMatch(ev);
            if (match == null) return;
        }

        List<Match> seasonMatches = purchaseStrategy.getMatches(ev, match);
        if (seasonMatches.Count == 0)
        {
            Console.WriteLine("No matches left in this season.");
            io.pause();
            return;
        }

        match ??= seasonMatches.First();

        StadiumMap? map = getSeatMap(match.getId());
        if (map == null)
        {
            Console.WriteLine("Seat map is not available.");
            io.pause();
            return;
        }

        string seatMapTitle = purchaseStrategy.getTitle(ev, match);

        int? seatId;
        for (; ; )
        {
            seatId = selectSeat(seatMapTitle, map, match);
            if (seatId == null) return;

            if (reserveSeats(seasonMatches, seatId.Value)) break;

            Console.WriteLine("This seat is already taken. The seat map has been updated.");
        }

        Seat? seat = map.seats.FirstOrDefault(s => s.id == seatId.Value);
        if (seat == null)
        {
            releaseSeats(seasonMatches, seatId.Value);
            return;
        }

        double price = purchaseStrategy.calculatePrice(seat, seasonMatches);

        if (!showPurchaseDetails(ev, match, seat, price, isSubscription.Value, seasonMatches.Count))
        {
            releaseSeats(seasonMatches, seatId.Value);
            Console.WriteLine("Purchase cancelled.");
            return;
        }

        string? email = requestEmail();
        if (email == null)
        {
            releaseSeats(seasonMatches, seatId.Value);
            Console.WriteLine("Purchase cancelled.");
            return;
        }

        string description = purchaseStrategy.getDescription(ev, match, seat);

        string? credentials = null;
        while (credentials == null)
        {
            if (!checkBooking(seasonMatches, seatId.Value))
            {
                Console.WriteLine("The seat reservation has expired, the purchase is cancelled.");
                io.pause();
                return;
            }

            credentials = await payByCard(description, price);

            if (credentials == null)
            {
                Console.WriteLine("Do you wish to retry the payment (y/N)?");
                if (Console.ReadLine() != "y")
                {
                    releaseSeats(seasonMatches, seatId.Value);
                    Console.WriteLine("Purchase cancelled.");
                    return;
                }
            }
        }

        Pass pass = purchaseStrategy.createPass(ev, seasonMatches, seat, price);

        pass.seatId = seat.id;
        pass.price = price;
        pass.email = email;
        pass.paymentMethod = PaymentType.Card;
        pass.paymentCredentials = credentials;
        passRepo.createPass(pass);
        pass.QRCode = generateQRCode(pass.id);

        foreach (Match m in seasonMatches)
        {
            ev.setSeatStatus(m.getId(), seatId.Value, SeatStatus.Sold);
        }

        showPurchaseConfirmation(pass);

        await sendTicketEmail(pass);

        io.pause();
    }

    public Event? selectEvent(List<Event> events)
    {
        ConsolePanes.log("PurchaseController.selectEvent(events)");

        for (; ; )
        {
            ConsolePanes.clearMain();
            Console.WriteLine("===== EVENTS OPEN FOR SALE =====");
            for (int i = 0; i < events.Count; i++)
            {
                Console.WriteLine($"{i + 1}. {events[i].getName()} ({DateFormat.format(events[i].getStartTimestamp())} - {DateFormat.format(events[i].getEndTimestamp())})");
            }
            Console.WriteLine("================================");

            Console.Write($"Select an event (1-{events.Count}), or press Enter to cancel: ");
            string? input = Console.ReadLine();
            if (string.IsNullOrWhiteSpace(input)) return null;

            if (int.TryParse(input, out int choice) && choice >= 1 && choice <= events.Count)
            {
                return events[choice - 1];
            }

            Console.WriteLine("Invalid selection.");
        }
    }

    public Match? selectMatch(Event ev)
    {
        ConsolePanes.log($"PurchaseController.selectMatch(eventId={ev.getId()})");

        int now = (int)DateTimeOffset.UtcNow.ToUnixTimeSeconds();
        List<Match> openMatches = ev.getAllMatches()
            .Where(m => m.getEndTimestamp() > now)
            .ToList();

        if (openMatches.Count == 0)
        {
            Console.WriteLine("No matches of this event are open for sale.");
            io.pause();
            return null;
        }

        for (; ; )
        {
            ConsolePanes.clearMain();
            Console.WriteLine($"===== MATCHES: {ev.getName()} =====");
            for (int i = 0; i < openMatches.Count; i++)
            {
                Console.WriteLine($"{i + 1}. {openMatches[i].getName()} ({DateFormat.format(openMatches[i].getStartTimestamp())})");
            }
            Console.WriteLine("===============================");

            Console.Write($"Select a match (1-{openMatches.Count}), or press Enter to cancel: ");
            string? input = Console.ReadLine();
            if (string.IsNullOrWhiteSpace(input)) return null;

            if (int.TryParse(input, out int choice) && choice >= 1 && choice <= openMatches.Count)
            {
                return openMatches[choice - 1];
            }

            Console.WriteLine("Invalid selection.");
        }
    }

    public int? selectSeat(string title, StadiumMap map, Match match)
    {
        ConsolePanes.log($"PurchaseController.selectSeat(title={title}, matchId={match.getId()})");

        for (; ; )
        {
            ConsolePanes.clearMain();
            Console.WriteLine($"===== SEAT MAP: {map.name} ({title}) =====");
            foreach (Seat s in map.seats)
            {
                string status = match.seatStatuses.GetValueOrDefault(s.id, SeatStatus.Free) switch
                {
                    SeatStatus.Free => "free",
                    SeatStatus.Booked => "booked",
                    SeatStatus.Sold => "sold",
                    _ => "blocked",
                };
                Console.WriteLine($"Seat {s.id,3} | sector {s.sector}, row {s.row}, place {s.column} | {s.price,8:F2} | {status}");
            }
            Console.WriteLine("================================");

            Console.Write("Enter a seat ID to pick (or press Enter to cancel): ");
            string? input = Console.ReadLine();
            if (string.IsNullOrWhiteSpace(input)) return null;

            if (int.TryParse(input, out int seatId) && map.seats.Any(s => s.id == seatId))
            {
                return seatId;
            }

            Console.WriteLine("Invalid seat ID.");
        }
    }

    public bool? requestPurchaseType()
    {
        ConsolePanes.log("PurchaseController.requestPurchaseType()");

        ConsolePanes.clearMain();
        Console.WriteLine("What do you wish to buy?");
        Console.WriteLine("1. A ticket for a match");
        Console.WriteLine("2. A subscription for the season");
        Console.Write("> ");

        switch (Console.ReadLine())
        {
            case "1":
                return false;
            case "2":
                return true;
            default:
                return null;
        }
    }

    public bool showPurchaseDetails(Event ev, Match match, Seat seat, double price, bool isSubscription, int matchCount)
    {
        ConsolePanes.log($"PurchaseController.showPurchaseDetails(price={price:F2}, isSubscription={isSubscription})");

        ConsolePanes.clearMain();
        Console.WriteLine("===== PURCHASE DETAILS =====");
        Console.WriteLine($"Event:          {ev.getName()}");
        Console.WriteLine(isSubscription
            ? $"Subscription:   all {matchCount} matches of the season"
            : $"Match:          {match.getName()} ({DateFormat.format(match.getStartTimestamp())})");
        Console.WriteLine($"Seat:           {seat.id} (sector {seat.sector}, row {seat.row}, place {seat.column})");
        Console.WriteLine($"Total price:    {price:F2}");
        Console.WriteLine("============================");
        Console.Write("Proceed with the purchase (y/N)? ");
        return Console.ReadLine() == "y";
    }

    public string? requestEmail()
    {
        ConsolePanes.log("PurchaseController.requestEmail()");

        for (; ; )
        {
            Console.Write("Enter your email for the e-pass and the receipt (or press Enter to cancel): ");
            string? input = Console.ReadLine();
            if (string.IsNullOrWhiteSpace(input)) return null;

            string email = input.Trim();
            if (isValidEmail(email)) return email;

            Console.WriteLine("The email address is invalid, please try again.");
        }
    }

    public async Task<string?> payByCard(string description, double amount)
    {
        ConsolePanes.log($"PurchaseController.payByCard(description={description}, amount={amount:F2})");

        string? url;
        try
        {
            url = await bank.startPurchase(description, amount);
        }
        catch (Exception ex)
        {
            Console.WriteLine($"Bank error: {ex.Message}");
            return null;
        }

        if (url == null)
        {
            Console.WriteLine("Card payment is temporarily unavailable.");
            return null;
        }

        Console.WriteLine("Complete the payment on the bank page:");
        Console.WriteLine(url);
        string status = await bank.confirmPurchase(url);

        if (status != "success")
        {
            Console.WriteLine("The bank declined the payment.");
            return null;
        }

        return transactionId(url);
    }

    public async Task sendTicketEmail(Pass pass)
    {
        ConsolePanes.log($"PurchaseController.sendTicketEmail(passId={pass.id})");
        string text = purchaseText(pass) + "\n" + receiptText(pass);
        await emailService.sendEmail(pass.email, text);
    }

    public void showPurchaseConfirmation(Pass pass)
    {
        ConsolePanes.log($"PurchaseController.showPurchaseConfirmation(passId={pass.id})");
        Console.WriteLine("===== PURCHASE CONFIRMED =====");
        Console.WriteLine(purchaseText(pass));
        Console.WriteLine("==============================");
    }

    private bool reserveSeats(List<Match> matches, int seatId)
    {
        ConsolePanes.log($"PurchaseController.reserveSeats(seatId={seatId})");
        foreach (Match match in matches)
        {
            if (!eventRepo.reserveSeat(match.getId(), seatId, BookingTimeoutSeconds))
            {
                return false;
            }
        }
        return true;
    }

    private void releaseSeats(List<Match> matches, int seatId)
    {
        ConsolePanes.log($"PurchaseController.releaseSeats(seatId={seatId})");
        foreach (Match match in matches)
        {
            eventRepo.releaseSeat(match.getId(), seatId);
        }
    }

    private bool checkBooking(List<Match> matches, int seatId)
    {
        ConsolePanes.log($"PurchaseController.checkBooking(seatId={seatId})");
        foreach (Match match in matches)
        {
            if (!eventRepo.checkBooking(match.getId(), seatId))
            {
                return false;
            }
        }
        return true;
    }

    protected static string transactionId(string url)
    {
        ConsolePanes.log($"PurchaseController.transactionId(url={url})");
        string id = url.TrimEnd('/').Split('/').Last();
        return string.IsNullOrEmpty(id) ? url : id;
    }

    protected static string generateQRCode(int passId)
    {
        ConsolePanes.log($"PurchaseController.generateQRCode(passId={passId})");
        return $"FTS-{passId}-{Guid.NewGuid():N}";
    }

    protected static string purchaseText(Pass pass)
    {
        ConsolePanes.log($"PurchaseController.purchaseText(passId={pass.id})");
        string text = "Electronic pass\n" +
            $"Pass ID:    {pass.id}\n" +
            $"Type:       {pass.GetType().Name}\n" +
            $"Seat ID:    {pass.seatId}\n" +
            $"Price:      {pass.price:F2}\n" +
            $"QR code:    {pass.QRCode}";

        if (pass is Ticket ticket) text += $"\nMatch ID:   {ticket.matchId}";
        if (pass is Subscription subscription) text += $"\nSeason:     {DateFormat.format(subscription.startTimestamp)} - {DateFormat.format(subscription.endTimestamp)}";

        return text;
    }

    protected static string receiptText(Pass pass)
    {
        ConsolePanes.log($"PurchaseController.receiptText(passId={pass.id})");
        return "E-RECEIPT\n" +
            $"Pass ID:         {pass.id}\n" +
            $"Paid:            {pass.price:F2}\n" +
            $"Payment method:  {pass.paymentMethod}";
    }

    protected static bool isValidEmail(string email)
    {
        ConsolePanes.log($"PurchaseController.isValidEmail(email={email})");
        int at = email.IndexOf('@');
        return at > 0
            && email.IndexOf('@', at + 1) == -1
            && email.IndexOf('.', at + 1) > at + 1
            && email[^1] != '.';
    }

    public List<Event> getAvailableEvents()
    {
        ConsolePanes.log("PurchaseController.getAvailableEvents()");
        int now = (int)DateTimeOffset.UtcNow.ToUnixTimeSeconds();
        return eventRepo.getAllEvents().Where(e => e.getEndTimestamp() > now).ToList();
    }

    public StadiumMap? getSeatMap(int matchId)
    {
        ConsolePanes.log($"PurchaseController.getSeatMap(matchId={matchId})");
        Match? match = eventRepo.findMatchById(matchId);
        return match?.stadiumMap.clone();
    }
}
