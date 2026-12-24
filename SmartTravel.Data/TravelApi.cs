using System.Text.RegularExpressions;
using System.Globalization;
using System.Text.Json;
using SmartTravel.Entities;

namespace SmartTravel.Data;

/// <summary>İnternetten yer, hava, kur ve fotoğraf verisi getirir. Hiçbiri anahtar istemez.</summary>
public sealed class TravelApi(ApiClient api)
{
    static string N(double v) => v.ToString("0.#####", CultureInfo.InvariantCulture);
    static string D(DateOnly d) => d.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
    static string S(JsonElement e, string name) =>
        e.ValueKind == JsonValueKind.Object && e.TryGetProperty(name, out var v)
            ? v.ValueKind == JsonValueKind.String ? v.GetString()!.Trim() : v.ValueKind == JsonValueKind.Null ? "" : v.ToString()
            : "";

    // ---------- Şehir arama ----------
    public async Task<List<Destination>> SearchAsync(string text, CancellationToken ct = default)
    {
        var name = text.Trim();
        var found = new List<Destination>();
        if (Guide.Find(name) is { } g) found.Add(g.Destination);
        if (name.Length < 2) return found;
        try
        {
            using var doc = await api.GetJsonAsync($"https://geocoding-api.open-meteo.com/v1/search?name={Uri.EscapeDataString(name)}&count=10&language=tr&format=json", TimeSpan.FromDays(60), ct);
            if (doc.RootElement.TryGetProperty("results", out var results))
                found.AddRange(results.EnumerateArray().Select(r => new Destination
                {
                    Name = S(r, "name"), Country = S(r, "country").Replace("Türkiye Cumhuriyeti", "Türkiye"), CountryCode = S(r, "country_code"),
                    Region = S(r, "admin1"), TimeZone = S(r, "timezone"),
                    Lat = r.GetProperty("latitude").GetDouble(), Lon = r.GetProperty("longitude").GetDouble(),
                    Population = r.TryGetProperty("population", out var p) && p.TryGetInt64(out var n) ? n : 0
                })
                // Adı birebir tutan ve kalabalık olan önce gelsin.
                .OrderByDescending(x => string.Compare(x.Name, name, Tr.Culture, CompareOptions.IgnoreCase) == 0)
                .ThenByDescending(x => x.Population)
                .Where(x => found.Count == 0 || Geo.Km(x.Lat, x.Lon, found[0].Lat, found[0].Lon) > 25));
        }
        catch (HttpRequestException) when (found.Count > 0) { /* rehberdeki şehir yeterli */ }
        return found;
    }

    // ---------- Yerler (Photon, OpenStreetMap verisi) ----------
    public static readonly string[] SightTags = ["tourism:museum", "tourism:attraction", "tourism:viewpoint", "tourism:gallery", "tourism:theme_park", "tourism:zoo",
        "tourism:aquarium", "historic:castle", "historic:archaeological_site", "historic:ruins", "historic:monument", "natural:beach", "natural:waterfall"];
    public static readonly string[] MealTags = ["amenity:restaurant"];
    public static readonly string[] SitTags = ["amenity:cafe", "amenity:ice_cream", "amenity:bar", "shop:pastry", "leisure:park"];
    public static readonly string[] StayTags = ["tourism:hotel", "tourism:hostel", "tourism:guest_house"];
    public static readonly string[] HelpTags = ["amenity:pharmacy", "amenity:hospital", "amenity:police"];

    /// <summary>Noktaya en yakın, verilen türde en çok 50 yer.</summary>
    public async Task<List<Place>> NearbyAsync(double lat, double lon, int km, string[] tags, Destination center, CancellationToken ct)
    {
        // Koordinatı yuvarlamak aynı bölge için önbelleğin yeniden kullanılmasını sağlar.
        var url = $"https://photon.komoot.io/reverse?lat={Math.Round(lat, 3).ToString(CultureInfo.InvariantCulture)}&lon={Math.Round(lon, 3).ToString(CultureInfo.InvariantCulture)}&radius={km}&limit=50"
                  + string.Concat(tags.Select(t => "&osm_tag=" + t));
        using var doc = await api.GetJsonAsync(url, TimeSpan.FromDays(14), ct);
        return ParsePhoton(doc.RootElement, center);
    }

    public static List<Place> ParsePhoton(JsonElement root, Destination center)
    {
        var list = new List<Place>();
        if (!root.TryGetProperty("features", out var features)) return list;
        foreach (var f in features.EnumerateArray())
        {
            var p = f.GetProperty("properties");
            var name = S(p, "name");
            if (name == "" || Classify(S(p, "osm_key"), S(p, "osm_value")) is not { } k) continue;
            var c = f.GetProperty("geometry").GetProperty("coordinates");
            var info = Categories.Of(k.Category);
            var address = string.Join(" ", new[] { S(p, "street"), S(p, "housenumber") }.Where(x => x != ""));
            var place = new Place
            {
                Id = S(p, "osm_type") + S(p, "osm_id"), Name = name, Kind = k.Kind, Category = k.Category,
                Interest = info.Interest, Indoor = k.Kind != PlaceKind.Gezi && k.Category != "Park" || info.Indoor, VisitMinutes = info.Minutes,
                Lon = c[0].GetDouble(), Lat = c[1].GetDouble(), Score = k.Score,
                Address = address != "" ? address : S(p, "district")
            };
            place.DistanceKm = Math.Round(Geo.Km(center.Lat, center.Lon, place.Lat, place.Lon), 1);
            list.Add(place);
        }
        return list.DistinctBy(p => (p.Name.ToLower(Tr.Culture), Math.Round(p.Lat, 3))).ToList();
    }

    static (PlaceKind Kind, string Category, double Score)? Classify(string key, string value) => (key, value) switch
    {
        ("tourism", "museum") => (PlaceKind.Gezi, "Müze", 38),
        ("tourism", "gallery") => (PlaceKind.Gezi, "Sanat galerisi", 18),
        ("tourism", "viewpoint") => (PlaceKind.Gezi, "Manzara noktası", 26),
        ("tourism", "theme_park") => (PlaceKind.Gezi, "Eğlence parkı", 34),
        ("tourism", "zoo") => (PlaceKind.Gezi, "Hayvanat bahçesi", 36),
        ("tourism", "aquarium") => (PlaceKind.Gezi, "Akvaryum", 34),
        ("tourism", "attraction") => (PlaceKind.Gezi, "Görülecek yer", 34),
        ("historic", "castle") => (PlaceKind.Gezi, "Tarihî yer", 42),
        ("historic", "archaeological_site") => (PlaceKind.Gezi, "Tarihî yer", 34),
        ("historic", "ruins" or "monument") => (PlaceKind.Gezi, "Tarihî yer", 28),
        ("natural", "beach") => (PlaceKind.Gezi, "Plaj", 34),
        ("natural", "waterfall") => (PlaceKind.Gezi, "Şelale", 36),
        ("amenity", "restaurant") => (PlaceKind.YemeIcme, "Restoran", 30),
        ("amenity", "cafe") => (PlaceKind.Oturma, "Kafe", 30),
        ("amenity", "ice_cream") => (PlaceKind.YemeIcme, "Dondurmacı", 22),
        ("amenity", "bar") => (PlaceKind.Oturma, "Bar", 18),
        ("shop", "pastry") => (PlaceKind.YemeIcme, "Pastane ve tatlıcı", 28),
        ("leisure", "park") => (PlaceKind.Oturma, "Park", 20),
        ("tourism", "hotel") => (PlaceKind.Konaklama, "Otel", 30),
        ("tourism", "hostel") => (PlaceKind.Konaklama, "Hostel", 26),
        ("tourism", "guest_house") => (PlaceKind.Konaklama, "Pansiyon", 28),
        ("amenity", "hospital") => (PlaceKind.Acil, "Hastane", 30),
        ("amenity", "pharmacy") => (PlaceKind.Acil, "Eczane", 20),
        ("amenity", "police") => (PlaceKind.Acil, "Polis", 20),
        _ => null
    };

    // ---------- Vikipedi: fotoğraf ve kısa tanıtım ----------
    public sealed record WikiPage(string Title, string Text, string Photo, double? Lat, double? Lon);

    public Task<List<WikiPage>> WikiByTitleAsync(IEnumerable<string> titles, CancellationToken ct) =>
        WikiAsync("&redirects=1&titles=" + Uri.EscapeDataString(string.Join("|", titles.Take(50))), ct);

    public Task<List<WikiPage>> WikiNearAsync(Destination d, CancellationToken ct) =>
        WikiAsync($"&generator=geosearch&ggscoord={N(d.Lat)}%7C{N(d.Lon)}&ggsradius=10000&ggslimit=50", ct);

    async Task<List<WikiPage>> WikiAsync(string query, CancellationToken ct)
    {
        using var doc = await api.GetJsonAsync("https://tr.wikipedia.org/w/api.php?action=query&format=json&prop=pageimages%7Cextracts%7Ccoordinates"
            + "&piprop=thumbnail&pithumbsize=500&pilimit=50&exintro=1&explaintext=1&exsentences=2&exlimit=20&colimit=50" + query, TimeSpan.FromDays(60), ct);
        var list = new List<WikiPage>();
        if (!doc.RootElement.TryGetProperty("query", out var q) || !q.TryGetProperty("pages", out var pages)) return list;
        // Yönlendirilen başlıkları aranan adla da eşleyebilmek için geri çevir.
        var from = new Dictionary<string, string>();
        foreach (var kind in new[] { "redirects", "normalized" })
            if (q.TryGetProperty(kind, out var arr))
                foreach (var m in arr.EnumerateArray()) from[S(m, "to")] = S(m, "from");
        foreach (var p in pages.EnumerateObject().Select(x => x.Value))
        {
            double? lat = null, lon = null;
            if (p.TryGetProperty("coordinates", out var c) && c.GetArrayLength() > 0) (lat, lon) = (c[0].GetProperty("lat").GetDouble(), c[0].GetProperty("lon").GetDouble());
            var title = S(p, "title");
            var photo = p.TryGetProperty("thumbnail", out var t) ? S(t, "source") : "";
            list.Add(new WikiPage(title, Regex.Replace(S(p, "extract"), @"https?://\S+|\s+", " ").Trim(), photo, lat, lon));
            if (from.TryGetValue(title, out var asked)) list.Add(list[^1] with { Title = asked });
        }
        return list;
    }

    public Task<byte[]> PhotoAsync(string url, CancellationToken ct) => api.GetAsync(url, TimeSpan.FromDays(90), null, ct);

    // ---------- Hava ----------
    const string Common = "weather_code,temperature_2m_max,temperature_2m_min,precipitation_sum,snowfall_sum,wind_speed_10m_max";

    /// <summary>Yakın tarih için tahmin, uzak tarih için son üç yılın aynı günlerinin ortalaması.</summary>
    public async Task<List<DayWeather>> WeatherAsync(TripRequest r, DateOnly today, CancellationToken ct)
    {
        var d = r.Destination;
        var where = $"latitude={N(d.Lat)}&longitude={N(d.Lon)}&timezone=auto";
        var result = new List<DayWeather>();
        var lastForecast = today.AddDays(14);
        if (r.Start >= today && r.Start <= lastForecast)
        {
            var end = r.End < lastForecast ? r.End : lastForecast;
            using var doc = await api.GetJsonAsync($"https://api.open-meteo.com/v1/forecast?{where}&daily={Common},precipitation_probability_max,uv_index_max&start_date={D(r.Start)}&end_date={D(end)}",
                TimeSpan.FromHours(3), ct);
            result.AddRange(ParseDaily(doc.RootElement, true));
        }
        var from = result.Count == 0 ? r.Start : result[^1].Date.AddDays(1);
        if (from > r.End) return result;

        // Arşiv yaklaşık 5 gün geriden gelir; henüz yaşanmamış yılı atla.
        var years = Enumerable.Range(1, 6).Select(y => -y).Where(y => r.End.AddYears(y) < today.AddDays(-7)).Take(3).ToList();
        var perYear = new List<List<DayWeather>>();
        foreach (var y in years)
        {
            using var doc = await api.GetJsonAsync($"https://archive-api.open-meteo.com/v1/archive?{where}&daily={Common}&start_date={D(from.AddYears(y))}&end_date={D(r.End.AddYears(y))}",
                TimeSpan.FromDays(60), ct);
            perYear.Add(ParseDaily(doc.RootElement, false));
        }
        for (var i = 0; from.AddDays(i) <= r.End; i++)
        {
            var same = perYear.Where(y => i < y.Count).Select(y => y[i]).ToList();
            if (same.Count == 0) continue;
            var min = same.Average(x => x.Min);
            var max = same.Average(x => x.Max);
            var wet = same.Count(x => x.RainMm >= 1);
            result.Add(new DayWeather
            {
                Date = from.AddDays(i), Min = Math.Round(min), Max = Math.Round(max),
                RainMm = Math.Round(same.Average(x => x.RainMm), 1), SnowCm = Math.Round(same.Average(x => x.SnowCm), 1),
                RainChance = (int)Math.Round(100.0 * wet / same.Count), WindKmh = Math.Round(same.Average(x => x.WindKmh)),
                Summary = $"Geçmiş {same.Count} yılın {wet} tanesinde yağışlı"
            });
        }
        return result;
    }

    public static List<DayWeather> ParseDaily(JsonElement root, bool forecast)
    {
        var daily = root.GetProperty("daily");
        double? V(string name, int i) => daily.TryGetProperty(name, out var a) && i < a.GetArrayLength() && a[i].ValueKind == JsonValueKind.Number ? a[i].GetDouble() : null;
        var list = new List<DayWeather>();
        var times = daily.GetProperty("time");
        for (var i = 0; i < times.GetArrayLength(); i++)
        {
            if (V("temperature_2m_max", i) is not { } max || V("temperature_2m_min", i) is not { } min) continue;
            list.Add(new DayWeather
            {
                Date = DateOnly.ParseExact(times[i].GetString()!, "yyyy-MM-dd", CultureInfo.InvariantCulture),
                Min = Math.Round(min), Max = Math.Round(max),
                RainMm = V("precipitation_sum", i) ?? 0, SnowCm = V("snowfall_sum", i) ?? 0,
                RainChance = (int)(V("precipitation_probability_max", i) ?? 0),
                WindKmh = Math.Round(V("wind_speed_10m_max", i) ?? 0), Uv = V("uv_index_max", i),
                Summary = CodeText((int)(V("weather_code", i) ?? -1)), IsForecast = forecast
            });
        }
        return list;
    }

    static string CodeText(int c) => c switch
    {
        0 => "Açık", 1 => "Çoğunlukla açık", 2 => "Parçalı bulutlu", 3 => "Kapalı", 45 or 48 => "Sisli",
        >= 51 and <= 57 => "Çiseleyen yağmur", >= 61 and <= 67 => "Yağmurlu", >= 71 and <= 77 => "Karlı",
        >= 80 and <= 82 => "Sağanak", 85 or 86 => "Kar sağanağı", >= 95 => "Gök gürültülü", _ => ""
    };

    // ---------- Kur ----------
    public async Task<(decimal Rate, string Date)?> RateToTryAsync(string currency, CancellationToken ct)
    {
        if (currency == "TRY") return (1, "");
        using var doc = await api.GetJsonAsync($"https://api.frankfurter.dev/v2/rates?base={currency}&quotes=TRY", TimeSpan.FromHours(12), ct);
        var root = doc.RootElement;
        var row = root.ValueKind == JsonValueKind.Array ? root.EnumerateArray().FirstOrDefault() : root;
        if (row.ValueKind != JsonValueKind.Object || !row.TryGetProperty("rate", out var rate)) return null;
        return (rate.GetDecimal(), S(row, "date"));
    }
}
