namespace FootballSystem.Application;

using FootballSystem.Events;
using FootballSystem.Passes;
using FootballSystem.UI;
using FootballSystem.Utils;

using System;
using System.Linq;
using System.Threading.Tasks;

public class TurnstileClient
{
    private readonly FTS server;
    private readonly IUserInterface io;
    public int turnstileId { get; }

    public TurnstileClient(FTS server, IUserInterface io, int turnstileId = 1)
    {
        this.server = server;
        this.io = io;
        this.turnstileId = turnstileId;
    }

    public async Task startUseTicket()
    {
        ConsolePanes.log($"TurnstileClient.startUseTicket(turnstileId={turnstileId})");

        Match? match = server.selectEntryMatch();
        if (match == null) return;

        int? passId = io.requestScan();
        if (passId == null) return;

        (Pass? pass, Seat? seat, string? error) = server.validatePass(passId.Value, match.getId());
        if (pass == null || seat == null)
        {
            Console.WriteLine(error ?? "Access denied.");
            io.waitForEnter();
            return;
        }

        Console.WriteLine($"Pass ID:  {pass.id}");
        Console.WriteLine($"Match:    {match.getName()} ({DateFormat.format(match.getStartTimestamp())})");
        Console.WriteLine($"Seat:     {seat.id} (sector {seat.sector}, row {seat.row}, place {seat.column})");

        if (!unlock())
        {
            Console.WriteLine("Failed to unlock the turnstile.");
            io.waitForEnter();
            return;
        }

        Console.Write("Press Enter after passing through...");
        Console.ReadLine();

        if (!server.registerPassage(pass.id, match.getId()))
        {
            @lock();
            Console.WriteLine("Failed to mark the pass as used.");
            io.waitForEnter();
            return;
        }

        @lock();
        Console.WriteLine("Access granted.");
        io.waitForEnter();
        await Task.CompletedTask;
    }

    private bool unlock()
    {
        ConsolePanes.log($"TurnstileClient.unlock(turnstileId={turnstileId})");
        Task.Delay(300).GetAwaiter().GetResult();
        return true;
    }

    private bool @lock()
    {
        ConsolePanes.log($"TurnstileClient.lock(turnstileId={turnstileId})");
        Task.Delay(300).GetAwaiter().GetResult();
        return true;
    }
}
