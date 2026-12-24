using SmartTravel.Data;
using SmartTravel.Entities;

namespace SmartTravel.Services;

/// <summary>
/// Geziyi iki adımda hazırlar. Create hemen bir plan verir (hazır rehber, listeler, bütçe).
/// EnrichAsync internetten gelenleri ekler; her kaynak bağımsızdır ve toplam süre sınırlıdır.
/// </summary>
public sealed class TripService(TravelApi api)
{
    public TimeSpan Limit { get; init; } = TimeSpan.FromSeconds(40);

    public static Trip Create(TripRequest r, DateOnly today)
    {
        var trip = new Trip { Request = r };
        if (Guide.Near(r.Destination) is { } g)
        {
            trip.About = g.About;
            trip.Dishes = [.. g.Dishes];
            trip.Areas = [.. g.Areas];
            trip.Places = g.Sights.Select(Copy).ToList();
        }
        trip.Todos = Todos.Build(r, today);
        trip.Budget = BudgetPlan.Build(r);
        trip.Packing = Packing.Build(r, []);
        Replan(trip);
        return trip;
    }

    public static void Replan(Trip t) => t.Plan = Planner.Build(t.Request, t.Places, t.Weather, t.Pinned, t.Excluded, t.Dishes);

    /// <param name="changed">Her yeni veri geldiğinde çağrılır. Trip yalnızca bu çağrının içinde değişir.</param>
    public async Task EnrichAsync(Trip trip, DateOnly today, Action<Action> changed, CancellationToken ct)
    {
        using var limit = CancellationTokenSource.CreateLinkedTokenSource(ct);
        limit.CancelAfter(Limit);
        var stop = limit.Token;
        var r = trip.Request;
        var d = r.Destination;
        var hasGuide = Guide.Near(d) is not null;
        changed(trip.Warnings.Clear);

        var weather = Try("Hava durumu", async () =>
        {
            var w = await api.WeatherAsync(r, today, stop);
            if (w.Count == 0) return;
            changed(() =>
            {
                trip.Weather = w;
                var packed = trip.Packing.Where(p => p.Packed).Select(p => p.Name).ToHashSet();
                var own = trip.Packing.Where(p => p.Group == Packing.Own).ToList();
                trip.Packing = [.. Packing.Build(r, w), .. own];
                foreach (var p in trip.Packing) p.Packed |= packed.Contains(p.Name);
                Replan(trip);
            });
        });
        var rate = Try("Döviz kuru", async () =>
        {
            if (!r.IsAbroad || Countries.Find(d.CountryCode) is not { } c) return;
            if (await api.RateToTryAsync(c.Currency, stop) is { } x) changed(() => (trip.RateToTry, trip.RateDate) = (x.Rate, x.Date));
        });
        var photos = Try(hasGuide ? "Fotoğraflar" : "Vikipedi bilgileri", () => WikiAsync(trip, hasGuide, changed, stop));
        var places = PlacesAsync();
        await Task.WhenAll(weather, rate, photos, places);
        ct.ThrowIfCancellationRequested();

        async Task PlacesAsync()
        {
            await Try("Çevredeki gezi noktaları", async () => Add(await api.NearbyAsync(d.Lat, d.Lon, r.RadiusKm, TravelApi.SightTags, d, stop)));
            // Restoran ve kafeleri şehir merkezinde değil, her günün gezildiği yerde ara.
            var spots = trip.Plan.Where(p => p.Type == "Gezi").GroupBy(p => p.Day).Take(6)
                .Select(g => (Lat: g.Average(p => p.Lat), Lon: g.Average(p => p.Lon))).ToList();
            if (spots.Count == 0) spots.Add((d.Lat, d.Lon));
            await Try("Restoranlar", async () => { foreach (var s in spots) Add(await api.NearbyAsync(s.Lat, s.Lon, 3, TravelApi.MealTags, d, stop)); });
            await Try("Kafeler ve parklar", async () => { foreach (var s in spots) Add(await api.NearbyAsync(s.Lat, s.Lon, 3, TravelApi.SitTags, d, stop)); });
            await Try("Konaklama", async () => Add(await api.NearbyAsync(d.Lat, d.Lon, 5, TravelApi.StayTags, d, stop)));
            await Try("Sağlık noktaları", async () => Add(await api.NearbyAsync(d.Lat, d.Lon, 5, TravelApi.HelpTags, d, stop)));
        }

        void Add(List<Place> found) => changed(() =>
        {
            foreach (var p in found)
                if (!trip.Places.Any(x => x.Id == p.Id || x.Kind == p.Kind && Same(x, p))) trip.Places.Add(p);
            Replan(trip);
        });

        async Task Try(string what, Func<Task> work)
        {
            try { await work(); }
            catch (OperationCanceledException) when (ct.IsCancellationRequested) { throw; }
            catch (Exception e) when (e is HttpRequestException or OperationCanceledException or System.Text.Json.JsonException
                                          or InvalidOperationException or KeyNotFoundException or FormatException)
            {
                changed(() => trip.Warnings.Add($"{what} alınamadı."));
            }
        }
    }

    async Task WikiAsync(Trip trip, bool hasGuide, Action<Action> changed, CancellationToken ct)
    {
        var d = trip.Request.Destination;
        var names = trip.Places.Where(p => p.Kind == PlaceKind.Gezi).Select(p => p.Name).Prepend(d.Name).Distinct().ToList();
        var byTitle = await api.WikiByTitleAsync(names, ct);
        changed(() =>
        {
            foreach (var w in byTitle)
            {
                if (w.Title == d.Name && w.Lat is { } la && Geo.Km(la, w.Lon!.Value, d.Lat, d.Lon) < 60)
                {
                    trip.PhotoUrl = w.Photo;
                    if (trip.About == "") trip.About = w.Text;
                }
                // Aynı adlı başka bir yerin fotoğrafını koymamak için konumu denetle.
                foreach (var p in trip.Places.Where(p => p.Name == w.Title && w.Lat is { } lat && Geo.Km(lat, w.Lon!.Value, p.Lat, p.Lon) < 3)) p.PhotoUrl = w.Photo;
            }
        });
        var near = await api.WikiNearAsync(d, ct);
        changed(() =>
        {
            foreach (var w in near.Where(w => w.Lat is not null))
            {
                var match = trip.Places.FirstOrDefault(p => p.Kind == PlaceKind.Gezi && Geo.Km(p.Lat, p.Lon, w.Lat!.Value, w.Lon!.Value) < 0.4 && SameName(p.Name, w.Title));
                if (match is not null)
                {
                    if (match.PhotoUrl == "") match.PhotoUrl = w.Photo;
                    if (match.Description == "") { match.Description = w.Text; match.Score = Math.Min(95, match.Score + 30); }
                }
                else if (!hasGuide && WikiCategory(w) is { } category)
                {
                    var info = Categories.Of(category);
                    trip.Places.Add(new Place
                    {
                        Id = "wiki/" + w.Title, Name = w.Title, Category = category, Kind = PlaceKind.Gezi, Description = w.Text, PhotoUrl = w.Photo, Score = 60,
                        Lat = w.Lat!.Value, Lon = w.Lon!.Value, Interest = info.Interest, Indoor = info.Indoor, VisitMinutes = info.Minutes,
                        DistanceKm = Math.Round(Geo.Km(d.Lat, d.Lon, w.Lat.Value, w.Lon.Value), 1)
                    });
                }
            }
            Replan(trip);
        });
    }

    static readonly (string Word, string Category)[] Words =
    [
        ("müze", "Müze"), ("cami", "Cami"), ("kilise", "Kilise"), ("katedral", "Kilise"), ("bazilika", "Kilise"), ("sinagog", "Sinagog"), ("tapına", "Tapınak"),
        ("saray", "Tarihî yer"), ("kalesi", "Tarihî yer"), ("antik", "Tarihî yer"), ("anıt", "Tarihî yer"), ("manastır", "Tarihî yer"), ("medrese", "Tarihî yer"),
        ("köprü", "Görülecek yer"), ("kule", "Manzara noktası"), ("çeşme", "Görülecek yer"), ("meydan", "Görülecek yer"), ("çarşı", "Çarşı ve pazar"),
        ("park", "Park ve bahçe"), ("plaj", "Plaj"), ("şelale", "Şelale")
    ];

    /// <summary>Maddenin adında gezilecek yer türü geçmiyorsa (okul, mahalle, olay) alınmaz.</summary>
    static string? WikiCategory(TravelApi.WikiPage w)
    {
        var t = w.Title.ToLower(Tr.Culture);
        return Words.FirstOrDefault(k => t.Contains(k.Word)).Category;
    }

    static bool Same(Place a, Place b) => Geo.Km(a.Lat, a.Lon, b.Lat, b.Lon) < (a.Id.StartsWith("rehber/") ? 0.12 : 0.08) && (a.Id.StartsWith("rehber/") || SameName(a.Name, b.Name));

    static bool SameName(string a, string b)
    {
        static HashSet<string> W(string s) => s.ToLower(Tr.Culture).Split([' ', '\'', '’', '-', '.', ','], StringSplitOptions.RemoveEmptyEntries).Where(x => x.Length > 3).ToHashSet();
        return string.Equals(a, b, StringComparison.CurrentCultureIgnoreCase) || W(a).Overlaps(W(b));
    }

    static Place Copy(Place p) => new()
    {
        Id = p.Id, Name = p.Name, Kind = p.Kind, Category = p.Category, Lat = p.Lat, Lon = p.Lon, Score = p.Score, Description = p.Description,
        Indoor = p.Indoor, VisitMinutes = p.VisitMinutes, DistanceKm = p.DistanceKm, Interest = p.Interest
    };

    /// <summary>Plandaki bir yeri çıkarır; yerine yakındaki sıradaki öneri gelir.</summary>
    public static void Exclude(Trip t, string placeId)
    {
        t.Pinned.Remove(placeId);
        t.Excluded.Add(placeId);
        Replan(t);
    }

    public static void Pin(Trip t, string placeId)
    {
        t.Excluded.Remove(placeId);
        if (!t.Pinned.Remove(placeId)) t.Pinned.Add(placeId);
        Replan(t);
    }
}
