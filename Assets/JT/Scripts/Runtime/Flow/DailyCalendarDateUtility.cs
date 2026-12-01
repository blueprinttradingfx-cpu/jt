using System;
using System.Globalization;

namespace JT.Runtime.Flow
{
    /// <summary>
    /// Pure UTC calendar calculations shared by the Daily screen and EditMode tests.
    /// The visual calendar uses a Sunday-first, seven-column grid.
    /// </summary>
    public static class DailyCalendarDateUtility
    {
        public static DateTime NormalizeUtcDate(DateTime date)
        {
            return DateTime.SpecifyKind(date.Date, DateTimeKind.Utc);
        }

        public static bool HasUtcDateChanged(string previousDateKey, DateTime utcNow)
        {
            string currentDateKey = GameProgression.GetUtcDateKey(utcNow);
            return !string.Equals(previousDateKey, currentDateKey, StringComparison.Ordinal);
        }

        public static int GetCellIndex(int year, int month, int day)
        {
            DateTime date = new DateTime(year, month, day);
            int leadingBlankDays = (int)new DateTime(year, month, 1).DayOfWeek;
            return leadingBlankDays + date.Day - 1;
        }

        public static string FormatUtcMonthLabel(DateTime utcDate)
        {
            return NormalizeUtcDate(utcDate).ToString("MMMM yyyy", CultureInfo.CurrentCulture) + " · UTC";
        }
    }
}
