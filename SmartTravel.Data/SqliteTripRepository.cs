using System.Globalization;
using Microsoft.Data.Sqlite;
using SmartTravel.Entities;

namespace SmartTravel.Data;

/// <summary>Gezileri SQLite veritabanında saklar. Tablolar ilk açılışta veritabani.sql ile kurulur.</summary>
public sealed class SqliteTripRepository : ITripRepository
{
    readonly string _connection;

    public static string DefaultFile => Path.Combine(ApiClient.DataFolder, "SmartTravel.db");

    public SqliteTripRepository(string file)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(file))!);
        _connection = new SqliteConnectionStringBuilder { DataSource = file, ForeignKeys = true, Pooling = false }.ToString();
        using var db = Open();
        if (Convert.ToInt32(Scalar(db, "PRAGMA user_version")) == 0) CreateTables(db);
    }

    SqliteConnection Open()
    {
        var db = new SqliteConnection(_connection);
        db.Open();
        return db;
    }

    static void CreateTables(SqliteConnection db)
    {
        using var reader = new StreamReader(typeof(SqliteTripRepository).Assembly.GetManifestResourceStream("veritabani.sql")!);
        using var tx = db.BeginTransaction();
        Run(db, reader.ReadToEnd());
        tx.Commit();
    }

    // ---------- Okuma ----------
    const string TripQuery = """
        SELECT g.*, v.Ad, v.Bolge, v.Ulke, v.UlkeKodu, v.Enlem, v.Boylam, v.SaatDilimi, v.Nufus,
               c.Ad, c.Bolge, c.Ulke, c.UlkeKodu, c.Enlem, c.Boylam, c.SaatDilimi, c.Nufus
        FROM Geziler g
        JOIN Destinasyonlar v ON v.Id = g.VarisId
        LEFT JOIN Destinasyonlar c ON c.Id = g.CikisId
        """;

    public List<Trip> List()
    {
        using var db = Open();
        return Query(db, TripQuery + " ORDER BY g.Baslangic, g.Id", ReadTrip);
    }

    public Trip? Load(string id)
    {
        using var db = Open();
        using var tx = db.BeginTransaction(deferred: true); // bütün tablolar aynı andaki hâliyle okunur
        var trip = Query(db, TripQuery + " WHERE g.Id = $id", ReadTrip, ("$id", id)).FirstOrDefault();
        if (trip is null) return null;
        List<T> Rows<T>(string columns, string table, Func<SqliteDataReader, T> read) =>
            Query(db, $"SELECT {columns} FROM {table} WHERE GeziId = $id ORDER BY Id", read, ("$id", id));

        trip.Places = Rows("KaynakId, Ad, Tur, Kategori, Enlem, Boylam, OneriPuani, Aciklama, Adres, FotografUrl, KapaliAlan, ZiyaretDk, UzaklikKm, IlgiAlani", "Yerler", r => new Place
        {
            Id = r.GetString(0), Name = r.GetString(1), Kind = Enum.Parse<PlaceKind>(r.GetString(2)), Category = r.GetString(3), Lat = r.GetDouble(4), Lon = r.GetDouble(5),
            Score = r.GetDouble(6), Description = r.GetString(7), Address = r.GetString(8), PhotoUrl = r.GetString(9), Indoor = r.GetBoolean(10), VisitMinutes = r.GetInt32(11),
            DistanceKm = r.GetDouble(12), Interest = (Interest)r.GetInt32(13)
        });
        trip.Plan = Query(db, """
            SELECT p.Gun, p.Tarih, p.Baslama, p.Bitis, p.Tur, p.Baslik, p.Aciklama, p.Enlem, p.Boylam, IFNULL(y.KaynakId, '')
            FROM PlanDuraklari p LEFT JOIN Yerler y ON y.Id = p.YerId
            WHERE p.GeziId = $id ORDER BY p.Id
            """, r => new PlanItem
        {
            Day = r.GetInt32(0), Date = Date(r.GetString(1)), Start = Time(r.GetString(2)), End = Time(r.GetString(3)), Type = r.GetString(4), Title = r.GetString(5),
            Note = r.GetString(6), Lat = r.GetDouble(7), Lon = r.GetDouble(8), PlaceId = r.GetString(9)
        }, ("$id", id));
        trip.Weather = Rows("Tarih, EnDusuk, EnYuksek, YagmurMm, KarCm, YagisOlasiligi, RuzgarKmh, Uv, Ozet, TahminMi", "HavaDurumu", r => new DayWeather
        {
            Date = Date(r.GetString(0)), Min = r.GetDouble(1), Max = r.GetDouble(2), RainMm = r.GetDouble(3), SnowCm = r.GetDouble(4), RainChance = r.GetInt32(5),
            WindKmh = r.GetDouble(6), Uv = r.IsDBNull(7) ? null : r.GetDouble(7), Summary = r.GetString(8), IsForecast = r.GetBoolean(9)
        });
        trip.Packing = Rows("Grup, Ad, Miktar, Neden, Kondu", "ValizEsyalari", r => new PackingItem
            { Group = r.GetString(0), Name = r.GetString(1), Quantity = r.GetString(2), Reason = r.GetString(3), Packed = r.GetBoolean(4) });
        trip.Todos = Rows("SonTarih, Gorev, Ayrinti, Bitti", "Yapilacaklar", r => new TodoItem
            { Due = Date(r.GetString(0)), Task = r.GetString(1), Detail = r.GetString(2), Done = r.GetBoolean(3) });
        trip.Budget = Rows("Kategori, Planlanan, Harcanan, Ipucu", "ButceKalemleri", r => new BudgetLine
            { Category = r.GetString(0), Planned = r.GetDecimal(1), Spent = r.GetDecimal(2), Tip = r.GetString(3) });
        foreach (var (kind, tip) in Rows("Tur, Ad, Aciklama", "Oneriler", r => (r.GetString(0), new Tip(r.GetString(1), r.GetString(2)))))
            (kind == "Lezzet" ? trip.Dishes : trip.Areas).Add(tip);
        trip.Warnings = Rows("Metin", "Uyarilar", r => r.GetString(0));
        foreach (var (key, choice) in Query(db, "SELECT KaynakId, Tercih FROM YerTercihleri WHERE GeziId = $id", r => (r.GetString(0), r.GetString(1)), ("$id", id)))
            (choice == "Sabit" ? trip.Pinned : trip.Excluded).Add(key);
        return trip;
    }

    static Trip ReadTrip(SqliteDataReader r)
    {
        int C(string name) => r.GetOrdinal(name);
        const int Varis = 19, Cikis = 27; // Geziler tablosunun 19 sütunundan sonra gelirler
        return new Trip
        {
            Id = r.GetString(C("Id")), About = r.GetString(C("Hakkinda")), AboutUrl = r.GetString(C("HakkindaUrl")), PhotoUrl = r.GetString(C("FotografUrl")),
            RateToTry = r.IsDBNull(C("Kur")) ? null : r.GetDecimal(C("Kur")), RateDate = r.GetString(C("KurTarihi")), Notes = r.GetString(C("Notlar")),
            Request = new TripRequest
            {
                Destination = ReadDestination(r, Varis), Origin = r.IsDBNull(C("CikisId")) ? null : ReadDestination(r, Cikis),
                Start = Date(r.GetString(C("Baslangic"))), Days = r.GetInt32(C("GunSayisi")), Adults = r.GetInt32(C("Yetiskin")), Children = r.GetInt32(C("Cocuk")),
                Tempo = Enum.Parse<Tempo>(r.GetString(C("Tempo"))), BudgetLevel = Enum.Parse<BudgetLevel>(r.GetString(C("ButceDuzeyi"))),
                Transport = Enum.Parse<Transport>(r.GetString(C("Ulasim"))), Interests = (Interest)r.GetInt32(C("IlgiAlanlari")),
                TotalBudget = r.GetDecimal(C("ToplamButce")), RadiusKm = r.GetInt32(C("YaricapKm"))
            }
        };
    }

    static Destination ReadDestination(SqliteDataReader r, int i) => new()
    {
        Name = r.GetString(i), Region = r.GetString(i + 1), Country = r.GetString(i + 2), CountryCode = r.GetString(i + 3),
        Lat = r.GetDouble(i + 4), Lon = r.GetDouble(i + 5), TimeZone = r.GetString(i + 6), Population = r.GetInt64(i + 7)
    };

    // ---------- Yazma ----------
    /// <summary>Gezinin eski kaydını yenisiyle değiştirir. Yarıda kesilirse eski kayıt olduğu gibi kalır.</summary>
    public void Save(Trip trip)
    {
        using var db = Open();
        using var tx = db.BeginTransaction();
        var q = trip.Request;
        var id = trip.Id;
        var to = DestinationId(db, q.Destination);
        long? from = q.Origin is null ? null : DestinationId(db, q.Origin);
        Run(db, "DELETE FROM Geziler WHERE Id = $id", ("$id", id)); // bağlı kayıtlar da silinir
        Insert(db, "Geziler", ("Id", id), ("VarisId", to), ("CikisId", from), ("Baslangic", Text(q.Start)), ("GunSayisi", Math.Max(1, q.Days)), ("Yetiskin", q.Adults), ("Cocuk", q.Children),
            ("Tempo", q.Tempo.ToString()), ("ButceDuzeyi", q.BudgetLevel.ToString()), ("Ulasim", q.Transport.ToString()), ("IlgiAlanlari", (int)q.Interests), ("ToplamButce", q.TotalBudget),
            ("YaricapKm", q.RadiusKm), ("Hakkinda", trip.About), ("HakkindaUrl", trip.AboutUrl), ("FotografUrl", trip.PhotoUrl), ("Kur", trip.RateToTry), ("KurTarihi", trip.RateDate), ("Notlar", trip.Notes));

        var rows = new Dictionary<string, long>();
        foreach (var p in trip.Places)
            rows[p.Id] = Insert(db, "Yerler", ("GeziId", id), ("KaynakId", p.Id), ("Ad", p.Name), ("Tur", p.Kind.ToString()), ("Kategori", p.Category), ("Enlem", p.Lat), ("Boylam", p.Lon),
                ("OneriPuani", p.Score), ("Aciklama", p.Description), ("Adres", p.Address), ("FotografUrl", p.PhotoUrl), ("KapaliAlan", p.Indoor), ("ZiyaretDk", p.VisitMinutes),
                ("UzaklikKm", p.DistanceKm), ("IlgiAlani", (int)p.Interest));
        foreach (var key in trip.Pinned) Insert(db, "YerTercihleri", ("GeziId", id), ("KaynakId", key), ("Tercih", "Sabit"));
        foreach (var key in trip.Excluded) Insert(db, "YerTercihleri", ("GeziId", id), ("KaynakId", key), ("Tercih", "Haric"));
        foreach (var p in trip.Plan)
            Insert(db, "PlanDuraklari", ("GeziId", id), ("YerId", rows.TryGetValue(p.PlaceId, out var row) ? row : null), ("Gun", p.Day), ("Tarih", Text(p.Date)), ("Baslama", Text(p.Start)),
                ("Bitis", Text(p.End)), ("Tur", p.Type), ("Baslik", p.Title), ("Aciklama", p.Note), ("Enlem", p.Lat), ("Boylam", p.Lon));
        foreach (var w in trip.Weather)
            Insert(db, "HavaDurumu", ("GeziId", id), ("Tarih", Text(w.Date)), ("EnDusuk", w.Min), ("EnYuksek", w.Max), ("YagmurMm", w.RainMm), ("KarCm", w.SnowCm),
                ("YagisOlasiligi", w.RainChance), ("RuzgarKmh", w.WindKmh), ("Uv", w.Uv), ("Ozet", w.Summary), ("TahminMi", w.IsForecast));
        foreach (var p in trip.Packing)
            Insert(db, "ValizEsyalari", ("GeziId", id), ("Grup", p.Group), ("Ad", p.Name), ("Miktar", p.Quantity), ("Neden", p.Reason), ("Kondu", p.Packed));
        foreach (var t in trip.Todos)
            Insert(db, "Yapilacaklar", ("GeziId", id), ("SonTarih", Text(t.Due)), ("Gorev", t.Task), ("Ayrinti", t.Detail), ("Bitti", t.Done));
        foreach (var b in trip.Budget)
            Insert(db, "ButceKalemleri", ("GeziId", id), ("Kategori", b.Category), ("Planlanan", b.Planned), ("Harcanan", b.Spent), ("Ipucu", b.Tip));
        foreach (var t in trip.Dishes) Insert(db, "Oneriler", ("GeziId", id), ("Tur", "Lezzet"), ("Ad", t.Name), ("Aciklama", t.Text));
        foreach (var t in trip.Areas) Insert(db, "Oneriler", ("GeziId", id), ("Tur", "Semt"), ("Ad", t.Name), ("Aciklama", t.Text));
        foreach (var w in trip.Warnings) Insert(db, "Uyarilar", ("GeziId", id), ("Metin", w));
        tx.Commit();
    }

    public void Delete(string id)
    {
        using var db = Open();
        using var tx = db.BeginTransaction();
        Run(db, "DELETE FROM Geziler WHERE Id = $id", ("$id", id));
        Run(db, "DELETE FROM Destinasyonlar WHERE Id NOT IN (SELECT VarisId FROM Geziler UNION SELECT CikisId FROM Geziler WHERE CikisId IS NOT NULL)");
        tx.Commit();
    }

    /// <summary>Aynı şehir bir kez saklanır, geziler ona bağlanır.</summary>
    static long DestinationId(SqliteConnection db, Destination d) => (long)Scalar(db, """
        INSERT INTO Destinasyonlar (Ad, Bolge, Ulke, UlkeKodu, Enlem, Boylam, SaatDilimi, Nufus)
        VALUES ($ad, $bolge, $ulke, $kod, $enlem, $boylam, $saat, $nufus)
        ON CONFLICT (Ad, Enlem, Boylam) DO UPDATE SET
            Bolge = excluded.Bolge, Ulke = excluded.Ulke, UlkeKodu = excluded.UlkeKodu, SaatDilimi = excluded.SaatDilimi, Nufus = excluded.Nufus
        RETURNING Id
        """, ("$ad", d.Name), ("$bolge", d.Region), ("$ulke", d.Country), ("$kod", d.CountryCode), ("$enlem", d.Lat), ("$boylam", d.Lon), ("$saat", d.TimeZone), ("$nufus", d.Population))!;

    // ---------- Yardımcılar ----------
    static string Text(DateOnly d) => d.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
    static string Text(TimeOnly t) => t.ToString("HH:mm", CultureInfo.InvariantCulture);
    static DateOnly Date(string s) => DateOnly.ParseExact(s, "yyyy-MM-dd", CultureInfo.InvariantCulture);
    static TimeOnly Time(string s) => TimeOnly.ParseExact(s, "HH:mm", CultureInfo.InvariantCulture);

    // Değerler her zaman parametreyle gider; tablo ve sütun adları yalnızca bu dosyadaki sabitlerdir.
    static SqliteCommand Command(SqliteConnection db, string sql, (string Name, object? Value)[] values)
    {
        var cmd = db.CreateCommand();
        cmd.CommandText = sql;
        foreach (var (name, value) in values) cmd.Parameters.AddWithValue(name, value ?? DBNull.Value);
        return cmd;
    }

    static void Run(SqliteConnection db, string sql, params (string, object?)[] values)
    {
        using var cmd = Command(db, sql, values);
        cmd.ExecuteNonQuery();
    }

    static object? Scalar(SqliteConnection db, string sql, params (string, object?)[] values)
    {
        using var cmd = Command(db, sql, values);
        return cmd.ExecuteScalar();
    }

    static List<T> Query<T>(SqliteConnection db, string sql, Func<SqliteDataReader, T> read, params (string, object?)[] values)
    {
        using var cmd = Command(db, sql, values);
        using var reader = cmd.ExecuteReader();
        var list = new List<T>();
        while (reader.Read()) list.Add(read(reader));
        return list;
    }

    /// <summary>Satırı ekler ve numarasını verir.</summary>
    static long Insert(SqliteConnection db, string table, params (string Name, object? Value)[] row) => (long)Scalar(db,
        $"INSERT INTO {table} ({string.Join(", ", row.Select(c => c.Name))}) VALUES ({string.Join(", ", row.Select(c => "$" + c.Name))}); SELECT last_insert_rowid();",
        [.. row.Select(c => ("$" + c.Name, c.Value))])!;
}
