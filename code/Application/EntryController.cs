namespace FootballSystem.Application;
using FootballSystem.Analytics;
using FootballSystem.Banking;
using FootballSystem.Events;
using FootballSystem.Passes;
using FootballSystem.UI;
using FootballSystem.Utils;

using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

public class EntryController
{
    private readonly IUserInterface io;

    private readonly PassRepository passRepo;
    private readonly EventRepository eventRepo;

    public EntryController(PassRepository passRepo, EventRepository eventRepo, IUserInterface io)
    {
        this.io = io;
        this.passRepo = passRepo;
        this.eventRepo = eventRepo;
    }

    public Match? selectEntryMatch()
    {
        ConsolePanes.log("EntryController.selectEntryMatch()");

        List<Match> matches = eventRepo.getAllMatches();
        ConsolePanes.clearMain();

        if (matches.Count == 0)
        {
            Console.WriteLine("No matches are available.");
            io.waitForEnter();
            return null;
        }

        Console.WriteLine("===== MATCHES =====");
        foreach (Match m in matches)
        {
            Console.WriteLine($"{m.getId()}. {m.getName()} ({DateFormat.format(m.getStartTimestamp())})");
        }
        Console.WriteLine("===================");

        Console.Write("Select a match ID (or press Enter to cancel): ");
        string? input = Console.ReadLine();
        if (string.IsNullOrWhiteSpace(input)) return null;

        if (!int.TryParse(input, out int matchId))
        {
            Console.WriteLine("Invalid match ID.");
            io.waitForEnter();
            return null;
        }

        Match? match = eventRepo.findMatchById(matchId);
        if (match == null)
        {
            Console.WriteLine("Match not found.");
            io.waitForEnter();
        }

        return match;
    }

    public (Pass? pass, Seat? seat, string? error) validatePass(int passId, int matchId)
    {
        ConsolePanes.log($"EntryController.validatePass(passId={passId}, matchId={matchId})");

        Pass? pass = passRepo.getPassById(passId);
        if (pass == null)
            return (null, null, "Pass not found.");

        Match? match = eventRepo.findMatchById(matchId);
        if (match == null)
            return (null, null, "Match not found.");

        if (pass.isRefunded || !pass.checkAccess(matchId))
            return (null, null, "Access denied: the pass is refunded, already used, or not valid for this match.");

        Seat? seat = match.stadiumMap.seats.FirstOrDefault(s => s.id == pass.seatId);
        if (seat == null)
            return (null, null, "Seat not found on the stadium map.");

        return (pass, seat, null);
    }

    public bool registerPassage(int passId, int matchId)
    {
        ConsolePanes.log($"EntryController.registerPassage(passId={passId}, matchId={matchId})");

        Pass? pass = passRepo.getPassById(passId);
        if (pass == null) return false;
        return pass.markUsed(matchId);
    }
}
