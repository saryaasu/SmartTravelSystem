using System.Text;
using SmartTravel.Data;
using SmartTravel.Entities;
using SmartTravel.Services;
using static SmartTravel.UI.Theme;

namespace SmartTravel.UI;

/// <summary>Gezi sayfalarının HTML'i. Tıklamalar MainForm'daki eylemlere gider.</summary>
static class Pages
{
    static string Page(string title, string lead, string body) =>
        $"<div class='page'><div class='title'>{E(title)}</div><div class='lead'>{E(lead)}</div>{body}</div>";
    static string Chip(string s, bool hot = false) => $"<div class='chip{(hot ? " hot" : "")}'>{E(s)}</div>";
    static string Money(decimal v) => v.ToString("#,0", Tr.Culture) + " TL";
    static string Km(double v) => v.ToString("0.0", Tr.Culture) + " km";
    static string Date(DateOnly d, string f) => d.ToString(f, Tr.Culture);

    // ---------- Sol menü ----------
    public static readonly (string Id, string Icon, string Text)[] Nav =
    [
        ("ozet", "summary", "Özet"), ("plan", "plan", "Günlük plan"), ("gezi", "sights", "Gezilecek yerler"), ("yemek", "food", "Yeme içme"),
        ("otel", "stay", "Konaklama ve sağlık"), ("harita", "map", "Harita"), ("hava", "weather", "Hava"), ("valiz", "bag", "Valiz"),
        ("yapilacak", "todo", "Yapılacaklar"), ("butce", "money", "Bütçe"), ("bilgi", "info", "Cep rehberi"), ("not", "note", "Notlarım")
    ];

    public static string Side(string current, Trip? t)
    {
        string Item(string id, string icon, string text) =>
            $"<div class='nav{(id == current ? " sel" : "")}' id='sayfa:{id}'><img class='ic' src='{icon}-l'/><div class='navt'>{text}</div></div>";
        var sb = new StringBuilder("<div class='side'><div class='logo'>Akıllı Seyahat</div><div class='logos'>Gideceğin yeri söyle, gerisi hazır</div>");
        sb.Append(Item("ana", "home", "Ana sayfa"));
        if (t is not null)
        {
            sb.Append("<div class='sep'></div>");
            foreach (var n in Nav) sb.Append(Item(n.Id, n.Icon, n.Text));
            sb.Append("<div class='sep'></div>");
            sb.Append("<div class='nav' id='yenile:'><img class='ic' src='refresh-l'/><div class='navt'>Verileri yenile</div></div>");
            sb.Append("<div class='nav' id='pdf:'><img class='ic' src='pdf-l'/><div class='navt'>PDF olarak al</div></div>");
            sb.Append("<div class='nav' id='takvim:'><img class='ic' src='plan-l'/><div class='navt'>Takvime aktar</div></div>");
        }
        return sb.Append("</div>").ToString();
    }

    // ---------- Ana sayfa ----------
    public static string Home(IReadOnlyList<Trip> saved)
    {
        var sb = new StringBuilder("<div class='page'><div class='title'>Nereye gidiyoruz?</div><div class='lead'>Soldan yerinizi yazın ya da aşağıdan bir şehir seçin.</div>");
        if (saved.Count > 0)
        {
            sb.Append("<div class='h2'>Gezilerim</div><div class='wrap'>");
            foreach (var t in saved.Take(8))
            {
                var r = t.Request;
                sb.Append($"<div class='card' id='ac:{t.Id}'>{Photo(t.PhotoUrl, "map", "#103B3A")}<div class='cbody'><div class='ct'>{E(r.Destination.Name)}</div>"
                    + $"<div class='mut'>{Date(r.Start, "d MMMM yyyy")} · {r.Days} gün</div><div class='row' style='margin-top:10px'><div class='btn on'>Aç</div><div class='btn' id='sil:{t.Id}'>Sil</div></div></div></div>");
            }
            sb.Append("</div>");
        }
        foreach (var (title, home) in new[] { ("Türkiye", true), ("Dünya", false) })
        {
            sb.Append($"<div class='h2'>{title}</div><div class='wrap'>");
            foreach (var c in Guide.Cities.Where(c => c.Destination.CountryCode == "TR" == home))
                sb.Append($"<div class='panel click' style='width:178px' id='sehir:{E(c.Destination.Name)}'><div class='ct'>{E(c.Destination.Name)}</div>"
                    + $"<div class='mut'>{E(home ? string.Join(", ", c.Sights.Take(2).Select(s => s.Name)) : c.Destination.Country + " · " + c.Sights[0].Name)}</div></div>");
            sb.Append("</div>");
        }
        return sb.Append("</div>").ToString();
    }

    static string Photo(string url, string icon, string back) => PhotoCache.Name(url) is { } key
        ? $"<img class='photo' src='${{{key}}}'/>"
        : $"<div class='ph' style='background-color:{back}'><img class='phic' src='{icon}-w'/></div>";

    // ---------- Özet ----------
    public static string Summary(Trip t, bool loading, DateOnly today)
    {
        var r = t.Request;
        var d = r.Destination;
        var c = Countries.Find(d.CountryCode);
        var left = r.Start.DayNumber - today.DayNumber;
        var sb = new StringBuilder("<div class='page'><div class='hero'><div class='herotext'>");
        sb.Append($"<div class='city'>{E(d.Name)}</div><div class='country'>{E(string.Join(", ", new[] { d.Region, d.Country }.Where(x => x != "")))}</div><div class='about'>{E(t.About)}</div><div class='wrap'>");
        sb.Append(Chip(left > 0 ? $"{left} gün kaldı" : left == 0 ? "Bugün yola çıkıyorsunuz" : r.End >= today ? "Gezidesiniz" : "Tamamlandı", true));
        sb.Append(Chip($"{Date(r.Start, "d MMMM")} – {Date(r.End, "d MMMM yyyy")}") + Chip($"{r.Days} gün") + Chip(r.Children > 0 ? $"{r.Adults} yetişkin, {r.Children} çocuk" : $"{r.Adults} yetişkin"));
        sb.Append("</div></div>");
        if (PhotoCache.Name(t.PhotoUrl) is { } key) sb.Append($"<img class='herophoto' src='${{{key}}}'/>");
        sb.Append("</div>");

        if (loading) sb.Append("<div class='info'>Plan hazır. Hava, restoranlar, oteller ve fotoğraflar internetten ekleniyor…</div>");
        else if (t.Warnings.Count > 0)
            sb.Append($"<div class='warn'><div class='grow'>{E(string.Join(" ", t.Warnings))} Planınız elimizdeki bilgilerle hazır.</div><div class='btn' id='yenile:'>Yeniden dene</div></div>");

        sb.Append("<div class='wrap'>");
        if (t.Weather.Count > 0) sb.Append(Stat("weather", $"{t.Weather.Min(w => w.Min):0}° / {t.Weather.Max(w => w.Max):0}°", "En düşük / en yüksek"));
        if (Report.TimeDifference(r) is { } diff) sb.Append(Stat("clock", diff.Replace(d.Name + " ", ""), "Saat farkı"));
        if (r.IsAbroad && c is not null) sb.Append(Stat("money", t.RateToTry is { } rate ? $"1 {c.Currency} = {rate.ToString("0.##", Tr.Culture)} TL" : c.Currency, "Para birimi"));
        if (r.IsAbroad && c is not null) sb.Append(Stat("plug", c.NeedsAdapter ? "Adaptör gerekli" : c.MayNeedAdapter ? "Adaptör alın" : "Türk fişi uyar", $"Priz tipi {c.Plugs}"));
        if (c is not null) sb.Append(Stat("phone", c.Emergency.Split(' ')[0], "Acil numara"));
        sb.Append(Stat("bag", $"{t.Packing.Count(p => p.Packed)} / {t.Packing.Count}", "Valize konan eşya"));
        sb.Append(Stat("todo", $"{t.Todos.Count(x => !x.Done)} iş", "Yola çıkmadan yapılacak"));
        sb.Append("</div>");

        var top = t.OfKind(PlaceKind.Gezi).Where(p => !t.Excluded.Contains(p.Id)).Take(8).ToList();
        if (top.Count > 0) sb.Append("<div class='h2'>Mutlaka görün</div><div class='wrap'>" + string.Concat(top.Select(p => Card(t, p))) + "</div>");
        if (t.Dishes.Count > 0) sb.Append("<div class='h2'>Tatmadan dönmeyin</div>" + Tips(t.Dishes, "food-o"));
        if (t.Areas.Count > 0) sb.Append("<div class='h2'>Nerede oturulur?</div>" + Tips(t.Areas, "cup"));
        sb.Append("<div class='mut' style='margin-top:24px'>Yerler © OpenStreetMap katkıcıları (Photon) · Açıklama ve fotoğraflar Vikipedi (CC BY-SA) ve Wikimedia Commons · Hava Open-Meteo (CC BY) · Kur Frankfurter</div>");
        return sb.Append("</div>").ToString();
    }

    static string Stat(string icon, string value, string label) =>
        $"<div class='stat'><img class='ic' src='{icon}-o'/><div><div class='statv'>{E(value)}</div><div class='statk'>{E(label)}</div></div></div>";

    static string Tips(IEnumerable<Tip> tips, string icon) => "<div class='wrap'>" + string.Concat(tips.Select(x =>
        $"<div class='panel' style='width:290px'><div class='row'><img class='ic' src='{icon}'/><div class='ct'>{E(x.Name)}</div></div><div class='mut'>{E(x.Text)}</div></div>")) + "</div>";

    static string Card(Trip t, Place p)
    {
        var (icon, back) = Look(p.Category);
        var planned = t.Plan.FirstOrDefault(i => i.PlaceId == p.Id);
        return $"<div class='card' id='yer:{E(p.Id)}'>{Photo(p.PhotoUrl, icon, back)}<div class='cbody'><div class='cm'>{E(p.Category)} · {Km(p.DistanceKm)}</div><div class='ct'>{E(p.Name)}</div>"
            + $"<div class='cd'>{E(p.Description == "" ? "Yorumlar ve açılış saatleri için karta basın." : Short(p.Description, 115))}</div><div class='row' style='margin-top:10px'>"
            + (planned is not null ? $"<div class='btn on'>{planned.Day}. günde</div><div class='btn' id='cikar:{E(p.Id)}'>Çıkar</div>" : $"<div class='btn' id='ekle:{E(p.Id)}'>Plana ekle</div>")
            + "</div></div></div>";
    }

    static string Short(string s, int n) => s.Length <= n ? s : s[..s.LastIndexOf(' ', n)] + "…";

    // ---------- Günlük plan ----------
    public static string Plan(Trip t)
    {
        var sb = new StringBuilder();
        foreach (var g in t.Plan.GroupBy(p => p.Day))
        {
            var date = g.First().Date;
            var w = t.Weather.FirstOrDefault(x => x.Date == date);
            sb.Append($"<div class='day'><div class='dayno'>{g.Key}</div><div class='grow'><div class='ct'>{Date(date, "d MMMM dddd")}</div><div class='mut'>{(w is null ? "" : $"{w.Min:0}° / {w.Max:0}°, yağış %{w.RainChance}. ")}{g.Count(i => i.Type == "Gezi")} gezi durağı</div></div>"
                + (g.Any(i => i.PlaceId != "") ? $"<div class='btn' id='rota:{g.Key}'>Rotayı aç</div>" : "") + "</div>");
            foreach (var i in g)
            {
                var place = t.Places.FirstOrDefault(p => p.Id == i.PlaceId);
                var (icon, back) = i.Type switch { "Gezi" => Look(place?.Category ?? ""), "Mola" or "Akşam" => ("cup", "#9A6B4B"), "Serbest" => ("walk", "#8A9896"), _ => ("food", "#C2553D") };
                var title = i.Type == i.Title || i.Type is "Gezi" or "Serbest" ? E(i.Title) : $"{E(i.Type)}: {E(i.Title)}";
                sb.Append($"<div class='stop'><div class='time'>{i.Time}</div><img class='round' style='background-color:{back}' src='{icon}-w'/><div class='grow'><div class='ct'>{title}</div><div class='mut'>{E(i.Note)}</div></div>");
                if (i.PlaceId != "") sb.Append($"<div class='btn' id='yer:{E(i.PlaceId)}'>Haritada</div><div class='btn' id='cikar:{E(i.PlaceId)}'>Değiştir</div>");
                sb.Append("</div>");
            }
        }
        return Page("Günlük plan", "Beğenmediğiniz durakta Değiştir'e basın, yerine yeni bir öneri gelir. Süreler yaklaşıktır, açılış saatlerini gitmeden kontrol edin.", sb.ToString());
    }

    // ---------- Yer listeleri ----------
    public static string Sights(Trip t, string filter)
    {
        var all = t.OfKind(PlaceKind.Gezi).ToList();
        if (all.Count == 0) return Page("Gezilecek yerler", "Bu çevrede kayıtlı gezi noktası bulunamadı.", "<div class='row'><div class='btn' id='yenile:'>Yeniden dene</div></div>");
        var list = all.Where(p => filter == "" || p.Category == filter).Take(48);
        return Page("Gezilecek yerler", "Karta basınca yer Google Haritalar'da açılır; yorumları ve saatleri orada görürsünüz.",
            Filters(all, filter) + "<div class='wrap'>" + string.Concat(list.Select(p => Card(t, p))) + "</div>");
    }

    static string Filters(List<Place> all, string filter) => "<div class='wrap' style='margin-bottom:16px'>"
        + $"<div class='btn{(filter == "" ? " on" : "")}' style='margin-bottom:8px' id='filtre:'>Hepsi</div>"
        + string.Concat(all.GroupBy(p => p.Category).OrderByDescending(g => g.Count()).Select(g => $"<div class='btn{(filter == g.Key ? " on" : "")}' style='margin-bottom:8px' id='filtre:{E(g.Key)}'>{E(g.Key)} ({g.Count()})</div>")) + "</div>";

    public static string List(Trip t, string title, string lead, string filter, params PlaceKind[] kinds)
    {
        var all = t.OfKind(kinds).ToList();
        var body = kinds.Contains(PlaceKind.YemeIcme) && t.Dishes.Count > 0 ? "<div class='h2' style='margin-top:0px'>Tatmadan dönmeyin</div>" + Tips(t.Dishes, "food-o") + "<div class='h2'>Yakındaki yerler</div>" : "";
        if (all.Count == 0) return Page(title, lead, body + "<div class='warn'><div class='grow'>Yer listesi henüz gelmedi.</div><div class='btn' id='yenile:'>Yeniden dene</div></div>");
        body += Filters(all, filter) + "<div class='wrap'>" + string.Concat(all.Where(p => filter == "" || p.Category == filter).OrderBy(p => p.DistanceKm).Take(60).Select(p =>
        {
            var (icon, back) = Look(p.Category);
            return $"<div class='panel click' style='width:290px' id='yer:{E(p.Id)}'><div class='row'><img class='round' style='background-color:{back}' src='{icon}-w'/><div class='grow'><div class='ct'>{E(Short(p.Name + " ", 34))}</div>"
                + $"<div class='mut'>{E(string.Join(" · ", new[] { p.Category, p.Address, Km(p.DistanceKm) }.Where(x => x != "")))}</div></div></div></div>";
        })) + "</div>";
        return Page(title, lead, body);
    }

    // ---------- Hava ----------
    public static string Weather(Trip t)
    {
        if (t.Weather.Count == 0) return Page("Hava", "Hava verisi henüz gelmedi.", "<div class='row'><div class='btn' id='yenile:'>Yeniden dene</div></div>");
        return Page("Hava", Report.WeatherSource(t), "<div class='wrap'>" + string.Concat(t.Weather.Select(w =>
        {
            var icon = w.SnowCm >= 1 ? "snow" : (w.RainChance >= 50 || w.IsForecast && w.Summary.Contains("yağmur", StringComparison.CurrentCultureIgnoreCase)) ? "rain" : w.RainChance >= 25 || w.Summary is "Kapalı" or "Parçalı bulutlu" or "Sisli" ? "cloud" : "weather-o";
            return $"<div class='wx'><div class='b'>{Date(w.Date, "dddd")}</div><div class='mut'>{Date(w.Date, "d MMMM")}</div><img class='wxi' src='{icon}'/><div class='big'>{w.Max:0}°</div><div class='mut'>gece {w.Min:0}°</div><div class='mut' style='margin-top:8px'>Yağış %{w.RainChance}</div><div class='mut'>{E(w.IsForecast ? w.Summary : "")}</div></div>";
        })) + "</div>");
    }

    // ---------- Valiz ----------
    public static string Pack(Trip t)
    {
        var done = t.Packing.Count(p => p.Packed);
        var sb = new StringBuilder($"<div class='panel'><div class='row'><div class='grow b'>{done} / {t.Packing.Count} eşya hazır</div><div class='btn on' id='esyaekle:'>Eşya ekle</div></div><div class='track' style='margin-top:12px'>{Fill(done, t.Packing.Count)}</div></div><div class='wrap'>");
        foreach (var g in t.Packing.Select((p, i) => (p, i)).GroupBy(x => x.p.Group))
        {
            sb.Append($"<div class='panel' style='width:464px'><div class='ct' style='margin-bottom:6px'>{E(g.Key[3..])}</div>");
            foreach (var (p, i) in g)
                sb.Append($"<div class='item click' id='esya:{i}'><img class='ic' src='{(p.Packed ? "check" : "box-g")}'/><div class='grow'><div>{E(p.Name)}{(p.Quantity is "" or "1" ? "" : $" ({E(p.Quantity)})")}</div>{(p.Reason == "" ? "" : $"<div class='statk'>{E(p.Reason)}</div>")}</div></div>");
            sb.Append("</div>");
        }
        return Page("Valiz", "Liste havaya, süreye, kişi sayısına ve ulaşıma göre hazırlandı. Koyduğunuz eşyaya basın.", sb.Append("</div>").ToString());
    }

    static string Fill(decimal part, decimal all)
    {
        var p = all <= 0 ? 0 : (int)Math.Clamp(part * 100 / all, 0, 100);
        return p == 0 ? "" : $"<div class='fill' style='width:{p}%{(part > all ? ";background-color:#D0342C" : "")}'></div>";
    }

    // ---------- Yapılacaklar ----------
    public static string Todo(Trip t, DateOnly today) => Page("Yapılacaklar", "Yola çıkana kadar sırayla bitirin.", "<div class='panel'>" + string.Concat(t.Todos.Select((x, i) =>
        (i > 0 ? "<div class='line'></div>" : "") + $"<div class='item click' id='is:{i}'><img class='ic' src='{(x.Done ? "check" : "box-g")}'/><div class='grow'><div class='b'>{E(x.Task)}</div>"
        + (x.Detail.StartsWith("http") ? "<div class='statk'>Dışişleri Bakanlığı sayfası</div></div><div class='btn' id='vize:'>Sayfayı aç</div>" : $"<div class='statk'>{E(x.Detail)}</div></div>")
        + $"<div class='mut'>{(x.Due <= today && !x.Done ? "Bugün" : Date(x.Due, "d MMMM"))}</div></div>")) + "</div>");

    // ---------- Bütçe ----------
    public static string Budget(Trip t)
    {
        var r = t.Request;
        decimal plan = t.Budget.Sum(b => b.Planned), spent = t.Budget.Sum(b => b.Spent);
        var sb = new StringBuilder("<div class='wrap'>");
        sb.Append(Stat("money", Money(plan), "Toplam bütçe") + Stat("summary", Money(plan - spent), "Kalan") + Stat("clock", Money(plan / r.Days / r.People), "Kişi başı günlük"));
        if (r.IsAbroad && t.RateToTry is > 0 and var rate && Countries.Find(r.Destination.CountryCode) is { } c) sb.Append(Stat("money", $"{(plan / rate).ToString("#,0", Tr.Culture)} {c.Currency}", "Yerel para karşılığı"));
        sb.Append("</div><div class='row' style='margin-bottom:16px'><div class='btn on' id='toplam:'>Toplam bütçeyi değiştir</div></div><div class='panel'>");
        for (var i = 0; i < t.Budget.Count; i++)
        {
            var b = t.Budget[i];
            sb.Append((i > 0 ? "<div class='line'></div>" : "") + $"<div class='item'><div class='grow'><div class='row'><div class='grow b'>{E(b.Category)}</div><div class='mut'>{Money(b.Spent)} / {Money(b.Planned)}</div></div>"
                + $"<div class='track' style='margin:8px 0px'>{Fill(b.Spent, b.Planned)}</div><div class='statk'>{E(b.Tip)}</div></div><div class='btn' style='margin-left:18px' id='harca:{i}'>Harcama ekle</div><div class='btn' id='pay:{i}'>Payı değiştir</div></div>");
        }
        return Page("Bütçe", plan == 0 ? "Toplam bütçenizi yazın, kalemlere biz paylaştıralım." : "Paylar öneridir. Harcadıkça ekleyin, kalan tutar güncellenir.", sb.Append("</div>").ToString());
    }

    // ---------- Cep rehberi ----------
    public static string Info(Trip t)
    {
        var r = t.Request;
        var c = Countries.Find(r.Destination.CountryCode);
        var sb = new StringBuilder("<div class='wrap'><div class='panel' style='width:400px'><div class='ct' style='margin-bottom:6px'>Pratik bilgiler</div>");
        void Row(string k, string v) => sb.Append($"<div class='item'><div class='mut' style='width:120px'>{E(k)}</div><div class='grow b'>{E(v)}</div></div>");
        if (c is not null)
        {
            Row("Acil numara", c.Emergency);
            Row("Para birimi", c.Currency);
            Row("Priz", c.Plugs + (c.NeedsAdapter ? ", adaptör gerekli" : ""));
            if (c.DrivesLeft) Row("Trafik", "Soldan akar");
        }
        else Row("Bilgi", "Bu ülke için kayıt yok");
        if (r.Origin is { } o) Row("Uzaklık", $"{o.Name} çıkışlı {Geo.Km(o.Lat, o.Lon, r.Destination.Lat, r.Destination.Lon).ToString("#,0", Tr.Culture)} km (kuş uçuşu)");
        if (r.IsAbroad) sb.Append("<div class='row' style='margin-top:10px'><div class='btn' id='vize:'>Vize bilgisini aç</div></div>");
        sb.Append("</div>");
        if (r.IsAbroad)
        {
            var (lang, items) = Phrases.For(c?.Language);
            sb.Append($"<div class='panel' style='width:460px'><div class='ct' style='margin-bottom:6px'>İşe yarar kalıplar ({E(lang)})</div>");
            foreach (var p in items) sb.Append($"<div class='item'><div class='mut' style='width:140px'>{E(p.Turkce)}</div><div class='grow b'>{E(p.Yerel)}</div></div>");
            sb.Append("</div>");
        }
        var help = t.OfKind(PlaceKind.Acil).OrderBy(p => p.DistanceKm).GroupBy(p => p.Category).SelectMany(g => g.Take(2)).ToList();
        if (help.Count > 0)
        {
            sb.Append("<div class='panel' style='width:460px'><div class='ct' style='margin-bottom:6px'>En yakın sağlık ve güvenlik noktaları</div>");
            foreach (var p in help) sb.Append($"<div class='item click' id='yer:{E(p.Id)}'><div class='mut' style='width:90px'>{E(p.Category)}</div><div class='grow b'>{E(p.Name)}</div><div class='mut'>{Km(p.DistanceKm)}</div></div>");
            sb.Append("</div>");
        }
        return Page("Cep rehberi", "Gezi sırasında elinizin altında olsun.", sb.Append("</div>").ToString());
    }
}
