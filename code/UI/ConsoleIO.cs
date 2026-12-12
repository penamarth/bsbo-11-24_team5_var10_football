namespace FootballSystem.UI;

using FootballSystem.Application;
using System;
using System.Globalization;

public class ConsoleIO : IUserInterface
{
    public string readText(string prompt, string fallback)
    {
        Console.Write($"{prompt} [{fallback}]: ");
        string? input = Console.ReadLine();
        return string.IsNullOrWhiteSpace(input) ? fallback : input.Trim();
    }

    public int readInt(string prompt, int fallback)
    {
        Console.Write($"{prompt} [{fallback}]: ");
        string? input = Console.ReadLine();
        return int.TryParse(input, out int value) ? value : fallback;
    }

    public double readDouble(string prompt, double fallback)
    {
        Console.Write($"{prompt} [{fallback:F2}]: ");
        string? input = Console.ReadLine();
        return double.TryParse(input, NumberStyles.Any,
            CultureInfo.InvariantCulture, out double value) ? value : fallback;
    }

    public int readTimestamp(string prompt, int fallback)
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
                CultureInfo.InvariantCulture,
                DateTimeStyles.None,
                out DateTime value))
        {
            Console.WriteLine("Invalid date, using the default value.");
            return fallback;
        }

        return (int)new DateTimeOffset(value, TimeSpan.Zero).ToUnixTimeSeconds();
    }

    public int? requestScan()
    {
        ConsolePanes.log("ConsoleIO.requestScan()");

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

    public void pause()
    {
        ConsolePanes.log("ConsoleIO.pause()");
        Console.WriteLine("Press Enter to continue...");
        Console.ReadLine();
    }

    public void waitForEnter()
    {
        ConsolePanes.log("ConsoleIO.waitForEnter()");
        Console.Write("Press Enter to return to the menu...");
        Console.ReadLine();
    }
}
