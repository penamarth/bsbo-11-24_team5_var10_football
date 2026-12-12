namespace FootballSystem.Application;
using FootballSystem.Analytics;
using FootballSystem.Banking;
using FootballSystem.Events;
using FootballSystem.Passes;
using FootballSystem.Turnstiles;
using FootballSystem.UI;

using System;
using System.Threading.Tasks;

public class FTS : AnalyticsSubject
{
    private readonly EntryController entryController;
    private readonly PurchaseController purchaseController;
    private readonly RefundController refundController;
    private readonly AnalyticsController analyticsController;
    private readonly EventController eventController;

    public FTS(PassRepository passRepo, EventRepository eventRepo, IBankAdapter bank,
        ITurnstileAdapter turnstiles, EmailService emailService)
    {
        ConsolePanes.log("FTS.create()");
        IUserInterface io = new ConsoleIO();
        entryController = new(passRepo, eventRepo, turnstiles, io);
        purchaseController = new(passRepo, eventRepo, bank, emailService, io);
        refundController = new(passRepo, eventRepo, bank, emailService, io);
        analyticsController = new(eventRepo, passRepo, io);
        eventController = new(eventRepo, io);
    }

    public Task startUseTicket()
    {
        ConsolePanes.log("FTS.startUseTicket()");
        return entryController.startUseTicket();
    }

    public Task startPurchase()
    {
        ConsolePanes.log("FTS.startPurchase()");
        return purchaseController.startPurchase();
    }

    public Task startRefund()
    {
        ConsolePanes.log("FTS.startRefund()");
        return refundController.startRefund();
    }

    public void runAnalytics()
    {
        ConsolePanes.log("FTS.runAnalytics()");
        analyticsController.runAnalytics();
    }

    public void manageEvents()
    {
        ConsolePanes.log("FTS.manageEvents()");
        eventController.manageEvents();
    }

    public async Task run()
    {
        ConsolePanes.log("FTS.run()");

        KSO kso = new(this);
        TurnstileClient turnstile = new(this, 1);

        string msg = "1-5";
        for (; ; )
        {
            ConsolePanes.clearMain();

            Console.WriteLine("1. Use a ticket");
            Console.WriteLine("2. Buy a ticket");
            Console.WriteLine("3. Refund a ticket");
            Console.WriteLine("4. View analytics");
            Console.WriteLine("5. Manage events");

            Console.Write($"{msg}> ");
            msg = "1-5";

            string? ans = Console.ReadLine();
            switch (ans)
            {
                case "1":
                    await turnstile.startUseTicket();
                    break;
                case "2":
                    await kso.startPurchase();
                    break;
                case "3":
                    await kso.startRefund();
                    break;
                case "4":
                    kso.runAnalytics();
                    break;
                case "5":
                    manageEvents();
                    break;
                default:
                    msg = "Only digits between 1-5";
                    break;
            }
        }
    }

    public void attach(AnalyticsObserver o)
    {
        ConsolePanes.log($"FTS.attach(o={o.GetType().Name})");
        analyticsController.attach(o);
    }

    public void detach(AnalyticsObserver o)
    {
        ConsolePanes.log($"FTS.detach(o={o.GetType().Name})");
        analyticsController.detach(o);
    }

    public void notifyObservers(int eventId)
    {
        ConsolePanes.log($"FTS.notifyObservers(eventId={eventId})");
        analyticsController.notifyObservers(eventId);
    }
}
