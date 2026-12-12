namespace FootballSystem.Application;
using FootballSystem.Analytics;
using FootballSystem.Banking;
using FootballSystem.Events;
using FootballSystem.Passes;
using FootballSystem.Turnstiles;
using FootballSystem.UI;

using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

public class RefundController
{
    private readonly IUserInterface io;

    private readonly PassRepository passRepo;
    private readonly EventRepository eventRepo;
    private readonly IBankAdapter bank;
    private readonly EmailService emailService;

    public RefundController(PassRepository passRepo, EventRepository eventRepo,
        IBankAdapter bank, EmailService emailService, IUserInterface io)
    {
        this.io = io;
        this.passRepo = passRepo;
        this.eventRepo = eventRepo;
        this.bank = bank;
        this.emailService = emailService;
    }

    public async Task startRefund()
    {
        ConsolePanes.log("RefundController.startRefund()");

        int? passId = io.requestScan();
        if (passId == null) return;

        bool refundAllowed = passRepo.checkRefundEligibility(passId.Value);
        while (!refundAllowed)
        {
            Console.WriteLine("Refund isn't allowed, do you wish to scan some other pass (y/N)?");
            if (Console.ReadLine() != "y") return;
            passId = io.requestScan();
            if (passId == null) return;
            refundAllowed = passRepo.checkRefundEligibility(passId.Value);
        }

        Pass? pass = passRepo.getPassById(passId.Value);
        if (pass == null) { Console.WriteLine("Pass not found."); return; }
        if (pass.price <= 0) { Console.WriteLine("No refundable amount on this pass."); return; }

        if (!showRefundDetails(pass)) { Console.WriteLine("Refund cancelled."); return; }

        bool refunded;
        switch (pass.paymentMethod)
        {
            case PaymentType.Card:
                refunded = await refundToCard(pass);
                if (!refunded)
                {
                    Console.WriteLine("Failed to refund to card. Do you wish to receive it in cash (y/N)?");
                    if (Console.ReadLine() != "y") return;
                    refunded = await refundWithCash(pass);
                }
                break;

            case PaymentType.Cash:
                refunded = await refundWithCash(pass);
                break;

            default:
                Console.WriteLine("Unknown payment method. Do you wish to receive the refund in cash (y/N)?");
                if (Console.ReadLine() != "y") return;
                refunded = await refundWithCash(pass);
                break;
        }

        if (!refunded) { Console.WriteLine("Refund failed."); return; }

        if (!passRepo.refund(pass.id))
            Console.WriteLine("Warning: this pass was already marked as refunded.");

        RefundStrategy refundStrategy = pass is Subscription
            ? new SubscriptionRefundStrategy()
            : new TicketRefundStrategy();
        refundStrategy.releaseSeats(pass, eventRepo);

        await giveReceipt(pass);
        io.waitForEnter();
    }

    public bool showRefundDetails(Pass pass)
    {
        ConsolePanes.log($"RefundController.showRefundDetails(passId={pass.id})");

        ConsolePanes.clearMain();
        Console.WriteLine("===== REFUND DETAILS =====");
        Console.WriteLine($"Pass ID:          {pass.id}");
        Console.WriteLine($"Type:             {pass.GetType().Name}");
        Console.WriteLine($"Seat ID:          {pass.seatId}");
        Console.WriteLine($"Refund amount:    {pass.price:F2}");
        Console.WriteLine($"Payment method:   {pass.paymentMethod}");
        Console.WriteLine($"Already refunded: {pass.isRefunded}");
        Console.WriteLine("==========================");
        Console.Write("Proceed with the refund (y/N)? ");
        return Console.ReadLine() == "y";
    }

    public async Task<bool> refundToCard(Pass pass)
    {
        ConsolePanes.log($"RefundController.refundToCard(passId={pass.id})");

        if (string.IsNullOrEmpty(pass.paymentCredentials))
        {
            Console.WriteLine("No card credentials on this pass.");
            return false;
        }

        Console.WriteLine($"Refunding {pass.price:F2} to card...");
        try { return await bank.refund(pass.paymentCredentials, "", pass.price); }
        catch (Exception ex) { Console.WriteLine($"Card refund error: {ex.Message}"); return false; }
    }

    public async Task<bool> refundWithCash(Pass pass)
    {
        ConsolePanes.log($"RefundController.refundWithCash(passId={pass.id})");

        Console.WriteLine($"Please hand {pass.price:F2} to the customer.");
        await Task.Delay(500);
        Console.WriteLine("Cash refund completed.");
        return true;
    }

    public async Task giveReceipt(Pass pass)
    {
        ConsolePanes.log($"RefundController.giveReceipt(passId={pass.id})");

        string text = "Ticket for a refund\n" + $"Refunded: {pass.price:F2}";
        await Task.WhenAll(emailService.sendEmail(pass.email, text), printReceipt(text));
    }

    private async Task<bool> printReceipt(string text)
    {
        ConsolePanes.log("RefundController.printReceipt()");

        Console.WriteLine("Printing a receipt...");
        await Task.Delay(2000);
        Console.WriteLine("===== RECEIPT =====");
        Console.WriteLine(text);
        Console.WriteLine("===================");
        return true;
    }
}
