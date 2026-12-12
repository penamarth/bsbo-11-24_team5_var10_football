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

public class EventController
{
    private readonly IUserInterface io;

    private readonly EventRepository eventRepo;

    public EventController(EventRepository eventRepo, IUserInterface io)
    {
        this.io = io;
        this.eventRepo = eventRepo;
    }

    public void manageEvents()
    {
        ConsolePanes.log("EventController.manageEvents()");

        string msg = "";
        for (; ; )
        {
            ConsolePanes.clearMain();
            if (msg.Length > 0)
            {
                Console.WriteLine(msg);
                msg = "";
            }

            Console.WriteLine("===== EVENT MANAGEMENT =====");
            Console.WriteLine("1. Show events and matches");
            Console.WriteLine("2. Create an event or subevent");
            Console.WriteLine("3. Update an event or subevent");
            Console.WriteLine("4. Delete an event or subevent");
            Console.WriteLine("5. Create a match");
            Console.WriteLine("6. Update a match");
            Console.WriteLine("7. Delete a match");
            Console.WriteLine("8. Stadium maps");
            Console.WriteLine("9. Change a seat status");
            Console.WriteLine("0. Back");
            Console.Write("> ");

            switch (Console.ReadLine())
            {
                case "1":
                    showEvents();
                    break;
                case "2":
                    createEvent();
                    break;
                case "3":
                    updateEvent();
                    break;
                case "4":
                    deleteEvent();
                    break;
                case "5":
                    createMatch();
                    break;
                case "6":
                    updateMatch();
                    break;
                case "7":
                    deleteMatch();
                    break;
                case "8":
                    manageStadiumMaps();
                    break;
                case "9":
                    updateSeat();
                    break;
                case "0":
                    return;
                default:
                    msg = "Only digits between 0-9";
                    break;
            }
        }
    }

    public void showEvents()
    {
        ConsolePanes.log("EventController.showEvents()");
        ConsolePanes.clearMain();

        List<Event> events = eventRepo.getEvents();
        if (events.Count == 0)
        {
            Console.WriteLine("No events are available.");
        }

        foreach (Event e in events)
        {
            printEventTree(e, 0);
        }

        io.waitForEnter();
    }

    public Event? createEvent()
    {
        ConsolePanes.log("EventController.createEvent()");
        ConsolePanes.clearMain();

        Console.Write("Event name: ");
        string? name = Console.ReadLine();
        if (string.IsNullOrWhiteSpace(name))
        {
            return null;
        }

        List<Event> events = eventRepo.getAllEvents();
        if (events.Count > 0)
        {
            Console.WriteLine("Existing events (enter an ID to create a subevent):");
            foreach (Event root in eventRepo.getEvents())
            {
                printEventOptions(root, 0);
            }
        }

        Console.Write("Parent event ID (blank for a root event): ");
        string? parentInput = Console.ReadLine();
        int? parentId = null;
        if (!string.IsNullOrWhiteSpace(parentInput))
        {
            if (!int.TryParse(parentInput.Trim(), out int parsedParentId)
                || eventRepo.findEventById(parsedParentId) == null)
            {
                Console.WriteLine("Parent event not found.");
                io.waitForEnter();
                return null;
            }
            parentId = parsedParentId;
        }

        int start = io.readTimestamp("Start (yyyy-MM-dd HH:mm)", defaultStartTimestamp());
        int end = io.readTimestamp("End (yyyy-MM-dd HH:mm)", defaultEventEndTimestamp(start));
        if (end <= start)
        {
            Console.WriteLine("The end must be after the start.");
            io.waitForEnter();
            return null;
        }

        Event created = new(0, name.Trim(), start, end);
        if (!eventRepo.createEvent(created, parentId))
        {
            Console.WriteLine("Parent event not found.");
            io.waitForEnter();
            return null;
        }

        Console.WriteLine($"{(parentId.HasValue ? "Subevent" : "Event")} created with ID {created.getId()}.");
        io.waitForEnter();
        return created;
    }

    public void manageStadiumMaps()
    {
        ConsolePanes.log("EventController.manageStadiumMaps()");

        string msg = "";
        for (; ; )
        {
            ConsolePanes.clearMain();
            if (msg.Length > 0)
            {
                Console.WriteLine(msg);
                msg = "";
            }

            Console.WriteLine("===== STADIUM MAP MANAGEMENT =====");
            Console.WriteLine("1. Show stadium maps");
            Console.WriteLine("2. Create a stadium map");
            Console.WriteLine("3. Apply price patterns");
            Console.WriteLine("0. Back");
            Console.Write("> ");

            switch (Console.ReadLine())
            {
                case "1":
                    showStadiumMaps();
                    break;
                case "2":
                    createStadiumMap();
                    break;
                case "3":
                    editStadiumMapPrices();
                    break;
                case "0":
                    return;
                default:
                    msg = "Only digits between 0-3";
                    break;
            }
        }
    }

    public void showStadiumMaps()
    {
        ConsolePanes.log("EventController.showStadiumMaps()");
        ConsolePanes.clearMain();

        List<StadiumMap> maps = eventRepo.getStadiumMaps();
        if (maps.Count == 0)
        {
            Console.WriteLine("No stadium maps are available.");
        }
        else
        {
            foreach (StadiumMap map in maps)
            {
                int firstSeatId = map.seats.Count == 0 ? 0 : map.seats.Min(s => s.id);
                int lastSeatId = map.seats.Count == 0 ? 0 : map.seats.Max(s => s.id);
                double minPrice = map.seats.Count == 0 ? 0 : map.seats.Min(s => s.price);
                double maxPrice = map.seats.Count == 0 ? 0 : map.seats.Max(s => s.price);
                Console.WriteLine($"Map {map.id}: {map.name} ({map.seats.Count} seats, IDs {firstSeatId}-{lastSeatId}, prices {minPrice:F0}-{maxPrice:F0}, {map.turnstiles.Count} turnstiles)");
            }
        }

        io.waitForEnter();
    }

    public void editStadiumMapPrices()
    {
        ConsolePanes.log("EventController.editStadiumMapPrices()");
        StadiumMap? map = selectStadiumMap(false);
        if (map == null)
        {
            return;
        }

        ConsolePanes.clearMain();
        Console.WriteLine($"===== SEAT PRICES: {map.name} =====");
        double minPrice = map.seats.Count == 0 ? 0 : map.seats.Min(s => s.price);
        double maxPrice = map.seats.Count == 0 ? 0 : map.seats.Max(s => s.price);
        Console.WriteLine($"Current prices: {minPrice:F0}-{maxPrice:F0}");
        readAndApplyPricePatterns(map);
        Console.WriteLine("Prices updated.");
        io.waitForEnter();
    }

    public StadiumMap? createStadiumMap()
    {
        ConsolePanes.log("EventController.createStadiumMap()");
        ConsolePanes.clearMain();

        Console.Write("Stadium map name: ");
        string? name = Console.ReadLine();
        if (string.IsNullOrWhiteSpace(name))
        {
            return null;
        }

        int sectorCount = Math.Max(1, io.readInt("Number of sectors", 2));
        StadiumMap map = new();
        map.name = name.Trim();

        for (int sector = 1; sector <= sectorCount; sector++)
        {
            int rowCount = Math.Max(1, io.readInt($"Rows in sector {sector}", 4));
            int seatsPerRow = Math.Max(1, io.readInt($"Seats per row in sector {sector}", 8));
            for (int row = 1; row <= rowCount; row++)
            {
                for (int column = 1; column <= seatsPerRow; column++)
                {
                    map.seats.Add(new Seat(0, sector, row, column, 0));
                }
            }
        }

        double basePrice = Math.Max(0, io.readDouble("Base seat price", 1000));
        foreach (Seat seat in map.seats)
        {
            seat.price = basePrice;
        }

        readAndApplyPricePatterns(map);

        map.turnstiles.Add(1);
        eventRepo.createStadiumMap(map);
        Console.WriteLine($"Stadium map created with ID {map.id} ({map.seats.Count} seats).");
        return map;
    }

    public StadiumMap? selectStadiumMap(bool allowCreate = true)
    {
        ConsolePanes.log($"EventController.selectStadiumMap(allowCreate={allowCreate})");

        for (; ; )
        {
            List<StadiumMap> maps = eventRepo.getStadiumMaps();
            ConsolePanes.clearMain();
            Console.WriteLine("===== SELECT STADIUM MAP =====");
            if (maps.Count == 0)
            {
                Console.WriteLine("No stadium maps are available.");
            }

            foreach (StadiumMap availableMap in maps)
            {
                Console.WriteLine($"{availableMap.id}. {availableMap.name} ({availableMap.seats.Count} seats)");
            }

            if (allowCreate)
            {
                Console.WriteLine("0. Create a new stadium map");
            }
            Console.Write("Select a stadium map ID (or press Enter to cancel): ");
            string? input = Console.ReadLine();
            if (string.IsNullOrWhiteSpace(input))
            {
                return null;
            }

            if (!int.TryParse(input, out int mapId))
            {
                Console.WriteLine("Invalid stadium map ID.");
                io.waitForEnter();
                continue;
            }

            if (allowCreate && mapId == 0)
            {
                StadiumMap? created = createStadiumMap();
                if (created != null)
                {
                    return created;
                }
                continue;
            }

            StadiumMap? map = eventRepo.findStadiumMapById(mapId);
            if (map == null)
            {
                Console.WriteLine("Stadium map not found.");
                io.waitForEnter();
                continue;
            }

            return map;
        }
    }

    public Match? createMatch()
    {
        ConsolePanes.log("EventController.createMatch()");
        ConsolePanes.clearMain();

        List<Event> events = eventRepo.getAllEvents();
        if (events.Count == 0)
        {
            Console.WriteLine("Create an event first.");
            io.waitForEnter();
            return null;
        }

        foreach (Event root in eventRepo.getEvents())
        {
            printEventOptions(root, 0);
        }

        Event? ev = eventRepo.findEventById(io.readInt("Event ID", events[0].getId()));
        if (ev == null)
        {
            Console.WriteLine("Event not found.");
            io.waitForEnter();
            return null;
        }

        Console.Write("Match name: ");
        string? name = Console.ReadLine();
        if (string.IsNullOrWhiteSpace(name))
        {
            return null;
        }

        double coefficient = io.readDouble("Price coefficient", 1.0);
        int start = io.readTimestamp("Start (yyyy-MM-dd HH:mm)", defaultStartTimestamp());
        int end = io.readTimestamp("End (yyyy-MM-dd HH:mm)", defaultMatchEndTimestamp(start));
        if (end <= start)
        {
            Console.WriteLine("The end must be after the start.");
            io.waitForEnter();
            return null;
        }

        StadiumMap? selectedMap = selectStadiumMap();
        if (selectedMap == null)
        {
            Console.WriteLine("Match creation cancelled.");
            io.waitForEnter();
            return null;
        }

        StadiumMap map = selectedMap.clone();
        Match created = new(0, name.Trim(), coefficient, map, start, end);
        eventRepo.createMatch(ev.getId(), created);
        Console.WriteLine($"Match created with ID {created.getId()}.");
        io.waitForEnter();
        return created;
    }

    public bool updateEvent()
    {
        ConsolePanes.log("EventController.updateEvent()");
        ConsolePanes.clearMain();

        List<Event> events = eventRepo.getAllEvents();
        if (events.Count == 0)
        {
            Console.WriteLine("No events are available.");
            io.waitForEnter();
            return false;
        }

        foreach (Event root in eventRepo.getEvents())
        {
            printEventOptions(root, 0);
        }

        Event? current = eventRepo.findEventById(io.readInt("Event ID", events[0].getId()));
        if (current == null)
        {
            Console.WriteLine("Event not found.");
            io.waitForEnter();
            return false;
        }

        string name = io.readText("New name", current.getName());
        int start = io.readTimestamp("New start (yyyy-MM-dd HH:mm)", current.getStartTimestamp());
        int end = io.readTimestamp("New end (yyyy-MM-dd HH:mm)", current.getEndTimestamp());
        if (end <= start)
        {
            Console.WriteLine("The end must be after the start.");
            io.waitForEnter();
            return false;
        }

        Event updated = new(current.getId(), name, start, end);
        bool result = eventRepo.updateEvent(current.getId(), updated);
        Console.WriteLine(result ? "Event updated." : "Event update failed.");
        io.waitForEnter();
        return result;
    }

    public bool updateMatch()
    {
        ConsolePanes.log("EventController.updateMatch()");
        ConsolePanes.clearMain();

        List<Match> matches = eventRepo.getAllMatches();
        if (matches.Count == 0)
        {
            Console.WriteLine("No matches are available.");
            io.waitForEnter();
            return false;
        }

        foreach (Match m in matches)
        {
            Console.WriteLine($"{m.getId()}. {m.getName()}");
        }

        Match? current = eventRepo.findMatchById(io.readInt("Match ID", matches[0].getId()));
        if (current == null)
        {
            Console.WriteLine("Match not found.");
            io.waitForEnter();
            return false;
        }

        string name = io.readText("New name", current.getName());
        double coefficient = io.readDouble("New price coefficient", current.priceCoefficient);
        int start = io.readTimestamp("New start (yyyy-MM-dd HH:mm)", current.getStartTimestamp());
        int end = io.readTimestamp("New end (yyyy-MM-dd HH:mm)", current.getEndTimestamp());
        if (end <= start)
        {
            Console.WriteLine("The end must be after the start.");
            io.waitForEnter();
            return false;
        }

        Match updated = new(current.getId(), name, coefficient, current.stadiumMap.clone(), start, end);
        updated.seatStatuses = new Dictionary<int, SeatStatus>(current.seatStatuses);

        bool result = eventRepo.updateMatch(current.getId(), updated);
        Console.WriteLine(result ? "Match updated." : "Match update failed.");
        io.waitForEnter();
        return result;
    }

    public bool deleteEvent()
    {
        ConsolePanes.log("EventController.deleteEvent()");
        ConsolePanes.clearMain();

        List<Event> events = eventRepo.getAllEvents();
        if (events.Count == 0)
        {
            Console.WriteLine("No events are available.");
            io.waitForEnter();
            return false;
        }

        foreach (Event root in eventRepo.getEvents())
        {
            printEventOptions(root, 0);
        }

        Event? current = eventRepo.findEventById(io.readInt("Event ID to delete", events[0].getId()));
        if (current == null)
        {
            Console.WriteLine("Event not found.");
            io.waitForEnter();
            return false;
        }

        Console.WriteLine($"Delete '{current.getName()}' and all its children? [y/N]");
        string? confirmation = Console.ReadLine();
        if (!string.Equals(confirmation, "y", StringComparison.OrdinalIgnoreCase))
        {
            Console.WriteLine("Deletion cancelled.");
            io.waitForEnter();
            return false;
        }

        bool result = eventRepo.deleteEvent(current.getId());
        Console.WriteLine(result ? "Event deleted." : "Event deletion failed.");
        io.waitForEnter();
        return result;
    }

    public bool deleteMatch()
    {
        ConsolePanes.log("EventController.deleteMatch()");
        ConsolePanes.clearMain();

        List<Match> matches = eventRepo.getAllMatches();
        if (matches.Count == 0)
        {
            Console.WriteLine("No matches are available.");
            io.waitForEnter();
            return false;
        }

        foreach (Match m in matches)
        {
            Console.WriteLine($"{m.getId()}. {m.getName()}");
        }

        Match? current = eventRepo.findMatchById(io.readInt("Match ID to delete", matches[0].getId()));
        if (current == null)
        {
            Console.WriteLine("Match not found.");
            io.waitForEnter();
            return false;
        }

        Console.WriteLine($"Delete match '{current.getName()}'? [y/N]");
        string? confirmation = Console.ReadLine();
        if (!string.Equals(confirmation, "y", StringComparison.OrdinalIgnoreCase))
        {
            Console.WriteLine("Deletion cancelled.");
            io.waitForEnter();
            return false;
        }

        bool result = eventRepo.deleteMatch(current.getId());
        Console.WriteLine(result ? "Match deleted." : "Match deletion failed.");
        io.waitForEnter();
        return result;
    }

    public bool updateSeat()
    {
        ConsolePanes.log("EventController.updateSeat()");
        ConsolePanes.clearMain();

        List<Match> matches = eventRepo.getAllMatches();
        if (matches.Count == 0)
        {
            Console.WriteLine("No matches are available.");
            io.waitForEnter();
            return false;
        }

        foreach (Match m in matches)
        {
            Console.WriteLine($"{m.getId()}. {m.getName()}");
        }

        Match? match = eventRepo.findMatchById(io.readInt("Match ID", matches[0].getId()));
        if (match == null)
        {
            Console.WriteLine("Match not found.");
            io.waitForEnter();
            return false;
        }

        foreach (Seat seat in match.stadiumMap.seats)
        {
            SeatStatus status = match.seatStatuses.GetValueOrDefault(seat.id, SeatStatus.Free);
            Console.WriteLine($"Seat {seat.id}: {status}");
        }

        int seatId = io.readInt("Seat ID", match.stadiumMap.seats.FirstOrDefault()?.id ?? 1);
        if (match.stadiumMap.seats.All(s => s.id != seatId))
        {
            Console.WriteLine("Seat not found.");
            io.waitForEnter();
            return false;
        }

        Console.WriteLine("Statuses: 1 - Free, 2 - Booked, 3 - Sold, 4 - Blocked");
        SeatStatus newStatus = io.readInt("New status", 1) switch
        {
            2 => SeatStatus.Booked,
            3 => SeatStatus.Sold,
            4 => SeatStatus.Blocked,
            _ => SeatStatus.Free,
        };

        Event? owner = eventRepo.getEvents().FirstOrDefault(e => e.findMatchById(match.getId()) != null);
        if (owner == null)
        {
            Console.WriteLine("Event for this match not found.");
            io.waitForEnter();
            return false;
        }

        bool result = owner.setSeatStatus(match.getId(), seatId, newStatus);
        Console.WriteLine(result ? "Seat status updated." : "Seat status is already set to this value.");
        io.waitForEnter();
        return result;
    }

    protected static void printEventTree(EventComponent component, int depth)
    {
        string indent = new string(' ', depth * 2);
        if (component is Event e)
        {
            Console.WriteLine($"{indent}Event {e.getId()}: {e.getName()} ({DateFormat.format(e.getStartTimestamp())} - {DateFormat.format(e.getEndTimestamp())})");
            foreach (EventComponent child in e.getChildren())
            {
                printEventTree(child, depth + 1);
            }
        }
        else if (component is Match match)
        {
            Console.WriteLine($"{indent}Match {match.getId()}: {match.getName()} ({DateFormat.format(match.getStartTimestamp())})");
            Console.WriteLine($"{indent}  Stadium map {match.stadiumMap.id}: {match.stadiumMap.name} ({match.stadiumMap.seats.Count} seats)");
        }
    }

    protected static void printEventOptions(Event e, int depth)
    {
        string indent = new string(' ', depth * 2);
        Console.WriteLine($"{indent}{e.getId()}. {e.getName()}");
        foreach (Event nested in e.getChildren().OfType<Event>())
        {
            printEventOptions(nested, depth + 1);
        }
    }

    protected static void readAndApplyPricePatterns(StadiumMap map)
    {
        printPricePatternHelp();
        for (; ; )
        {
            Console.Write("Price patterns (blank to finish): ");
            string? patternText = Console.ReadLine();
            if (string.IsNullOrWhiteSpace(patternText))
            {
                break;
            }

            if (!applyPricePatterns(map, patternText))
            {
                Console.WriteLine("Invalid price patterns. Use the examples above.");
                continue;
            }

            Console.WriteLine("Price patterns applied.");
        }
    }

    protected static void printPricePatternHelp()
    {
        Console.WriteLine("Price patterns are comma-separated; later patterns override earlier ones.");
        Console.WriteLine("Forms: row=price | sector:[row]=price | [[sectorFrom]-[sectorTo]:][rowFrom]-[rowTo]=price");
        Console.WriteLine("Examples: 1=2000,2=1000 | 2:1=1500 | 1-3=2000,4-=1000 | 2-4:1-3=2200");
    }

    protected static bool applyPricePatterns(StadiumMap map, string text)
    {
        ConsolePanes.log("EventController.applyPricePatterns()");
        string[] parts = text.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
        if (parts.Length == 0)
        {
            return false;
        }

        List<(int? SectorFrom, int? SectorTo, int RowFrom, int RowTo, double Price)> patterns = new();
        foreach (string part in parts)
        {
            if (!tryParsePricePattern(part, out (int? SectorFrom, int? SectorTo, int RowFrom, int RowTo, double Price) pattern))
            {
                return false;
            }
            patterns.Add(pattern);
        }

        foreach (var pattern in patterns)
        {
            foreach (Seat seat in map.seats)
            {
                bool inSector = (!pattern.SectorFrom.HasValue || seat.sector >= pattern.SectorFrom.Value)
                    && (!pattern.SectorTo.HasValue || seat.sector <= pattern.SectorTo.Value);
                bool inRows = seat.row >= pattern.RowFrom && seat.row <= pattern.RowTo;
                if (inSector && inRows)
                {
                    seat.price = pattern.Price;
                }
            }
        }

        return true;
    }

    protected static bool tryParsePricePattern(string text,
        out (int? SectorFrom, int? SectorTo, int RowFrom, int RowTo, double Price) pattern)
    {
        pattern = (null, null, 1, int.MaxValue, 0);
        string[] parts = text.Split('=', StringSplitOptions.TrimEntries);
        if (parts.Length != 2
            || !double.TryParse(parts[1], System.Globalization.NumberStyles.Any,
                System.Globalization.CultureInfo.InvariantCulture, out double price)
            || price < 0)
        {
            return false;
        }

        string selector = parts[0];
        int? sectorFrom = null;
        int? sectorTo = null;
        string rowSelector = selector;

        int colon = selector.IndexOf(':');
        if (colon >= 0)
        {
            string sectorSelector = selector[..colon].Trim();
            rowSelector = selector[(colon + 1)..].Trim();
            if (sectorSelector.Length > 0)
            {
                if (!tryParsePriceRange(sectorSelector, out int? parsedSectorFrom, out int? parsedSectorTo))
                {
                    return false;
                }
                sectorFrom = parsedSectorFrom ?? 1;
                sectorTo = parsedSectorTo ?? int.MaxValue;
            }
        }

        if (!tryParsePriceRange(rowSelector, out int? parsedRowFrom, out int? parsedRowTo))
        {
            return false;
        }

        int rowFrom = parsedRowFrom ?? 1;
        int rowTo = parsedRowTo ?? int.MaxValue;
        if (rowTo < rowFrom)
        {
            return false;
        }

        pattern = (sectorFrom, sectorTo, rowFrom, rowTo, price);
        return true;
    }

    protected static bool tryParsePriceRange(string text, out int? from, out int? to)
    {
        from = null;
        to = null;
        string value = text.Trim();
        if (value.Length == 0)
        {
            return true;
        }

        int dash = value.IndexOf('-');
        if (dash < 0)
        {
            if (!int.TryParse(value, out int single) || single < 1)
            {
                return false;
            }
            from = single;
            to = single;
            return true;
        }

        int fromValue = 1;
        string fromText = value[..dash].Trim();
        if (fromText.Length > 0 && (!int.TryParse(fromText, out fromValue) || fromValue < 1))
        {
            return false;
        }

        int toValue = int.MaxValue;
        string toText = value[(dash + 1)..].Trim();
        if (toText.Length > 0 && (!int.TryParse(toText, out toValue) || toValue < 1))
        {
            return false;
        }

        from = fromValue;
        to = toValue;
        return true;
    }

    protected static int defaultStartTimestamp()
    {
        DateTimeOffset now = DateTimeOffset.UtcNow;
        DateTimeOffset start = new(now.Year, now.Month, now.Day, now.Hour, 0, 0, TimeSpan.Zero);
        return (int)start.ToUnixTimeSeconds();
    }

    protected static int defaultEventEndTimestamp(int start)
    {
        DateTimeOffset date = DateTimeOffset.FromUnixTimeSeconds(start);
        DateTimeOffset end = new(date.Year, date.Month,
            DateTime.DaysInMonth(date.Year, date.Month), 23, 59, 0, TimeSpan.Zero);
        return (int)end.ToUnixTimeSeconds();
    }

    protected static int defaultMatchEndTimestamp(int start)
    {
        DateTimeOffset date = DateTimeOffset.FromUnixTimeSeconds(start);
        DateTimeOffset end = new(date.Year, date.Month, date.Day, 23, 59, 0, TimeSpan.Zero);
        return (int)end.ToUnixTimeSeconds();
    }
}
