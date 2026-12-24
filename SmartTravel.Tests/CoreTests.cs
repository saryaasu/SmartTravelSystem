using System.Net;
using System.Text;
using System.Text.Json;
using SmartTravel.Data;
using SmartTravel.Entities;
using SmartTravel.Services;
using Xunit;

namespace SmartTravel.Tests;

/// <summary>Ağa çıkmadan servis yanıtlarını taklit eder. Adlar uydurmadır.</summary>
sealed class FakeHandler(Func<HttpRequestMessage, string, (HttpStatusCode, string)> reply) : HttpMessageHandler
{
    public List<string> Calls { get; } = [];
    protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage req, CancellationToken ct)
    {
        var body = req.Content is null ? "" : Uri.UnescapeDataString((await req.Content.ReadAsStringAsync(ct)).Replace('+', ' '));
        Calls.Add(req.RequestUri + " " + body);
        var (code, text) = reply(req, body);
        return new HttpResponseMessage(code) { Content = new StringContent(text, Encoding.UTF8, "application/json") };
    }
}

public class CoreTests : IDisposable
{
    readonly string _dir = Directory.CreateTempSubdirectory("seyahat").FullName;
    public void Dispose() => Directory.Delete(_dir, true);

    static readonly DateOnly Today = new(2026, 12, 24);
    static Destination Rome => new() { Name = "Roma", Country = "İtalya", CountryCode = "IT", Region = "Lazio", Lat = 41.9, Lon = 12.5, TimeZone = "Europe/Rome" };
    static TripRequest Request(int days = 3) => new() { Destination = Rome, Start = Today.AddDays(5), Days = days, Adults = 2, TotalBudget = 60000 };

    static List<Place> Places(int sights = 20)
    {
        var list = new List<Place>();
        for (var i = 0; i < sights; i++)
            list.Add(new Place { Id = $"g{i}", Name = $"Gezi {i}", Kind = PlaceKind.Gezi, Category = "Müze", Indoor = i % 2 == 0, Score = 90 - i, VisitMinutes = 60, Lat = 41.9 + (i % 5) * 0.01, Lon = 12.5 + (i / 5) * 0.01 });
        for (var i = 0; i < 40; i++)
        {
            list.Add(new Place { Id = $"r{i}", Name = $"Lokanta {i}", Kind = PlaceKind.YemeIcme, Category = "Restoran", Score = 30, Lat = 41.9 + (i % 5) * 0.01, Lon = 12.5 + (i / 5) * 0.005 });
            list.Add(new Place { Id = $"k{i}", Name = $"Kafe {i}", Kind = PlaceKind.Oturma, Category = "Kafe", Score = 20, Lat = 41.9 + (i % 5) * 0.01, Lon = 12.5 + (i / 5) * 0.005 });
        }
        return list;
    }

    [Theory]
    [InlineData(1, Tempo.Sakin), InlineData(3, Tempo.Normal), InlineData(7, Tempo.Yogun), InlineData(21, Tempo.Normal)]
    public void Plan_her_gunu_doldurur_ve_saatler_cakismaz(int days, Tempo tempo)
    {
        var r = Request(days); r.Tempo = tempo;
        var plan = Planner.Build(r, Places(), []);
        Assert.Equal(Enumerable.Range(1, days), plan.Select(p => p.Day).Distinct());
        foreach (var day in plan.GroupBy(p => p.Day))
        {
            var items = day.ToList();
            for (var i = 1; i < items.Count; i++) Assert.True(items[i].Start >= items[i - 1].End, $"{items[i - 1].Title} / {items[i].Title}");
            Assert.Contains(items, i => i.Type == "Öğle yemeği");
            Assert.Contains(items, i => i.Type == "Akşam yemeği");
        }
        var ids = plan.Where(p => p.PlaceId != "").Select(p => p.PlaceId).ToList();
        Assert.Equal(ids.Count, ids.Distinct().Count());
    }

    [Fact]
    public void Plan_hic_yer_yokken_de_calisir()
    {
        var plan = Planner.Build(Request(), [], []);
        Assert.Equal(3, plan.Count(p => p.Type == "Serbest"));
    }

    [Fact]
    public void Yagisli_gune_kapali_mekanlar_gelir()
    {
        var places = new List<Place>();
        for (var i = 0; i < 4; i++)
        {
            places.Add(new Place { Id = $"acik{i}", Name = "Açık", Kind = PlaceKind.Gezi, Score = 90, Indoor = false, VisitMinutes = 45, Lat = 41.90, Lon = 12.50 + i * .001 });
            places.Add(new Place { Id = $"kapali{i}", Name = "Kapalı", Kind = PlaceKind.Gezi, Score = 50, Indoor = true, VisitMinutes = 45, Lat = 41.95, Lon = 12.55 + i * .001 });
        }
        var r = Request(2);
        var plan = Planner.Build(r, places, [new DayWeather { Date = r.Start, RainChance = 90, RainMm = 12, Max = 15 }]);
        Assert.All(plan.Where(p => p.Day == 1 && p.Type == "Gezi"), p => Assert.StartsWith("kapali", p.PlaceId));
    }

    [Fact]
    public void Valiz_havaya_ve_ulkeye_gore_degisir()
    {
        var r = Request();
        var winter = Packing.Build(r, [new DayWeather { Min = -4, Max = 3, SnowCm = 5, RainChance = 70, RainMm = 4 }]).Select(p => p.Name).ToList();
        Assert.Contains("Termal içlik", winter);
        Assert.Contains("Su geçirmez kışlık bot", winter);
        Assert.Contains("Pasaport ve kimlik", winter);
        Assert.DoesNotContain("Güneş kremi", winter);

        r.Interests = Interest.Deniz;
        r.Destination = new Destination { Name = "Antalya", CountryCode = "TR" };
        var summer = Packing.Build(r, [new DayWeather { Min = 24, Max = 34, Uv = 9 }]).Select(p => p.Name).ToList();
        Assert.Contains("Mayo veya bikini", summer);
        Assert.Contains("Güneş kremi", summer);
        Assert.DoesNotContain("Mont", summer);
        Assert.DoesNotContain("Pasaport ve kimlik", summer);

        r.Destination = new Destination { Name = "Londra", CountryCode = "GB" };
        Assert.Contains("Priz adaptörü", Packing.Build(r, []).Select(p => p.Name));
    }

    [Theory]
    [InlineData(1, 1000, BudgetLevel.Orta), InlineData(5, 33333, BudgetLevel.Ekonomik), InlineData(9, 0, BudgetLevel.Konforlu)]
    public void Butce_kalemleri_toplami_tutar(int days, int total, BudgetLevel level)
    {
        var r = Request(days); r.TotalBudget = total; r.BudgetLevel = level;
        var lines = BudgetPlan.Build(r);
        Assert.Equal(total, lines.Sum(l => l.Planned));
        Assert.All(lines, l => Assert.True(l.Planned >= 0));
    }

    [Fact]
    public void Yapilacaklar_gecmis_tarih_onermez() =>
        Assert.All(Todos.Build(Request(), Today), t => Assert.True(t.Due >= Today));

    [Fact]
    public async Task Uzak_tarih_icin_gecmis_yil_ortalamasi_kullanilir()
    {
        var handler = new FakeHandler((req, _) =>
        {
            var q = System.Web.HttpUtility.ParseQueryString(req.RequestUri!.Query);
            var s = q["start_date"]!;
            return (HttpStatusCode.OK, $$$"""{"daily":{"time":["{{{s}}}"],"temperature_2m_max":[30],"temperature_2m_min":[20],"precipitation_sum":[2],"snowfall_sum":[0],"wind_speed_10m_max":[10],"weather_code":[61]}}""");
        });
        using var api = new ApiClient(_dir, handler) { RetryDelay = TimeSpan.Zero };
        var r = Request(1); r.Start = new DateOnly(2027, 7, 10);
        var w = Assert.Single(await new TravelApi(api).WeatherAsync(r, Today, default));
        Assert.False(w.IsForecast);
        Assert.Equal(100, w.RainChance);
        Assert.Equal(3, handler.Calls.Count);
        Assert.All(handler.Calls, c => Assert.Contains("archive", c));
    }

    static string Dump(Trip t) => System.Text.Json.JsonSerializer.Serialize(t);

    Trip FullTrip()
    {
        var r = Request();
        r.Destination = Guide.Find("Roma")!.Destination;
        r.Origin = Guide.Find("Ankara")!.Destination;
        r.TotalBudget = 40000.5m;
        r.Interests = Interest.Tarih | Interest.Deniz;
        var t = TripService.Create(r, Today);
        TripService.Exclude(t, t.Plan.First(p => p.Type == "Gezi").PlaceId);
        TripService.Pin(t, t.OfKind(PlaceKind.Gezi).Last(p => !t.Excluded.Contains(p.Id)).Id);
        t.Weather = [new DayWeather { Date = r.Start, Min = -1.5, Max = 7.25, RainMm = 3, RainChance = 60, Uv = 2.5, Summary = "Yağmurlu", IsForecast = true }, new DayWeather { Date = r.Start.AddDays(1) }];
        t.Packing[0].Packed = true;
        t.Todos[1].Done = true;
        t.Budget[0].Spent = 1234.56m;
        t.RateToTry = 55.0412m;
        t.Notes = "Otel'in adı: \"Çınar\"; DROP TABLE Geziler; --";
        t.Warnings = ["Fotoğraflar alınamadı."];
        return t;
    }

    [Fact]
    public void Veritabani_geziyi_eksiksiz_geri_verir()
    {
        var file = Path.Combine(_dir, "gezi.db");
        var trip = FullTrip();
        new SqliteTripRepository(file).Save(trip);
        var db = new SqliteTripRepository(file); // uygulama yeniden açılmış gibi
        Assert.Equal(Dump(trip), Dump(db.Load(trip.Id)!));
        trip.Notes = "değişti";
        db.Save(trip);
        Assert.Equal(Dump(trip), Dump(db.Load(trip.Id)!));
        var header = Assert.Single(db.List());
        Assert.Equal("Roma", header.Request.Destination.Name);
        Assert.Equal("Ankara", header.Request.Origin!.Name);
    }

    [Fact]
    public void Silinen_gezinin_bagli_kayitlari_da_silinir()
    {
        var file = Path.Combine(_dir, "gezi.db");
        var db = new SqliteTripRepository(file);
        var (a, b) = (FullTrip(), FullTrip());
        db.Save(a);
        db.Save(b);
        db.Delete(a.Id);
        Assert.Null(db.Load(a.Id));
        Assert.Equal(Dump(b), Dump(db.Load(b.Id)!));
        db.Delete(b.Id);
        using var con = new Microsoft.Data.Sqlite.SqliteConnection($"Data Source={file};Pooling=False");
        con.Open();
        var tables = new List<string>();
        using (var cmd = con.CreateCommand())
        {
            cmd.CommandText = "SELECT name FROM sqlite_master WHERE type = 'table' AND name NOT LIKE 'sqlite_%'";
            using var r = cmd.ExecuteReader();
            while (r.Read()) tables.Add(r.GetString(0));
        }
        Assert.Equal(11, tables.Count);
        foreach (var table in tables)
        {
            using var cmd = con.CreateCommand();
            cmd.CommandText = $"SELECT COUNT(*) FROM {table}";
            Assert.Equal(0L, cmd.ExecuteScalar());
        }
    }

    [Fact]
    public void Eski_json_kayitlari_bir_kez_aktarilir()
    {
        var folder = Directory.CreateDirectory(Path.Combine(_dir, "geziler")).FullName;
        var trip = FullTrip();
        var json = new System.Text.Json.JsonSerializerOptions { Converters = { new System.Text.Json.Serialization.JsonStringEnumConverter() } };
        File.WriteAllText(Path.Combine(folder, trip.Id + ".json"), System.Text.Json.JsonSerializer.Serialize(trip, json), Encoding.UTF8);
        File.WriteAllText(Path.Combine(folder, "bozuk.json"), "{");
        var db = new SqliteTripRepository(Path.Combine(_dir, "gezi.db"));
        Assert.Equal(1, OldTripFiles.Import(folder, db));
        Assert.Equal(Dump(trip), Dump(db.Load(trip.Id)!));
        Assert.Equal(0, OldTripFiles.Import(folder, db));
        Assert.True(File.Exists(Path.Combine(folder, trip.Id + ".json.aktarildi")));
    }

    [Fact]
    public void Takvim_ozel_karakterleri_kacirir()
    {
        var trip = new Trip { Request = Request(1), Places = [new Place { Id = "1", Name = "<b>A, B; C</b>", Kind = PlaceKind.Gezi, Lat = 41.9, Lon = 12.5, VisitMinutes = 60 }] };
        trip.Plan = Planner.Build(trip.Request, trip.Places, []);
        var ics = Ics.Build(trip);
        Assert.Contains(@"A\, B\; C", ics);
        Assert.All(ics.Split("\r\n"), l => Assert.True(Encoding.UTF8.GetByteCount(l) <= 75));
    }

    [Fact]
    public void Rota_baglantisi_en_fazla_dokuz_ara_durak_icerir()
    {
        var url = Links.Route(Enumerable.Range(0, 20).Select(i => (41.0 + i, 29.0)).ToList());
        Assert.Equal(9, Uri.UnescapeDataString(url.Split("waypoints=")[1]).Split('|').Length);
    }

    [Fact]
    public void Rehber_eksiksiz_ve_konumlar_sehrin_cevresinde()
    {
        Assert.True(Guide.Cities.Count >= 36);
        foreach (var c in Guide.Cities)
        {
            Assert.InRange(c.Sights.Count, 5, 12);
            Assert.True(c.Dishes.Count >= 2 && c.Areas.Count >= 2, c.Destination.Name);
            Assert.All(c.Sights, p => Assert.True(p.DistanceKm < 80, $"{c.Destination.Name}/{p.Name} {p.DistanceKm} km"));
            Assert.NotNull(TimeZoneInfo.FindSystemTimeZoneById(c.Destination.TimeZone));
            Assert.NotNull(Countries.Find(c.Destination.CountryCode));
        }
        Assert.Equal("Göreme", Guide.Find("KAPADOKYA")!.Destination.Name);
        Assert.Equal("İzmir", Guide.Find("izmir")!.Destination.Name);
        Assert.Equal("Londra", Guide.Find("London")!.Destination.Name);
        Assert.Null(Guide.Find("Yokşehir"));
    }

    [Fact]
    public void Internet_olmadan_hazir_rehberle_plan_cikar()
    {
        var r = Request(); r.Destination = Guide.Find("Roma")!.Destination;
        var t = TripService.Create(r, Today);
        Assert.True(t.Plan.Count(p => p.Type == "Gezi") >= 8);
        Assert.Contains(t.Plan, p => p.Note.Contains("Carbonara"));
        Assert.NotEmpty(t.Packing);
    }

    [Fact]
    public void Cikarilan_yer_plandan_duser_sabitlenen_girer()
    {
        var r = Request(1); r.Destination = Guide.Find("Roma")!.Destination;
        var t = TripService.Create(r, Today);
        var first = t.Plan.First(p => p.Type == "Gezi").PlaceId;
        TripService.Exclude(t, first);
        Assert.DoesNotContain(t.Plan, p => p.PlaceId == first);
        var last = t.OfKind(PlaceKind.Gezi).Last(p => p.Id != first && p.VisitMinutes <= 90).Id;
        TripService.Pin(t, last);
        Assert.Contains(t.Plan, p => p.PlaceId == last);
    }

    const string Photon = """
        {"features":[
          {"properties":{"osm_type":"N","osm_id":1,"osm_key":"amenity","osm_value":"restaurant","name":"Deneme Lokantası","street":"Via X","housenumber":"3"},"geometry":{"coordinates":[12.481,41.897]}},
          {"properties":{"osm_type":"N","osm_id":2,"osm_key":"amenity","osm_value":"cafe"},"geometry":{"coordinates":[12.481,41.897]}},
          {"properties":{"osm_type":"N","osm_id":3,"osm_key":"tourism","osm_value":"museum","name":"Küçük Müze"},"geometry":{"coordinates":[12.483,41.899]}}]}
        """;

    [Fact]
    public async Task Internet_verisi_plana_eklenir()
    {
        var handler = new FakeHandler((req, _) => req.RequestUri!.Host switch
        {
            "photon.komoot.io" => (HttpStatusCode.OK, Photon),
            "api.frankfurter.dev" => (HttpStatusCode.OK, """[{"date":"2026-12-23","base":"EUR","quote":"TRY","rate":50.25}]"""),
            "tr.wikipedia.org" => (HttpStatusCode.OK, """{"query":{"redirects":[{"from":"Kolezyum","to":"Colosseum"}],"pages":{"1":{"title":"Colosseum","extract":"https://a.b/c x\n y","thumbnail":{"source":"https://upload.wikimedia.org/a.jpg"},"coordinates":[{"lat":41.8902,"lon":12.4922}]},"2":{"title":"Trevi Çeşmesi","thumbnail":{"source":"https://yanlis"},"coordinates":[{"lat":10,"lon":10}]}}}}"""),
            "api.open-meteo.com" => (HttpStatusCode.OK, """{"daily":{"time":["2026-12-29","2026-12-30","2026-12-31"],"weather_code":[0,61,1],"temperature_2m_max":[12.4,10,9],"temperature_2m_min":[3.1,4,2],"precipitation_sum":[0,8,0],"precipitation_probability_max":[5,90,0]}}"""),
            _ => (HttpStatusCode.NotFound, "{}")
        });
        using var api = new ApiClient(_dir, handler) { RetryDelay = TimeSpan.Zero };
        var r = Request(); r.Destination = Guide.Find("Roma")!.Destination;
        var t = TripService.Create(r, Today);
        var gate = new object();
        await new TripService(new TravelApi(api)).EnrichAsync(t, Today, a => { lock (gate) a(); }, default);
        Assert.Empty(t.Warnings);
        Assert.Equal(50.25m, t.RateToTry);
        Assert.Contains(t.Plan, p => p.Title == "Deneme Lokantası");
        Assert.StartsWith("https://upload", t.Places.Single(p => p.Name == "Kolezyum").PhotoUrl);
        Assert.Equal("", t.Places.Single(p => p.Name == "Trevi Çeşmesi").PhotoUrl);
        Assert.Equal("Roma 2 saat geride", Report.TimeDifference(r));
        var before = handler.Calls.Count;
        await new TripService(new TravelApi(api)).EnrichAsync(t, Today, a => { lock (gate) a(); }, default);
        // İkinci seferde yalnızca yeni bulunan yerlerin başlıkları sorulur, gerisi önbellekten gelir.
        Assert.All(handler.Calls.Skip(before), c => Assert.Contains("tr.wikipedia.org", c));
    }

    [Fact]
    public async Task Sunucular_yanit_vermezse_sure_dolunca_biter_ve_plan_kalir()
    {
        using var api = new ApiClient(_dir, new Hanging());
        var r = Request(); r.Destination = Guide.Find("Roma")!.Destination;
        var t = TripService.Create(r, Today);
        var gate = new object();
        var clock = System.Diagnostics.Stopwatch.StartNew();
        await new TripService(new TravelApi(api)) { Limit = TimeSpan.FromSeconds(1) }.EnrichAsync(t, Today, a => { lock (gate) a(); }, default);
        Assert.True(clock.Elapsed < TimeSpan.FromSeconds(4));
        Assert.NotEmpty(t.Warnings);
        Assert.Contains(t.Plan, p => p.Type == "Gezi");
        Assert.Contains(Report.Build(t, true), b => b.Kind == BlockKind.Warning);
    }

    [Fact]
    public async Task Harita_parcasi_dogru_hesaplanir_ve_engel_kodu_gorulur()
    {
        Assert.Equal("https://tile.openstreetmap.org/13/4755/3071.png", MapSource.Osm.TileUrl(41.0082, 28.9784, 13));
        using var api = new ApiClient(_dir, new FakeHandler((_, _) => ((HttpStatusCode)418, "")));
        Assert.Equal(418, await api.StatusAsync(MapSource.Osm.TileUrl(41, 29, 13)));
    }

    sealed class Hanging : HttpMessageHandler
    {
        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage req, CancellationToken ct)
        {
            await Task.Delay(Timeout.Infinite, ct);
            return null!;
        }
    }
}
