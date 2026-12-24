using SmartTravel.Entities;

namespace SmartTravel.Services;

/// <summary>Yerleri günlere böler: yakın yerler aynı güne, kapalı mekânlar yağışlı güne gelir.</summary>
public static class Planner
{
    static int PerDay(Tempo t) => t switch { Tempo.Sakin => 3, Tempo.Normal => 4, _ => 6 };
    static readonly string[] ChildFriendly = ["Hayvanat bahçesi", "Akvaryum", "Eğlence parkı", "Park ve bahçe", "Plaj"];

    public static double Weight(Place p, TripRequest r)
    {
        var w = p.Score + 5;
        if (r.Interests != Interest.Yok && (p.Interest & r.Interests) != 0) w *= 1.6;
        if (r.Children > 0 && ChildFriendly.Contains(p.Category)) w *= 1.5;
        return w / (1 + p.DistanceKm / 25);
    }

    public static List<PlanItem> Build(TripRequest r, IReadOnlyList<Place> places, IReadOnlyList<DayWeather> weather,
        IReadOnlySet<string>? pinned = null, IReadOnlySet<string>? excluded = null, IReadOnlyList<Tip>? dishes = null)
    {
        places = places.Where(p => excluded?.Contains(p.Id) != true).ToList();
        var dish = 0;
        var perDay = PerDay(r.Tempo);
        var cold = weather.Count > 0 && weather.Average(w => w.Max) < 20;
        var pool = places.Where(p => p.Kind == PlaceKind.Gezi && !(cold && p.Category == "Plaj"))
            .OrderByDescending(p => pinned?.Contains(p.Id) == true).ThenByDescending(p => Weight(p, r)).Take(r.Days * perDay).ToList();

        // 1) Kümele: en önemli boştaki yeri al, en yakınlarını aynı güne ekle.
        var clusters = new List<List<Place>>();
        while (pool.Count > 0)
        {
            var seed = pool[0];
            var day = pool.OrderBy(p => Geo.Km(seed.Lat, seed.Lon, p.Lat, p.Lon)).Take(perDay).ToList();
            pool.RemoveAll(day.Contains);
            clusters.Add(day);
        }
        while (clusters.Count < r.Days) clusters.Add([]);

        // 2) Kapalı mekânı en çok olan kümeleri en yağışlı günlere ver.
        var order = Enumerable.Range(0, r.Days).ToArray();
        var byDay = new List<Place>?[r.Days];
        var left = clusters.ToList();
        foreach (var i in order.Where(i => WeatherOf(i)?.Rainy == true).OrderByDescending(i => WeatherOf(i)!.RainChance))
        {
            var best = left.OrderByDescending(c => c.Count == 0 ? -1 : c.Average(p => p.Indoor ? 1.0 : 0)).First();
            byDay[i] = best;
            left.Remove(best);
        }
        foreach (var i in order.Where(i => byDay[i] is null)) { byDay[i] = left[0]; left.RemoveAt(0); }

        var used = new HashSet<string>();
        var items = new List<PlanItem>();
        for (var i = 0; i < r.Days; i++) items.AddRange(BuildDay(i, byDay[i]!));
        return items;

        DayWeather? WeatherOf(int i) => weather.FirstOrDefault(w => w.Date == r.Start.AddDays(i));

        IEnumerable<PlanItem> BuildDay(int index, List<Place> stops)
        {
            var list = new List<PlanItem>();
            var w = WeatherOf(index);
            double lat = r.Destination.Lat, lon = r.Destination.Lon;
            var now = 9 * 60 + 30;
            bool lunch = false, coffee = false;
            var left = stops.ToList();
            while (left.Count > 0)
            {
                if (!lunch && now >= 12 * 60 + 15) { Eat("Öğle yemeği", 60, IsMeal, "Yakında kayıtlı bir restoran bulunamadı; çevreye bakın."); lunch = true; }
                if (lunch && !coffee && now >= 15 * 60 + 15) { Eat("Mola", 40, IsBreak, "Kısa bir dinlenme molası."); coffee = true; }
                var next = left.OrderBy(p => Geo.Km(lat, lon, p.Lat, p.Lon)).First();
                left.Remove(next);
                var (go, mode) = Geo.Travel(Geo.Km(lat, lon, next.Lat, next.Lon));
                if (now + go + next.VisitMinutes > 18 * 60 + 45) continue;
                var note = list.Count == 0 ? "Güne buradan başlayın." : $"Önceki duraktan yaklaşık {go} dk {mode}.";
                if (list.Count > 0) now += go;
                if (w?.Rainy == true && !next.Indoor) note += " Yağış bekleniyor, yağmurluk alın.";
                Add("Gezi", next, next.VisitMinutes, note);
            }
            if (!lunch) { now = Math.Max(now, 12 * 60 + 30); Eat("Öğle yemeği", 60, IsMeal, "Yakında kayıtlı bir restoran bulunamadı; çevreye bakın."); }
            if (stops.Count == 0)
            {
                list.Add(Item("Serbest", "Serbest zaman", "Bu gün için kayıtlı gezi noktası kalmadı; çevre ilçeler veya dinlenme için uygun.", now, 120));
                now += 120;
            }
            if (!coffee && now < 17 * 60 + 30) { now = Math.Max(now, 15 * 60 + 30); Eat("Mola", 45, IsBreak, "Kısa bir dinlenme molası."); }
            now = Math.Max(now + 15, 19 * 60);
            Eat("Akşam yemeği", 90, IsMeal, "Yakında kayıtlı bir restoran bulunamadı; çevreye bakın.");
            if (r.Tempo != Tempo.Sakin && r.Children == 0) Eat("Akşam", 75, IsEvening, "Akşam yürüyüşü.");
            return list;

            void Eat(string type, int minutes, Func<Place, bool> filter, string fallback)
            {
                var pick = places.Where(p => filter(p) && !used.Contains(p.Id))
                    .Select(p => (p, km: Geo.Km(lat, lon, p.Lat, p.Lon))).Where(x => x.km <= 1.5)
                    .OrderByDescending(x => (x.p.Score + 10) / (1 + x.km)).Select(x => x.p).FirstOrDefault();
                if (pick is null) { list.Add(Item(type, type, Dish(type) ?? fallback, now, minutes)); now += minutes; return; }
                now += Geo.Travel(Geo.Km(lat, lon, pick.Lat, pick.Lon)).Minutes;
                Add(type, pick, minutes, Hint(type, pick));
            }
            void Add(string type, Place p, int minutes, string note)
            {
                used.Add(p.Id);
                var item = Item(type, p.Name, note, now, minutes);
                (item.PlaceId, item.Lat, item.Lon) = (p.Id, p.Lat, p.Lon);
                list.Add(item);
                (lat, lon) = (p.Lat, p.Lon);
                now += minutes;
            }
            PlanItem Item(string type, string title, string note, int start, int minutes) => new()
            {
                Day = index + 1, Date = r.Start.AddDays(index), Type = type, Title = title, Note = note,
                Start = Clock(start), End = Clock(start + minutes)
            };
        }

        string? Dish(string type) => dishes is { Count: > 0 } && type.EndsWith("yemeği") ? $"Bu şehirde deneyin: {dishes[dish++ % dishes.Count].Name}." : null;
        string Hint(string type, Place p) => string.Join(" · ", new[] { p.Category, p.Address, Dish(type) ?? "" }.Where(s => s != ""));
        bool IsMeal(Place p) => p.Category == "Restoran";
        bool IsBreak(Place p) => p.Category is "Kafe" or "Pastane ve tatlıcı" or "Dondurmacı";
        bool IsEvening(Place p) => p.Category is "Kafe" or "Pastane ve tatlıcı" || (p.Category == "Bar" && (r.Interests & Interest.Eglence) != 0);
        static TimeOnly Clock(int minutes) => minutes >= 24 * 60 ? new TimeOnly(23, 59) : new TimeOnly(minutes / 60, minutes % 60);
    }
}
