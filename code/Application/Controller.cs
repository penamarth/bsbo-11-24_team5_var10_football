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

public abstract class Controller
{
    protected static string formatDate(int unixTimestamp)
    {
        ConsolePanes.log($"Controller.formatDate(timestamp={unixTimestamp})");
        return DateTimeOffset.FromUnixTimeSeconds(unixTimestamp).ToString("dd.MM.yyyy HH:mm");
    }

    protected static void pause()
    {
        ConsolePanes.log("Controller.pause()");
        Console.WriteLine("Press Enter to continue...");
        Console.ReadLine();
    }

    protected static void waitForEnter()
    {
        ConsolePanes.log("Controller.waitForEnter()");
        Console.Write("Press Enter to return to the menu...");
        Console.ReadLine();
    }

    protected int? requestScan()
    {
        ConsolePanes.log("Controller.requestScan()");

        ConsolePanes.clearMain();
        Console.Write("Scan your pass (enter pass ID, or press Enter to cancel): ");
        string? input = Console.ReadLine();

        if (string.IsNullOrWhiteSpace(input))
        {
            return null;
        }

        if (!int.TryParse(input, out int passId))
        {
            Console.WriteLine("Invalid pass ID.");
            return null;
        }

        return passId;
    }

    protected static string readText(string prompt, string fallback)
    {
        Console.Write($"{prompt} [{fallback}]: ");
        string? input = Console.ReadLine();
        return string.IsNullOrWhiteSpace(input) ? fallback : input.Trim();
    }

    protected static int readInt(string prompt, int fallback)
    {
        Console.Write($"{prompt} [{fallback}]: ");
        string? input = Console.ReadLine();
        return int.TryParse(input, out int value) ? value : fallback;
    }

    protected static double readDouble(string prompt, double fallback)
    {
        Console.Write($"{prompt} [{fallback:F2}]: ");
        string? input = Console.ReadLine();
        return double.TryParse(input, System.Globalization.NumberStyles.Any,
            System.Globalization.CultureInfo.InvariantCulture, out double value) ? value : fallback;
    }

    protected static int readTimestamp(string prompt, int fallback)
    {
        string defaultValue = DateTimeOffset.FromUnixTimeSeconds(fallback).ToString("yyyy-MM-dd HH:mm");
        Console.Write($"{prompt} [{defaultValue}]: ");
        string? input = Console.ReadLine();
        if (string.IsNullOrWhiteSpace(input))
        {
            return fallback;
        }

        if (!DateTime.TryParseExact(input.Trim(),
                new[] { "yyyy-MM-dd HH:mm", "yyyy-MM-dd" },
                System.Globalization.CultureInfo.InvariantCulture,
                System.Globalization.DateTimeStyles.None,
                out DateTime value))
        {
            Console.WriteLine("Invalid date, using the default value.");
            return fallback;
        }

        return (int)new DateTimeOffset(value, TimeSpan.Zero).ToUnixTimeSeconds();
    }
}
