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

public class EntryController : Controller
{
    private readonly PassRepository passRepo;
    private readonly EventRepository eventRepo;
    private readonly ITurnstileAdapter turnstiles;

    public EntryController(PassRepository passRepo, EventRepository eventRepo, ITurnstileAdapter turnstiles)
    {
        this.passRepo = passRepo;
        this.eventRepo = eventRepo;
        this.turnstiles = turnstiles;
    }

    public async Task startUseTicket()
    {
        ConsolePanes.log("EntryController.startUseTicket()");

        Match? match = selectEntryMatch();
        if (match == null) return;

        int? passId = requestScan();
        if (passId == null) return;

        Pass? pass = passRepo.getPassById(passId.Value);
        if (pass == null)
        {
            Console.WriteLine("Pass not found.");
            waitForEnter();
            return;
        }

        if (pass.isRefunded || !pass.checkAccess(match.getId()))
        {
            Console.WriteLine("Access denied: the pass is refunded, already used, or not valid for this match.");
            waitForEnter();
            return;
        }

        Seat? seat = match.stadiumMap.seats.FirstOrDefault(s => s.id == pass.seatId);
        if (seat == null)
        {
            Console.WriteLine("Seat not found on the stadium map.");
            waitForEnter();
            return;
        }

        Console.WriteLine($"Pass ID:  {pass.id}");
        Console.WriteLine($"Match:    {match.getName()} ({formatDate(match.getStartTimestamp())})");
        Console.WriteLine($"Seat:     {seat.id} (sector {seat.sector}, row {seat.row}, place {seat.column})");

        int turnstileId = readInt("Turnstile ID", 1);
        if (!unlockTurnstile(turnstileId))
        {
            Console.WriteLine("Failed to unlock the turnstile.");
            waitForEnter();
            return;
        }

        Console.Write("Press Enter after passing through...");
        Console.ReadLine();

        if (!pass.markUsed(match.getId()))
        {
            lockTurnstile(turnstileId);
            Console.WriteLine("Failed to mark the pass as used.");
            waitForEnter();
            return;
        }

        lockTurnstile(turnstileId);
        Console.WriteLine("Access granted.");
        waitForEnter();
    }

    private Match? selectEntryMatch()
    {
        ConsolePanes.log("EntryController.selectEntryMatch()");

        List<Match> matches = eventRepo.getAllMatches();
        ConsolePanes.clearMain();

        if (matches.Count == 0)
        {
            Console.WriteLine("No matches are available.");
            waitForEnter();
            return null;
        }

        Console.WriteLine("===== MATCHES =====");
        foreach (Match m in matches)
        {
            Console.WriteLine($"{m.getId()}. {m.getName()} ({formatDate(m.getStartTimestamp())})");
        }
        Console.WriteLine("===================");

        Console.Write("Select a match ID (or press Enter to cancel): ");
        string? input = Console.ReadLine();
        if (string.IsNullOrWhiteSpace(input)) return null;

        if (!int.TryParse(input, out int matchId))
        {
            Console.WriteLine("Invalid match ID.");
            waitForEnter();
            return null;
        }

        Match? match = eventRepo.findMatchById(matchId);
        if (match == null)
        {
            Console.WriteLine("Match not found.");
            waitForEnter();
        }

        return match;
    }

    public bool unlockTurnstile(int turnstileId)
    {
        ConsolePanes.log($"EntryController.unlockTurnstile(turnstileId={turnstileId})");
        return turnstiles.unlock(turnstileId);
    }

    public bool lockTurnstile(int turnstileId)
    {
        ConsolePanes.log($"EntryController.lockTurnstile(turnstileId={turnstileId})");
        return turnstiles.@lock(turnstileId);
    }
}
