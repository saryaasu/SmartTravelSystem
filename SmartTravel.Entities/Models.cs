namespace SmartTravel.Entities;

public enum PlaceKind { Gezi, YemeIcme, Oturma, Konaklama, Acil }
public enum Tempo { Sakin, Normal, Yogun }
public enum BudgetLevel { Ekonomik, Orta, Konforlu }
public enum Transport { Ucak, Araba, Otobus, Tren }

/// <summary>Kullanıcının ilgi alanları; yer puanlarını ve valiz listesini etkiler.</summary>
[Flags]
public enum Interest
{
    Yok = 0, Tarih = 1, Muze = 2, Doga = 4, Deniz = 8, Alisveris = 16, Eglence = 32, Fotograf = 64
}

public sealed class Destination
{
    public string Name { get; set; } = "";
    public string Country { get; set; } = "";
    public string CountryCode { get; set; } = "";
    public string Region { get; set; } = "";
    public double Lat { get; set; }
    public double Lon { get; set; }
    public string TimeZone { get; set; } = "";
    public long Population { get; set; }
    public override string ToString() =>
        string.Join(", ", new[] { Name, Region, Country }.Where(s => !string.IsNullOrWhiteSpace(s)).Distinct());
}

public sealed class TripRequest
{
    public Destination Destination { get; set; } = new();
    public Destination? Origin { get; set; }
    public DateOnly Start { get; set; }
    public int Days { get; set; } = 3;
    public int Adults { get; set; } = 1;
    public int Children { get; set; }
    public Tempo Tempo { get; set; } = Tempo.Normal;
    public BudgetLevel BudgetLevel { get; set; } = BudgetLevel.Orta;
    public Transport Transport { get; set; } = Transport.Ucak;
    public Interest Interests { get; set; }
    public decimal TotalBudget { get; set; }
    public int RadiusKm { get; set; } = 8;
    public string HomeCountryCode => Origin?.CountryCode is { Length: > 0 } c ? c : "TR";
    public bool IsAbroad => !string.Equals(Destination.CountryCode, HomeCountryCode, StringComparison.OrdinalIgnoreCase);
    public int People => Math.Max(1, Adults + Children);
    public DateOnly End => Start.AddDays(Math.Max(1, Days) - 1);
}

public sealed class Place
{
    public string Id { get; set; } = "";
    public string Name { get; set; } = "";
    public PlaceKind Kind { get; set; }
    public string Category { get; set; } = "";
    public double Lat { get; set; }
    public double Lon { get; set; }
    /// <summary>Öneri sırası (0-100). Kullanıcı yorumu puanı DEĞİLDİR.</summary>
    public double Score { get; set; }
    public string Description { get; set; } = "";
    public string Address { get; set; } = "";
    public string PhotoUrl { get; set; } = "";
    public bool Indoor { get; set; }
    public int VisitMinutes { get; set; } = 60;
    public double DistanceKm { get; set; }
    public Interest Interest { get; set; }
    public string MapsUrl => Links.MapSearch(Name, Lat, Lon);
}

public sealed class DayWeather
{
    public DateOnly Date { get; set; }
    public double Min { get; set; }
    public double Max { get; set; }
    public double RainMm { get; set; }
    public double SnowCm { get; set; }
    /// <summary>Tahminde yağış olasılığı, geçmiş yıl ortalamasında yağışlı yılların oranı.</summary>
    public int RainChance { get; set; }
    public double WindKmh { get; set; }
    public double? Uv { get; set; }
    public string Summary { get; set; } = "";
    public bool IsForecast { get; set; }
    public bool Rainy => RainChance >= 55 && RainMm >= 1;
}

public sealed class PlanItem
{
    public int Day { get; set; }
    public DateOnly Date { get; set; }
    public TimeOnly Start { get; set; }
    public TimeOnly End { get; set; }
    public string Type { get; set; } = "";
    public string Title { get; set; } = "";
    public string Note { get; set; } = "";
    public string PlaceId { get; set; } = "";
    public double Lat { get; set; }
    public double Lon { get; set; }
    public string DayLabel => $"{Day}. gün · {Date.ToString("d MMMM dddd", Tr.Culture)}";
    public string Time => $"{Start:HH\\:mm} – {End:HH\\:mm}";
}

public sealed class PackingItem
{
    public bool Packed { get; set; }
    public string Group { get; set; } = "";
    public string Name { get; set; } = "";
    public string Quantity { get; set; } = "1";
    public string Reason { get; set; } = "";
}

public sealed class TodoItem
{
    public bool Done { get; set; }
    public DateOnly Due { get; set; }
    public string Task { get; set; } = "";
    public string Detail { get; set; } = "";
}

public sealed class BudgetLine
{
    public string Category { get; set; } = "";
    public decimal Planned { get; set; }
    public decimal Spent { get; set; }
    public string Tip { get; set; } = "";
}

public sealed record Tip(string Name, string Text);

public sealed class Trip
{
    public TripRequest Request { get; set; } = new();
    public string About { get; set; } = "";
    public string AboutUrl { get; set; } = "";
    public List<Place> Places { get; set; } = [];
    public List<DayWeather> Weather { get; set; } = [];
    public List<PlanItem> Plan { get; set; } = [];
    public List<PackingItem> Packing { get; set; } = [];
    public List<TodoItem> Todos { get; set; } = [];
    public List<BudgetLine> Budget { get; set; } = [];
    public decimal? RateToTry { get; set; }
    public string RateDate { get; set; } = "";
    public string Notes { get; set; } = "";
    public string PhotoUrl { get; set; } = "";
    public string Id { get; set; } = Guid.NewGuid().ToString("N")[..12];
    /// <summary>Yöresel yemekler ve oturulacak semtler (hazır rehberden).</summary>
    public List<Tip> Dishes { get; set; } = [];
    public List<Tip> Areas { get; set; } = [];
    /// <summary>Kullanıcının mutlaka plana girsin ya da çıksın dediği yerler.</summary>
    public HashSet<string> Pinned { get; set; } = [];
    public HashSet<string> Excluded { get; set; } = [];
    /// <summary>Alınamayan veriler. Kullanıcıya olduğu gibi gösterilir.</summary>
    public List<string> Warnings { get; set; } = [];

    public IEnumerable<Place> OfKind(params PlaceKind[] kinds) =>
        Places.Where(p => kinds.Contains(p.Kind)).OrderByDescending(p => p.Score).ThenBy(p => p.DistanceKm);
}

public static class Tr
{
    public static readonly System.Globalization.CultureInfo Culture = new("tr-TR");
}

public static class Links
{
    static string N(double v) => v.ToString("0.######", System.Globalization.CultureInfo.InvariantCulture);
    public static string MapSearch(string name, double lat, double lon) =>
        "https://www.google.com/maps/search/?api=1&query=" + Uri.EscapeDataString($"{name} {N(lat)},{N(lon)}");

    /// <summary>Bir günün duraklarını sırayla gezen yol tarifi bağlantısı.</summary>
    public static string Route(IReadOnlyList<(double Lat, double Lon)> stops)
    {
        if (stops.Count == 0) return "";
        string P((double Lat, double Lon) s) => $"{N(s.Lat)},{N(s.Lon)}";
        var url = $"https://www.google.com/maps/dir/?api=1&origin={P(stops[0])}&destination={P(stops[^1])}";
        // Google Haritalar bağlantısı en fazla 9 ara durak kabul eder.
        var mid = stops.Skip(1).Take(Math.Max(0, stops.Count - 2)).Take(9).Select(P).ToList();
        return mid.Count == 0 ? url : url + "&waypoints=" + Uri.EscapeDataString(string.Join("|", mid));
    }
}

public static class Geo
{
    public static double Km(double lat1, double lon1, double lat2, double lon2)
    {
        const double r = Math.PI / 180;
        var a = Math.Pow(Math.Sin((lat2 - lat1) * r / 2), 2)
              + Math.Cos(lat1 * r) * Math.Cos(lat2 * r) * Math.Pow(Math.Sin((lon2 - lon1) * r / 2), 2);
        return 12742 * Math.Asin(Math.Min(1, Math.Sqrt(a)));
    }

    /// <summary>Kuş uçuşu mesafeden kabaca yol süresi: yakınsa yürüyüş, uzaksa araç.</summary>
    public static (int Minutes, string Mode) Travel(double km)
    {
        var road = km * 1.3;
        return road <= 1.6
            ? (Math.Max(3, (int)Math.Ceiling(road / 4.5 * 60)), "yürüyerek")
            : (10 + (int)Math.Ceiling(road / (road > 15 ? 45 : 22) * 60), "araçla");
    }
}
