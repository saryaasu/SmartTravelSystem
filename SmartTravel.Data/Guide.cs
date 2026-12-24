using System.Globalization;
using SmartTravel.Entities;

namespace SmartTravel.Data;

public sealed class GuideCity
{
    public Destination Destination { get; init; } = new();
    public string About { get; init; } = "";
    public List<Tip> Dishes { get; } = [];
    public List<Tip> Areas { get; } = [];
    public List<Place> Sights { get; } = [];
}

/// <summary>Uygulamayla gelen hazır şehir rehberi (rehber.txt). İnternet olmadan da çalışır.</summary>
public static class Guide
{
    static readonly Dictionary<string, string> Aliases = new()
    {
        ["kapadokya"] = "Göreme", ["nevşehir"] = "Göreme", ["cappadocia"] = "Göreme", ["ölüdeniz"] = "Fethiye", ["urfa"] = "Şanlıurfa",
        ["antep"] = "Gaziantep", ["london"] = "Londra", ["rome"] = "Roma", ["barcelona"] = "Barselona", ["vienna"] = "Viyana", ["wien"] = "Viyana",
        ["prague"] = "Prag", ["budapest"] = "Budapeşte", ["athens"] = "Atina", ["sarajevo"] = "Saraybosna", ["belgrade"] = "Belgrad",
        ["skopje"] = "Üsküp", ["tbilisi"] = "Tiflis", ["baku"] = "Bakü", ["cairo"] = "Kahire", ["florence"] = "Floransa", ["venice"] = "Venedik",
        ["newyork"] = "New York"
    };

    static readonly Dictionary<string, (string Name, string Zone)> Countries = new()
    {
        ["TR"] = ("Türkiye", "Europe/Istanbul"), ["IT"] = ("İtalya", "Europe/Rome"), ["FR"] = ("Fransa", "Europe/Paris"),
        ["GB"] = ("Birleşik Krallık", "Europe/London"), ["ES"] = ("İspanya", "Europe/Madrid"), ["NL"] = ("Hollanda", "Europe/Amsterdam"),
        ["DE"] = ("Almanya", "Europe/Berlin"), ["AT"] = ("Avusturya", "Europe/Vienna"), ["CZ"] = ("Çekya", "Europe/Prague"),
        ["HU"] = ("Macaristan", "Europe/Budapest"), ["GR"] = ("Yunanistan", "Europe/Athens"), ["BA"] = ("Bosna-Hersek", "Europe/Sarajevo"),
        ["RS"] = ("Sırbistan", "Europe/Belgrade"), ["MK"] = ("Kuzey Makedonya", "Europe/Skopje"), ["GE"] = ("Gürcistan", "Asia/Tbilisi"),
        ["AZ"] = ("Azerbaycan", "Asia/Baku"), ["AE"] = ("Birleşik Arap Emirlikleri", "Asia/Dubai"), ["US"] = ("ABD", "America/New_York"),
        ["JP"] = ("Japonya", "Asia/Tokyo"), ["EG"] = ("Mısır", "Africa/Cairo")
    };

    public static IReadOnlyList<GuideCity> Cities { get; } = Load();

    public static GuideCity? Find(string name)
    {
        var key = name.Trim().ToLower(Tr.Culture);
        if (Aliases.TryGetValue(key, out var a) || Aliases.TryGetValue(name.Trim().ToLowerInvariant(), out a)) key = a.ToLower(Tr.Culture);
        return Cities.FirstOrDefault(c => string.Compare(c.Destination.Name, key, Tr.Culture, CompareOptions.IgnoreCase | CompareOptions.IgnoreNonSpace) == 0);
    }

    /// <summary>Aranan yer rehberdeki bir şehrin çevresindeyse o şehri verir.</summary>
    public static GuideCity? Near(Destination d) => Cities
        .Select(c => (c, km: Geo.Km(c.Destination.Lat, c.Destination.Lon, d.Lat, d.Lon)))
        .Where(x => x.km < 20).OrderBy(x => x.km).Select(x => x.c).FirstOrDefault();

    static List<GuideCity> Load()
    {
        using var reader = new StreamReader(typeof(Guide).Assembly.GetManifestResourceStream("rehber.txt")!);
        var list = new List<GuideCity>();
        while (reader.ReadLine() is { } line)
        {
            if (line.Length < 3) continue;
            var f = line[2..].Split('|');
            switch (line[0])
            {
                case '#':
                    var (country, zone) = Countries[f[1]];
                    var ll = f[2].Split(',');
                    list.Add(new GuideCity { About = f[3], Destination = new Destination { Name = f[0], Country = country, CountryCode = f[1], TimeZone = zone, Lat = N(ll[0]), Lon = N(ll[1]) } });
                    break;
                case 'y': list[^1].Dishes.Add(new Tip(f[0], f[1])); break;
                case 'o': list[^1].Areas.Add(new Tip(f[0], f[1])); break;
                case 'g':
                    var c = list[^1];
                    var pos = f[4].Split(',');
                    var info = Categories.Of(f[1]);
                    var p = new Place
                    {
                        Id = $"rehber/{c.Destination.Name}/{f[0]}", Name = f[0], Category = f[1], VisitMinutes = int.Parse(f[2]), Description = f[3],
                        Lat = N(pos[0]), Lon = N(pos[1]), Kind = PlaceKind.Gezi, Interest = info.Interest, Indoor = info.Indoor, Score = 100 - c.Sights.Count * 3
                    };
                    p.DistanceKm = Math.Round(Geo.Km(c.Destination.Lat, c.Destination.Lon, p.Lat, p.Lon), 1);
                    c.Sights.Add(p);
                    break;
            }
        }
        return list;
    }

    static double N(string s) => double.Parse(s, CultureInfo.InvariantCulture);
}

public static class Categories
{
    public static (Interest Interest, bool Indoor, int Minutes) Of(string category) => category switch
    {
        "Müze" => (Interest.Muze | Interest.Tarih, true, 90),
        "Sanat galerisi" => (Interest.Muze, true, 60),
        "Cami" or "Kilise" or "Tapınak" or "Sinagog" => (Interest.Tarih, true, 45),
        "Tarihî yer" => (Interest.Tarih | Interest.Fotograf, false, 60),
        "Manzara noktası" => (Interest.Fotograf | Interest.Doga, false, 45),
        "Park ve bahçe" => (Interest.Doga, false, 60),
        "Plaj" => (Interest.Deniz, false, 150),
        "Şelale" => (Interest.Doga | Interest.Fotograf, false, 60),
        "Çarşı ve pazar" or "Alışveriş merkezi" => (Interest.Alisveris, true, 75),
        "Eğlence parkı" or "Hayvanat bahçesi" or "Akvaryum" => (Interest.Eglence, false, 150),
        _ => (Interest.Fotograf, false, 45)
    };
}
