using System.Text;
using SmartTravel.Entities;

namespace SmartTravel.Services;

/// <summary>Planı telefon takvimine aktarmak için .ics üretir.</summary>
public static class Ics
{
    public static string Build(Trip trip)
    {
        var sb = new StringBuilder();
        void L(string s)
        {
            // RFC 5545: satır en fazla 75 bayt; devam satırı boşlukla başlar.
            var bytes = 0;
            foreach (var rune in s.EnumerateRunes())
            {
                if (bytes + rune.Utf8SequenceLength > 73) { sb.Append("\r\n "); bytes = 1; }
                sb.Append(rune.ToString());
                bytes += rune.Utf8SequenceLength;
            }
            sb.Append("\r\n");
        }
        static string E(string s) => s.Replace("\\", "\\\\").Replace(";", "\\;").Replace(",", "\\,").Replace("\r", "").Replace("\n", "\\n");
        L("BEGIN:VCALENDAR"); L("VERSION:2.0"); L("PRODID:-//SmartTravel//TR");
        var stamp = DateTime.UtcNow.ToString("yyyyMMdd'T'HHmmss'Z'");
        var n = 0;
        foreach (var i in trip.Plan)
        {
            L("BEGIN:VEVENT");
            L($"UID:{i.Date:yyyyMMdd}-{n++}-{Math.Abs(trip.Request.Destination.Lat * 1e4):0}@smarttravel");
            L("DTSTAMP:" + stamp);
            L($"DTSTART:{i.Date:yyyyMMdd}T{i.Start:HHmm}00");
            L($"DTEND:{i.Date:yyyyMMdd}T{i.End:HHmm}00");
            L("SUMMARY:" + E(i.Type == i.Title ? i.Title : $"{i.Type}: {i.Title}"));
            if (i.Note != "") L("DESCRIPTION:" + E(i.Note));
            if (i.PlaceId != "") L(FormattableString.Invariant($"GEO:{i.Lat:0.######};{i.Lon:0.######}"));
            L("END:VEVENT");
        }
        L("END:VCALENDAR");
        return sb.ToString();
    }
}
