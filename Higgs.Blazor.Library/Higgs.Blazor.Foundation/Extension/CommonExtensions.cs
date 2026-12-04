using System;
using Microsoft.AspNetCore.Components.Forms;
using System.Text;
using Higgs.Blazor.Foundation.Constants.Api;

namespace Higgs.Blazor.Foundation.Extension
{
    public static class CommonExtensions
    {
        public static bool IsEmpty(this Guid guid)
        {
            return guid == Guid.Empty;
        }

        public static string ToUTF8(this string url)
        {
            url = url.Replace('-', '+').Replace('_', '/');
            url = url.PadRight(url.Length + (4 - url.Length % 4) % 4, '=');
            var byteArray = Convert.FromBase64String(url);
            return Encoding.UTF8.GetString(byteArray, 0, byteArray.Count());
        }

        public static string ToUTC(this string value)
        {
            if (!string.IsNullOrWhiteSpace(value) && DateTime.TryParse(value, out DateTime dateValue))
                return dateValue.ToString(Format.UTCFormat);

            return string.Empty;
        }

        public static string ToTime(this double value)
        {
            return value.ToString("0.00");
        }

        public static string ToTime(this double? value)
        {
            if (value == null)
                return string.Empty;

            return value.Value.ToTime();
        }

        public static byte[] ToArray(this string value)
        {
            if (string.IsNullOrWhiteSpace(value))
                return null;

            var base64String = value.Split(',')[1];
            byte[] bytes = Convert.FromBase64String(base64String);
            return bytes;
        }

        public static double ToDouble(this TimeSpan timespan)
        {
            var value = timespan.TotalHours;

            if (timespan.Minutes > 0)
            {
                var fraction = timespan.Minutes / 60;
                value += fraction;
            }

            return value;
        }

        public static double ToDouble(this TimeSpan? timespan)
        {
            if (timespan == null)
                return 0;

            return timespan.Value.ToDouble();
        }

        public static TimeSpan? ToTimeSpan(this double duration)
        {
            return TimeSpan.FromHours(duration);
        }

        public static DateTime ToLocalTime(this DateTime utcTime)
        {
            var timeZone = TimeZoneInfo.FindSystemTimeZoneById("UTC");
            return TimeZoneInfo.ConvertTimeFromUtc(utcTime, timeZone);
        }

        public static TimeSpan? ToTimeSpan(this double? duration)
        {
            if (duration == null)
                return null;

            return duration.Value.ToTimeSpan();
        }

        public static string ToTimeString(this TimeSpan timespan)
        {
            int minutes = 0;

            if (timespan.Ticks >= 0)
                minutes = timespan.Minutes;
            else
                minutes = timespan.Minutes * -1;

            int hours = (int)timespan.TotalHours;

            if (timespan.Ticks < 0 && hours == 0)
                return string.Format("-{0:00}:{1:00}", hours, minutes);

            return string.Format("{0:00}:{1:00}", hours, minutes);
        }

        public static string ToTimeString(this TimeSpan? timespan)
        {
            if (timespan == null)
                return string.Empty;

            return timespan.Value.ToTimeString();
        }

        public static async Task<byte[]> ToArray(this IBrowserFile file)
        {
            if (file == null)
                return null;

            var buffer = new byte[1024];

            var reducedFile = await file.RequestImageFileAsync(file.ContentType, 640, 480);

            using (var fileStream = reducedFile.OpenReadStream(reducedFile.Size))
            {
                using (var memoryFileStream = new MemoryStream())
                {
                    int bytesRead;

                    while ((bytesRead = await fileStream.ReadAsync(buffer)) > 0)
                        memoryFileStream.Write(buffer, 0, bytesRead);

                    return memoryFileStream.ToArray();
                }
            }
        }
    }
}

