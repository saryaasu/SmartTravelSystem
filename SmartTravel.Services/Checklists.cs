using SmartTravel.Data;
using SmartTravel.Entities;

namespace SmartTravel.Services;

/// <summary>Hava, süre, kişi, ulaşım ve ilgi alanına göre valiz listesi.</summary>
public static class Packing
{
    public const string Own = "8. Eklediklerim";

    public static List<PackingItem> Build(TripRequest r, IReadOnlyList<DayWeather> weather)
    {
        var list = new List<PackingItem>();
        var known = weather.Count > 0;
        double min = known ? weather.Min(w => w.Min) : 10, max = known ? weather.Max(w => w.Max) : 22;
        var rain = !known || weather.Any(w => w.RainChance >= 40);
        var snow = weather.Any(w => w.SnowCm >= 1);
        var sunny = max >= 24 || weather.Any(w => w.Uv >= 5);
        var country = Countries.Find(r.Destination.CountryCode);
        var clothesDays = Math.Min(r.Days, 7);
        var temp = known ? $"{min:0}° ile {max:0}° arası bekleniyor" : "Hava verisi alınamadı, genel öneri";
        var people = r.People;
        string Each(int n) => people == 1 ? $"{n}" : $"kişi başı {n}";

        void Add(string group, string name, string qty = "1", string reason = "") =>
            list.Add(new PackingItem { Group = group, Name = name, Quantity = qty, Reason = reason });

        Add("1. Belgeler ve para", r.IsAbroad ? "Pasaport ve kimlik" : "Kimlik kartı", Each(1));
        if (r.IsAbroad)
        {
            Add("1. Belgeler ve para", "Vize veya giriş izni belgesi", Each(1), "Gerekli olup olmadığını Dışişleri sayfasından doğrulayın");
            Add("1. Belgeler ve para", "Seyahat sağlık sigortası poliçesi", Each(1));
            Add("1. Belgeler ve para", "Pasaport fotokopisi ve telefonda kopyası", Each(1), "Kayıp durumunda işlemi hızlandırır");
            Add("1. Belgeler ve para", $"Bir miktar nakit {country?.Currency ?? "yerel para"}", "", "Varışta ilk masraflar için");
        }
        Add("1. Belgeler ve para", "Banka kartı ve yedek kart", "2", "Ayrı yerlerde taşıyın");
        Add("1. Belgeler ve para", "Bilet ve konaklama onayları", "", "Telefona çevrim dışı kaydedin");
        if (r.Transport == Transport.Araba)
        {
            Add("1. Belgeler ve para", "Ehliyet, ruhsat ve trafik sigortası", "1");
            if (r.IsAbroad) Add("1. Belgeler ve para", "Yeşil Kart sigortası ve uluslararası ehliyet", "1", "Ülkeye göre gerekebilir, önceden doğrulayın");
        }

        Add("2. Giysi", "İç çamaşırı ve çorap", Each(clothesDays + 1), r.Days > 7 ? "Yolculuk 7 günden uzun, bir kez yıkama hesaplandı" : "Bir takım yedekli");
        Add("2. Giysi", max >= 22 ? "Tişört veya ince üst" : "Uzun kollu üst", Each(clothesDays), temp);
        Add("2. Giysi", "Pantolon veya etek", Each(Math.Max(1, (clothesDays + 2) / 3)));
        if (max >= 25) Add("2. Giysi", "Şort veya ince elbise", Each(Math.Max(1, clothesDays / 3)), $"En yüksek {max:0}°");
        if (min < 18) Add("2. Giysi", "Hırka veya sweatshirt", Each(1), $"Akşamlar {min:0}° olabilir");
        if (min < 10) Add("2. Giysi", "Mont", Each(1), $"En düşük {min:0}°");
        if (min < 5) { Add("2. Giysi", "Termal içlik", Each(2), $"En düşük {min:0}°"); Add("2. Giysi", "Bere, eldiven ve atkı", Each(1), $"En düşük {min:0}°"); }
        if (snow) Add("2. Giysi", "Su geçirmez kışlık bot", Each(1), "Kar olasılığı var");
        Add("2. Giysi", "Rahat yürüyüş ayakkabısı", Each(1), "Plan çok yürüyüş içeriyor");
        Add("2. Giysi", "Pijama ve terlik", Each(1));
        if (rain) Add("2. Giysi", "Şemsiye veya yağmurluk", Each(1), known ? "Yağış olasılığı var" : "Hava verisi yok, tedbir için");
        if (sunny) Add("2. Giysi", "Güneş gözlüğü ve şapka", Each(1), "Güneşli günler bekleniyor");
        if (r.Interests.HasFlag(Interest.Deniz) && max >= 20)
        {
            Add("2. Giysi", "Mayo veya bikini", Each(2), "İlgi alanı: deniz");
            Add("2. Giysi", "Plaj havlusu ve deniz terliği", Each(1), "İlgi alanı: deniz");
        }
        if (r.Interests.HasFlag(Interest.Tarih)) Add("2. Giysi", "İnce şal veya örtü", Each(1), "İbadet yerlerinde gerekebilir");

        Add("3. Kişisel bakım", "Diş fırçası ve diş macunu", Each(1));
        Add("3. Kişisel bakım", "Şampuan, duş jeli ve deodorant", "1", r.Transport == Transport.Ucak ? "Kabinde her şişe en fazla 100 ml" : "");
        Add("3. Kişisel bakım", "Tarak, tıraş ve hijyen ürünleri");
        if (sunny) Add("3. Kişisel bakım", "Güneş kremi", "1", "En az 30 faktör");
        Add("3. Kişisel bakım", "Islak mendil ve el dezenfektanı");

        Add("4. Sağlık", "Düzenli kullanılan ilaçlar", $"{r.Days + 2} günlük", r.Transport == Transport.Ucak ? "El bagajında ve reçetesiyle taşıyın" : "Reçetesiyle taşıyın");
        Add("4. Sağlık", "Ağrı kesici, yara bandı ve mide ilacı");
        if (r.Interests.HasFlag(Interest.Doga)) Add("4. Sağlık", "Böcek kovucu", "1", "İlgi alanı: doğa");

        Add("5. Elektronik", "Telefon ve şarj aleti", Each(1));
        Add("5. Elektronik", "Taşınabilir şarj cihazı", "1", r.Transport == Transport.Ucak ? "Yalnızca el bagajında taşınır" : "");
        Add("5. Elektronik", "Kulaklık", Each(1));
        if (r.IsAbroad && country is { NeedsAdapter: true }) Add("5. Elektronik", "Priz adaptörü", "1", $"Bu ülkede {country.Plugs} tipi priz var, Türk fişi takılmaz");
        else if (r.IsAbroad && country is { MayNeedAdapter: true }) Add("5. Elektronik", "Priz adaptörü", "1", $"Priz tipleri karışık ({country.Plugs})");
        else if (r.IsAbroad && country is null) Add("5. Elektronik", "Evrensel priz adaptörü", "1", "Ülkenin priz tipi listede yok");
        if (r.Interests.HasFlag(Interest.Fotograf)) Add("5. Elektronik", "Fotoğraf makinesi, yedek pil ve hafıza kartı", "1", "İlgi alanı: fotoğraf");

        if (r.Children > 0)
        {
            Add("6. Çocuk", "Yedek kıyafet takımı", $"{r.Children * 2}");
            Add("6. Çocuk", "Oyuncak, boyama kitabı veya tablet", $"{r.Children}");
            Add("6. Çocuk", "Atıştırmalık ve suluk", $"{r.Children}");
            Add("6. Çocuk", "Ateş düşürücü ve termometre", "1", "Doktorunuzun önerdiği ürün");
            if (r.IsAbroad) Add("6. Çocuk", "Muvafakatname", $"{r.Children}", "Çocuk tek ebeveynle çıkıyorsa istenebilir");
            if (r.Transport == Transport.Araba) Add("6. Çocuk", "Çocuk oto koltuğu", $"{r.Children}");
        }

        Add("7. Yol için", "Günlük sırt çantası");
        Add("7. Yol için", "Su matarası", Each(1), r.Transport == Transport.Ucak ? "Güvenlikten boş geçirin" : "");
        Add("7. Yol için", "Boyun yastığı ve göz bandı", Each(1));
        Add("7. Yol için", "Kirli çamaşır torbası");
        if (r.Transport == Transport.Araba) Add("7. Yol için", "Araç telefon tutucusu, şarjı ve ilk yardım çantası");
        return list;
    }
}

public static class Todos
{
    public static List<TodoItem> Build(TripRequest r, DateOnly today)
    {
        var list = new List<TodoItem>();
        void Add(int daysBefore, string task, string detail)
        {
            var due = r.Start.AddDays(-daysBefore);
            list.Add(new TodoItem { Due = due < today ? today : due, Task = task, Detail = detail });
        }
        if (r.IsAbroad)
        {
            Add(60, "Pasaport süresini kontrol et", "Birçok ülke dönüşten sonra en az 6 ay geçerlilik ister");
            Add(60, "Vize gerekip gerekmediğine bak", Countries.VisaUrl);
            Add(14, "Seyahat sağlık sigortası yaptır", "Vize başvurusunda istenebilir");
            Add(7, "Yurt dışı internet paketi veya eSIM ayarla", "");
            Add(5, "Döviz al, kartı yurt dışı kullanıma aç", "");
            Add(3, "Yurt dışı çıkış harcını öde", "Güncel tutarı resmî ödeme sayfasında görün");
        }
        if (r.Transport != Transport.Araba) Add(30, "Gidiş dönüş biletini al", "");
        else
        {
            Add(7, "Araç bakımını yaptır", "Lastik, yağ, fren, silecek");
            Add(1, "Yakıtı ve lastik havasını kontrol et", "");
        }
        Add(30, "Konaklamayı ayırt", "Gezilecek yerlere yakın bir bölge seçin");
        Add(10, "Popüler müzelere internetten bilet al", "Resmî sitelerinden saat ve kapalı gün kontrol edin");
        Add(7, "Restoranlarda yer ayırt", "Özellikle hafta sonu akşamları için");
        Add(3, "Haritayı telefona çevrim dışı indir", "");
        Add(2, "Hava tahminini yenile", "Soldaki menüde Verileri yenile");
        Add(1, "Valizi hazırla", "Valiz sayfasındaki listeyi işaretleyin");
        if (r.Transport == Transport.Ucak) Add(1, "Check-in yap ve biniş kartını kaydet", "Bagaj hakkını kontrol edin");
        Add(0, "Evden çıkmadan: gaz, su, elektrik, pencere", "");
        return list.OrderBy(t => t.Due).ToList();
    }
}

public static class BudgetPlan
{
    /// <summary>Toplam bütçeyi kalemlere böler. Oranlar başlangıç önerisidir, ekranda değiştirilebilir.</summary>
    public static List<BudgetLine> Build(TripRequest r)
    {
        var (stay, food, move, fun, shop) = r.BudgetLevel switch
        {
            BudgetLevel.Ekonomik => (30, 25, 30, 7, 0),
            BudgetLevel.Orta => (35, 23, 22, 10, 2),
            _ => (40, 22, 18, 10, 3)
        };
        if (r.Days == 1) (stay, food, move) = (0, food + stay / 2, move + stay - stay / 2);
        BudgetLine Line(string name, int percent, string tip) => new() { Category = name, Planned = Math.Round(r.TotalBudget * percent / 100), Tip = tip };
        var lines = new List<BudgetLine>
        {
            Line("Konaklama", stay, r.Days > 1 ? $"{r.Days - 1} gece" : "Günübirlik"),
            Line("Yeme içme", food, $"{r.Days} gün, {r.People} kişi"),
            Line("Ulaşım", move, "Gidiş dönüş ve şehir içi"),
            Line("Müze ve etkinlik", fun, "Giriş biletleri"),
            Line("Alışveriş ve hediye", shop, "")
        };
        lines.Add(new BudgetLine { Category = "Beklenmedik giderler", Planned = r.TotalBudget - lines.Sum(l => l.Planned), Tip = "Dokunmadan ayırın" });
        return lines;
    }
}
