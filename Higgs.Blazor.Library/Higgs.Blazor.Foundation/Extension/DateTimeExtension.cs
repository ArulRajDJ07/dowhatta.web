using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Higgs.Blazor.Foundation.Extension
{
    public static class DateTimeExtensions
    {
        public static string StartOfWeekString(this DateTime dt, DayOfWeek startOfWeek = DayOfWeek.Monday, string format = "yyyy-MM-dd")
        {
            DateTime StartOfWeek = dt.StartOfWeek(startOfWeek);
            return StartOfWeek.ToString(format);
        }

        public static string EndOfWeekString(this DateTime dt, DayOfWeek startOfWeek = DayOfWeek.Monday, string format = "yyyy-MM-dd")
        {
            DateTime endOfWeek = dt.EndOfWeek(startOfWeek);
            return endOfWeek.ToString(format);
        }

        public static (string startOfWeek, string endOfWeek) ThisWeekString(this DateTime dt, DayOfWeek startOfWeek = DayOfWeek.Monday, string format = "yyyy-MM-dd")
        {
            var (start, end) = dt.ThisWeek(startOfWeek);
            return (start.ToString(format), end.ToString(format));
        }

        public static (string startOfLastWeek, string endOfLastWeek) LastWeekString(this DateTime dt, DayOfWeek startOfWeek = DayOfWeek.Monday, string format = "yyyy-MM-dd")
        {
            var (start, end) = dt.LastWeek(startOfWeek);
            return (start.ToString(format), end.ToString(format));
        }

        public static (string startOfMonth, string endOfMonth) ThisMonthString(this DateTime dt, string format = "yyyy-MM-dd")
        {
            var (start, end) = dt.ThisMonth();
            return (start.ToString(format), end.ToString(format));
        }

        // Existing methods for StartOfWeek, EndOfWeek, ThisWeek, LastWeek, ThisMonth
        public static DateTime StartOfWeek(this DateTime dt, DayOfWeek startOfWeek = DayOfWeek.Monday)
        {
            int diff = (7 + (dt.DayOfWeek - startOfWeek)) % 7;
            return dt.AddDays(-1 * diff).Date;
        }

        public static DateTime EndOfWeek(this DateTime dt, DayOfWeek startOfWeek = DayOfWeek.Monday)
        {
            return dt.StartOfWeek(startOfWeek).AddDays(6);
        }

        public static (DateTime startOfWeek, DateTime endOfWeek) ThisWeek(this DateTime dt, DayOfWeek startOfWeek = DayOfWeek.Monday)
        {
            var start = dt.StartOfWeek(startOfWeek);
            var end = start.AddDays(6);
            return (start, end);
        }

        public static (DateTime startOfLastWeek, DateTime endOfLastWeek) LastWeek(this DateTime dt, DayOfWeek startOfWeek = DayOfWeek.Monday)
        {
            var start = dt.StartOfWeek(startOfWeek).AddDays(-7);
            var end = start.AddDays(6);
            return (start, end);
        }

        public static (DateTime startOfMonth, DateTime endOfMonth) ThisMonth(this DateTime dt)
        {
            var start = new DateTime(dt.Year, dt.Month, 1);
            var end = start.AddMonths(1).AddDays(-1);
            return (start, end);
        }
    }
}
