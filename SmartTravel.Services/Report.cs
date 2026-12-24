using SmartTravel.Data;
using SmartTravel.Entities;

namespace SmartTravel.Services;

public enum BlockKind { Title, Heading, Text, Warning, Small, Table }

/// <summary>Raporun bir parçası. Ekran ve PDF aynı parçaları kendi biçiminde çizer.</summary>
public sealed record Block(BlockKind Kind, string Text = "", string Bold = "", string Url = "", string[]? Head = null, List<string[]>? Rows = null, int[]? Widths = null);

/// <summary>Özet sekmesinde gösterilen kısa rapor ve PDF'e aktarılan tam rapor.</summary>
public static class Report
{
    static string Num(decimal v) => v.ToString("#,0.##", Tr.Culture);

    public static List<Block> Build(Trip t, bool full)
    {
        var r = t.Request;
        var d = r.Destination;
        var c = Countries.Find(d.CountryCode);
        var list = new List<Block>();
        void H(string s) => list.Add(new(BlockKind.Heading, s));
        void P(string s, string bold = "", string url = "") => list.Add(new(BlockKind.Text, s, bold, url));
        void Row(string k, string v) { if (v != "") P(v, k + ":"); }
        void Table(string[] heads, int[] widths, IEnumerable<string[]> rows) => list.Add(new(BlockKind.Table, Head: heads, Rows: rows.ToList(), Widths: widths));

        list.Add(new(BlockKind.Title, d.ToString()));
        P($"{r.Start.ToString("d MMMM yyyy", Tr.Culture)} – {r.End.ToString("d MMMM yyyy", Tr.Culture)} · {r.Days} gün · {r.Adults} yetişkin" + (r.Children > 0 ? $", {r.Children} çocuk" : ""));
        if (t.Warnings.Count > 0)
            list.Add(new(BlockKind.Warning, string.Join(" ", t.Warnings) + "", "Eksik veri:"));
        if (t.About != "") P(t.About);

        H("Mutlaka görün");
        var top = t.OfKind(PlaceKind.Gezi).Take(full ? 15 : 8).ToList();
        if (top.Count == 0) P("Bu çevrede kayıtlı gezi noktası bulunamadı. Arama yarıçapını büyütmeyi deneyin.");
        foreach (var p in top) P($"({p.Category}, {p.DistanceKm.ToString("0.0", Tr.Culture)} km)" + (p.Description != "" ? $" {p.Description}" : ""), p.Name);

        H("Hava");
        if (t.Weather.Count == 0) P("Hava verisi alınamadı.");
        else
        {
            P($"Sıcaklık {t.Weather.Min(w => w.Min):0}° ile {t.Weather.Max(w => w.Max):0}° arasında. " + WeatherSource(t));
            if (full) Table(["Gün", "En düşük", "En yüksek", "Yağış olasılığı", "Durum"], [25, 13, 13, 17, 32], t.Weather.Select(w => new[]
                { w.Date.ToString("d MMMM ddd", Tr.Culture), $"{w.Min:0}°", $"{w.Max:0}°", $"%{w.RainChance}", w.Summary }));
        }

        H("Bilmeniz gerekenler");
        if (r.Origin is { } o)
            Row("Uzaklık", $"{o.Name} – {d.Name} arası kuş uçuşu {Geo.Km(o.Lat, o.Lon, d.Lat, d.Lon).ToString("#,0", Tr.Culture)} km");
        if (TimeDifference(r) is { } diff) Row("Saat farkı", diff);
        if (c is not null)
        {
            Row("Acil numara", c.Emergency);
            if (r.IsAbroad)
            {
                Row("Para birimi", c.Currency + (t.RateToTry is { } rate ? $" (1 {c.Currency} = {rate.ToString("#,0.####", Tr.Culture)} TL{(t.RateDate != "" ? ", " + t.RateDate : "")})" : ""));
                Row("Priz", c.Plugs + (c.NeedsAdapter ? ", adaptör gerekli" : c.MayNeedAdapter ? ", bazı yerlerde adaptör gerekebilir" : ", Türk fişi uyumlu"));
                if (c.DrivesLeft) Row("Trafik", "Soldan akar, karşıya geçerken önce sağa bakın");
            }
        }
        else if (r.IsAbroad) P("Bu ülke için acil numara ve priz bilgisi listede yok; yola çıkmadan resmî kaynaktan bakın.");
        if (r.IsAbroad) P("Kurallar değişebildiği için Dışişleri Bakanlığı sayfasından kontrol edin.", "Vize:", Countries.VisaUrl);

        if (full)
        {
            H("Günlük plan");
            foreach (var g in t.Plan.GroupBy(p => p.DayLabel))
            {
                P("", g.Key);
                Table(["Saat", "Tür", "Yer", "Not"], [16, 15, 27, 42], g.Select(i => new[] { i.Time, i.Type, i.Title, i.Note }));
            }
            if (t.Dishes.Count > 0) { H("Tatmadan dönmeyin"); foreach (var x in t.Dishes) P(x.Text, x.Name + ":"); }
            if (t.Areas.Count > 0) { H("Nerede oturulur"); foreach (var x in t.Areas) P(x.Text, x.Name + ":"); }
            H("Yeme içme ve oturma önerileri");
            Table(["Yer", "Tür", "Adres", "Uzaklık"], [38, 20, 28, 14], t.OfKind(PlaceKind.YemeIcme, PlaceKind.Oturma).Take(20)
                .Select(p => new[] { p.Name, p.Category, p.Address, p.DistanceKm.ToString("0.0", Tr.Culture) + " km" }));
            H("Valiz listesi");
            foreach (var g in t.Packing.GroupBy(p => p.Group))
                P(string.Join(" · ", g.Select(i => (i.Packed ? "[x] " : "[  ] ") + i.Name + (i.Quantity is "" or "1" ? "" : $" ({i.Quantity})"))), g.Key[3..] + ":");
            H("Yapılacaklar");
            foreach (var x in t.Todos) P($"{(x.Done ? "[x]" : "[  ]")} {x.Due.ToString("d MMMM", Tr.Culture)}: {x.Task}");
            if (t.Budget.Sum(b => b.Planned) > 0)
            {
                H("Bütçe");
                Table(["Kalem", "Planlanan (TL)", "Harcanan (TL)"], [50, 25, 25], t.Budget.Select(b => new[] { b.Category, Num(b.Planned), Num(b.Spent) }));
            }
            if (r.IsAbroad)
            {
                var (lang, items) = Phrases.For(c?.Language);
                H($"İşe yarar kalıplar ({lang})");
                Table(["Türkçe", lang], [40, 60], items.Select(i => new[] { i.Turkce, i.Yerel }));
            }
            if (t.Notes.Trim() != "") { H("Notlarım"); P(t.Notes); }
        }
        list.Add(new(BlockKind.Small, "Yer verileri © OpenStreetMap katkıcıları (ODbL) · Fotoğraf ve açıklamalar: Vikipedi (CC BY-SA) · Hava: Open-Meteo (CC BY) · Kur: Frankfurter"));
        return list;
    }

    public static string WeatherSource(Trip t) =>
        t.Weather.All(w => w.IsForecast) ? "Hava tahminidir, yola çıkmadan iki gün önce planı yenileyin."
        : t.Weather.Any(w => w.IsForecast) ? "İlk günler tahmin, sonraki günler geçmiş yılların aynı günlerinin ortalamasıdır."
        : "Tarih uzak olduğu için geçmiş yılların aynı günlerinin ortalamasıdır.";

    public static string? TimeDifference(TripRequest r)
    {
        try
        {
            var home = TimeZoneInfo.FindSystemTimeZoneById(r.Origin?.TimeZone is { Length: > 0 } z ? z : "Europe/Istanbul");
            var there = TimeZoneInfo.FindSystemTimeZoneById(r.Destination.TimeZone);
            var at = DateTime.SpecifyKind(r.Start.ToDateTime(new TimeOnly(12, 0)), DateTimeKind.Utc);
            var diff = there.GetUtcOffset(at) - home.GetUtcOffset(at);
            if (diff == TimeSpan.Zero) return r.IsAbroad ? "Yok" : null;
            var h = Math.Abs(diff.TotalHours).ToString("0.##", Tr.Culture);
            return $"{r.Destination.Name} {h} saat {(diff > TimeSpan.Zero ? "ileride" : "geride")}";
        }
        catch (Exception e) when (e is TimeZoneNotFoundException or InvalidTimeZoneException or ArgumentException) { return null; }
    }
}
