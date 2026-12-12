namespace FootballSystem.Utils;

using System;

public static class DateFormat
{
		public static string format(int unixTimestamp)
		{
				return DateTimeOffset.FromUnixTimeSeconds(unixTimestamp).ToString("dd.MM.yyyy HH:mm");
		}
}
