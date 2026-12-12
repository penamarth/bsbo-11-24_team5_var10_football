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

public class AnalyticsController : AnalyticsSubject
{
    private readonly IUserInterface io;

    private readonly EventRepository eventRepo;
    private readonly PassRepository passRepo;
    private readonly List<AnalyticsObserver> reports = new();
    private Event? analyticsEvent;
    private List<Pass> analyticsPasses = new();
    private Report? analyticsReport;

    public AnalyticsController(EventRepository eventRepo, PassRepository passRepo, IUserInterface io)
    {
        this.io = io;
        this.eventRepo = eventRepo;
        this.passRepo = passRepo;
        passRepo.PassChanged += refreshReports;
    }

    public void runAnalytics()
    {
        ConsolePanes.log("AnalyticsController.runAnalytics()");

        List<Event> events = manageAnalytics();
        if (events.Count == 0)
        {
            io.waitForEnter();
            return;
        }

        Console.Write("Select an event ID (or press Enter to cancel): ");
        string? input = Console.ReadLine();
        if (string.IsNullOrWhiteSpace(input))
        {
            return;
        }

        if (!int.TryParse(input, out int eventId))
        {
            Console.WriteLine("Invalid event ID.");
            io.waitForEnter();
            return;
        }

        if (!selectEvent(eventId))
        {
            io.waitForEnter();
            return;
        }

        Report? report = calculateMetrics();
        if (report == null)
        {
            io.waitForEnter();
            return;
        }

        Console.Write("Export the report (c - CSV, t - TXT, Enter - skip): ");
        string? choice = Console.ReadLine();
        switch (choice)
        {
            case "c":
                exportReport(ReportFormat.Csv);
                break;
            case "t":
                exportReport(ReportFormat.Txt);
                break;
        }

        io.waitForEnter();
    }

    public List<Event> manageAnalytics()
    {
        ConsolePanes.log("AnalyticsController.manageAnalytics()");

        List<Event> events = eventRepo.getAllEvents()
            .Where(e =>
            {
                HashSet<int> matchIds = e.getAllMatches().Select(m => m.getId()).ToHashSet();
                return passRepo.getPassesWithFilter(p => passRepo.coversAnyMatch(p, matchIds)).Count > 0;
            })
            .ToList();

        ConsolePanes.clearMain();
        Console.WriteLine("===== ANALYTICS: EVENTS =====");

        if (events.Count == 0)
        {
            Console.WriteLine("No events with sales data.");
        }
        else
        {
            foreach (Event e in events)
            {
                Console.WriteLine($"{e.getId()}. {e.getName()}");
            }
        }

        Console.WriteLine("============================");
        return events;
    }

    public bool selectEvent(int eventId)
    {
        ConsolePanes.log($"AnalyticsController.selectEvent(eventId={eventId})");

        Event? e = eventRepo.findEventById(eventId);
        if (e == null)
        {
            Console.WriteLine("Event not found.");
            return false;
        }

        analyticsEvent = e;
        analyticsReport = null;
        HashSet<int> matchIds = e.getAllMatches().Select(m => m.getId()).ToHashSet();
        analyticsPasses = passRepo.getPassesWithFilter(p => passRepo.coversAnyMatch(p, matchIds));

        Console.WriteLine($"Event: {e.getName()}");
        Console.WriteLine($"Tickets/subscriptions found: {analyticsPasses.Count}");
        return true;
    }

    public Report? calculateMetrics()
    {
        ConsolePanes.log("AnalyticsController.calculateMetrics()");

        if (analyticsEvent == null)
        {
            Console.WriteLine("Select an event first.");
            return null;
        }

        Report report = buildReport(analyticsEvent, analyticsPasses);
        analyticsReport = report;

        Console.WriteLine(report);
        return report;
    }

    private Report buildReport(Event e, List<Pass> passes)
    {
        ConsolePanes.log($"AnalyticsController.buildReport(eventId={e.getId()})");

        foreach (AnalyticsObserver observer in reports.ToList())
        {
            if (observer is Report oldReport && oldReport.eventId == e.getId())
            {
                detach(observer);
            }
        }

        Report report = new(e, passes);
        attach(report);
        notifyObservers(e.getId());
        report.calculateMetrics();
        return report;
    }

    private void refreshReports(Pass changedPass)
    {
        ConsolePanes.log($"AnalyticsController.refreshReports(passId={changedPass.id})");

        foreach (Report existingReport in reports.OfType<Report>().ToList())
        {
            Event? e = eventRepo.findEventById(existingReport.eventId);
            if (e == null)
            {
                continue;
            }

            HashSet<int> matchIds = e.getAllMatches().Select(m => m.getId()).ToHashSet();
            if (!passRepo.coversAnyMatch(changedPass, matchIds))
            {
                continue;
            }

            List<Pass> passes = passRepo.getPassesWithFilter(p => passRepo.coversAnyMatch(p, matchIds));
            Report report = buildReport(e, passes);
            if (analyticsReport?.eventId == e.getId())
            {
                analyticsReport = report;
            }
        }
    }

    public string? exportReport(ReportFormat format)
    {
        ConsolePanes.log($"AnalyticsController.exportReport(format={format})");

        if (analyticsReport == null)
        {
            Console.WriteLine("No report has been calculated yet.");
            return null;
        }

        string directory = Path.Combine(Directory.GetCurrentDirectory(), "reports");
        Directory.CreateDirectory(directory);

        string extension = format == ReportFormat.Csv ? "csv" : "txt";
        string path = Path.Combine(directory, $"report_{analyticsReport.eventId}.{extension}");
        string content = format == ReportFormat.Csv ? analyticsReport.toCsv() : analyticsReport.ToString();

        File.WriteAllText(path, content);
        Console.WriteLine($"Report exported to {path}");
        return path;
    }

    public Report? getReport(int eventId)
    {
        ConsolePanes.log($"AnalyticsController.getReport(eventId={eventId})");
        return reports.OfType<Report>().FirstOrDefault(r => r.eventId == eventId);
    }

    public void attach(AnalyticsObserver o)
    {
        ConsolePanes.log($"AnalyticsController.attach(o={o.GetType().Name})");
        reports.Add(o);
    }

    public void detach(AnalyticsObserver o)
    {
        ConsolePanes.log($"AnalyticsController.detach(o={o.GetType().Name})");
        reports.Remove(o);
    }

    public void notifyObservers(int eventId)
    {
        ConsolePanes.log($"AnalyticsController.notifyObservers(eventId={eventId})");

        Event? e = eventRepo.findEventById(eventId);
        if (e == null)
        {
            return;
        }

        HashSet<int> matchIds = e.getAllMatches().Select(m => m.getId()).ToHashSet();
        List<Pass> passes = passRepo.getPassesWithFilter(p => passRepo.coversAnyMatch(p, matchIds));
        int ticketsSold = passes.Count(p => !p.isRefunded);
        double revenue = passes.Where(p => !p.isRefunded).Sum(p => p.price);

        foreach (AnalyticsObserver observer in reports)
        {
            observer.update(eventId, ticketsSold, revenue);
        }
    }
}
