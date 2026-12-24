using System.Text;
using DevExpress.Utils;
using DevExpress.Utils.Svg;

namespace SmartTravel.UI;

/// <summary>Bütün sayfaların ortak renkleri, biçimleri ve simgeleri.</summary>
static class Theme
{
    public static readonly Color Page = ColorTranslator.FromHtml("#F4F6F4"), Dark = ColorTranslator.FromHtml("#103B3A"), Accent = ColorTranslator.FromHtml("#E4633F"), Teal = ColorTranslator.FromHtml("#0F766E");

    public const string Css = """
        div{font-family:'Segoe UI';color:#1D2B2A;font-size:14px}
        .page{padding:28px 32px 32px 32px;background-color:#F4F6F4;display:flex;flex-direction:column}
        .title{font-size:28px;font-weight:bold;color:#103B3A}
        .lead{font-size:14px;color:#5D6B69;margin-top:4px;margin-bottom:20px}
        .h2{font-size:19px;font-weight:bold;color:#103B3A;margin-top:26px;margin-bottom:12px}
        .row{display:flex;flex-direction:row;align-items:center}
        .wrap{display:flex;flex-direction:row;flex-wrap:wrap}
        .grow{flex-grow:1;flex-basis:0px}
        .mut{color:#5D6B69;font-size:13px}
        .b{font-weight:bold}
        .ic{width:20px;height:20px;margin-right:10px}

        .hero{background-color:#103B3A;border-radius:20px;display:flex;flex-direction:row;margin-bottom:18px}
        .herotext{padding:32px;flex-grow:1;flex-basis:0px;display:flex;flex-direction:column}
        .herophoto{width:360px;height:250px;object-fit:cover;border-radius:0px 20px 20px 0px}
        .city{font-size:40px;font-weight:bold;color:#FFFFFF}
        .country{font-size:15px;color:#A9CFCA;margin-bottom:10px}
        .about{font-size:14px;color:#DCEBE9;margin-bottom:18px}
        .chip{font-size:13px;color:#FFFFFF;background-color:#1F5553;border-radius:14px;padding:6px 13px;margin:0px 8px 8px 0px}
        .hot{background-color:#E4633F}

        .stat{background-color:#FFFFFF;border-radius:14px;padding:16px 18px;margin:0px 14px 14px 0px;width:210px;box-shadow:0px 2px 8px 0px rgba(16,59,58,0.08);display:flex;flex-direction:row}
        .statv{font-size:16px;font-weight:bold;color:#103B3A}
        .statk{font-size:12px;color:#5D6B69}

        .card{width:244px;background-color:#FFFFFF;border-radius:16px;margin:0px 16px 16px 0px;box-shadow:0px 3px 10px 0px rgba(16,59,58,0.10);display:flex;flex-direction:column;cursor:pointer}
        .card:hover{background-color:#EDF6F4}
        .photo{width:244px;height:148px;object-fit:cover;border-radius:16px 16px 0px 0px}
        .ph{width:244px;height:148px;border-radius:16px 16px 0px 0px;display:flex;flex-direction:row;justify-content:center;align-items:center}
        .phic{width:46px;height:46px}
        .cbody{padding:13px 15px 15px 15px;display:flex;flex-direction:column}
        .ct{font-size:16px;font-weight:bold;color:#103B3A}
        .cm{font-size:12px;color:#0F766E;margin-bottom:3px}
        .cd{font-size:13px;color:#5D6B69;margin-top:5px;height:54px;overflow:hidden}
        .btn{font-size:13px;color:#0F766E;background-color:#E1F1EE;border-radius:9px;padding:6px 12px;margin-right:8px;cursor:pointer}
        .btn:hover{background-color:#C6E5DF}
        .on{background-color:#0F766E;color:#FFFFFF}
        .on:hover{background-color:#0B5C56}

        .panel{background-color:#FFFFFF;border-radius:16px;padding:18px 20px;margin:0px 16px 16px 0px;box-shadow:0px 2px 8px 0px rgba(16,59,58,0.08);display:flex;flex-direction:column}
        .item{display:flex;flex-direction:row;padding:9px 0px;align-items:center}
        .line{height:1px;background-color:#E8EDEB}
        .click{cursor:pointer}
        .click:hover{background-color:#F0F6F4}

        .day{display:flex;flex-direction:row;align-items:center;margin-top:20px;margin-bottom:10px}
        .dayno{width:44px;height:34px;border-radius:22px;background-color:#E4633F;color:#FFFFFF;font-size:18px;font-weight:bold;text-align:center;padding-top:10px;margin-right:14px}
        .stop{background-color:#FFFFFF;border-radius:14px;padding:13px 18px;margin-bottom:8px;display:flex;flex-direction:row;align-items:center;box-shadow:0px 1px 5px 0px rgba(16,59,58,0.07)}
        .time{width:104px;font-size:14px;color:#0F766E;font-weight:bold}
        .round{width:22px;height:22px;border-radius:19px;padding:8px;margin-right:16px}

        .wx{width:150px;background-color:#FFFFFF;border-radius:16px;padding:16px;margin:0px 14px 14px 0px;box-shadow:0px 2px 8px 0px rgba(16,59,58,0.08);display:flex;flex-direction:column;align-items:center}
        .wxi{width:44px;height:44px;margin:10px 0px}
        .big{font-size:24px;font-weight:bold;color:#103B3A}
        .track{height:8px;border-radius:4px;background-color:#E3EAE8;display:flex;flex-direction:row}
        .fill{height:8px;border-radius:4px;background-color:#0F766E}
        .warn{background-color:#FFF1EA;border-radius:14px;padding:14px 18px;margin-bottom:16px;display:flex;flex-direction:row;align-items:center}
        .info{background-color:#E1F1EE;border-radius:14px;padding:14px 18px;margin-bottom:16px}

        .side{padding:22px 14px 14px 14px;background-color:#103B3A;display:flex;flex-direction:column}
        .logo{font-size:19px;font-weight:bold;color:#FFFFFF;padding:2px 10px 0px 10px}
        .logos{font-size:12px;color:#8FB8B3;padding:0px 10px 18px 10px}
        .nav{display:flex;flex-direction:row;align-items:center;padding:9px 12px;border-radius:10px;margin-bottom:2px;cursor:pointer}
        .nav:hover{background-color:#1B4E4C}
        .sel{background-color:#2A6562}
        .navt{color:#E6F2F0;font-size:14px}
        .sep{height:1px;background-color:#2A5553;margin:10px 10px}
        """;

    // 24x24 çizgi simgeler
    static readonly Dictionary<string, string> Paths = new()
    {
        ["home"] = "<path d='M4 11l8-7 8 7v9h-5v-6H9v6H4z'/>",
        ["summary"] = "<path d='M12 3l2.6 5.6 6 .7-4.4 4.2 1.2 6L12 16.6 6.600 19.500l1.200-6L3.400 9.300l6-.700z'/>",
        ["plan"] = "<rect x='4' y='5' width='16' height='15' rx='2'/><path d='M4 10h16M8 3v4M16 3v4'/>",
        ["sights"] = "<path d='M3 20h18M5 20v-9M10 20v-9M14 20v-9M19 20v-9M3 11h18L12 4z'/>",
        ["dome"] = "<path d='M5 20v-7a7 7 0 0 1 14 0v7M12 6V3M3 20h18M10 20v-4a2 2 0 0 1 4 0v4'/>",
        ["castle"] = "<path d='M4 20V7h3v3h3V7h4v3h3V7h3v13zM10 20v-4h4v4'/>",
        ["food"] = "<path d='M7 3v18M4 3v5a3 3 0 0 0 6 0V3M17 21v-7M17 14c-3 0-3-11 0-11z'/>",
        ["cup"] = "<path d='M4 9h12v6a4 4 0 0 1-4 4H8a4 4 0 0 1-4-4zM16 10h2a2 2 0 0 1 0 5h-2M8 3v3M12 3v3'/>",
        ["stay"] = "<path d='M3 19V6M3 15h18v4M21 15v-3a3 3 0 0 0-3-3h-7v6'/><circle cx='7' cy='11' r='2'/>",
        ["map"] = "<path d='M12 21s-7-6.200-7-11a7 7 0 0 1 14 0c0 4.800-7 11-7 11z'/><circle cx='12' cy='10' r='2.500'/>",
        ["weather"] = "<circle cx='12' cy='12' r='4'/><path d='M12 3v2M12 19v2M3 12h2M19 12h2M5.600 5.600l1.400 1.400M17 17l1.400 1.400M5.600 18.400l1.400-1.400M17 7l1.400-1.400'/>",
        ["bag"] = "<rect x='5' y='8' width='14' height='12' rx='2'/><path d='M9 8V5a1 1 0 0 1 1-1h4a1 1 0 0 1 1 1v3M10 12v4M14 12v4'/>",
        ["todo"] = "<path d='M4 6l1.500 1.500L8 5M4 13l1.500 1.500L8 12M4 19.500h4M11 6h9M11 13h9M11 19.500h9'/>",
        ["money"] = "<rect x='3' y='6' width='18' height='12' rx='2'/><circle cx='12' cy='12' r='2.500'/><path d='M6 12h.1M18 12h.1'/>",
        ["info"] = "<path d='M4 5h16v11h-9l-4 4v-4H4z'/><path d='M8 9h8M8 12h5'/>",
        ["note"] = "<path d='M5 3h10l4 4v14H5zM8 11h8M8 15h6'/>",
        ["pdf"] = "<path d='M12 3v11M8 10l4 4 4-4M5 20h14'/>",
        ["refresh"] = "<path d='M19 12a7 7 0 1 1-2.100-5M19 3v5h-5'/>",
        ["check"] = "<rect x='4' y='4' width='16' height='16' rx='4'/><path d='M8 12l3 3 5-6'/>",
        ["box"] = "<rect x='4' y='4' width='16' height='16' rx='4'/>",
        ["cloud"] = "<path d='M7 18a4 4 0 0 1 0-8 5 5 0 0 1 9.600-1A4.500 4.500 0 0 1 17 18z'/>",
        ["rain"] = "<path d='M7 14a4 4 0 0 1 0-8 5 5 0 0 1 9.600-1A4.500 4.500 0 0 1 17 14zM8 17l-1 3M12 17l-1 3M16 17l-1 3'/>",
        ["snow"] = "<path d='M12 3v18M4.200 7.500l15.600 9M19.800 7.500l-15.600 9'/>",
        ["plug"] = "<path d='M9 3v5M15 3v5M6 8h12v3a6 6 0 0 1-12 0zM12 17v4'/>",
        ["phone"] = "<path d='M6 4h3l2 5-2.500 1.500a11 11 0 0 0 5 5L15 13l5 2v3a2 2 0 0 1-2 2A14 14 0 0 1 4 6a2 2 0 0 1 2-2z'/>",
        ["clock"] = "<circle cx='12' cy='12' r='8.500'/><path d='M12 7v5l3.500 2'/>",
        ["walk"] = "<path d='M12 3a9 9 0 1 0 .1 0M15.500 8.500l-2 5-5 2 2-5z'/>",
        ["trash"] = "<path d='M5 7h14M9 7V4h6v3M7 7l1 13h8l1-13'/>",
        ["help"] = "<rect x='4' y='4' width='16' height='16' rx='4'/><path d='M12 8v8M8 12h8'/>"
    };

    static readonly (string Suffix, string Color)[] Tones = [("", "#0F766E"), ("-w", "#FFFFFF"), ("-g", "#8A9896"), ("-o", "#E4633F"), ("-l", "#A9CFCA")];

    public static SvgImageCollection Icons { get; } = LoadIcons();

    static SvgImageCollection LoadIcons()
    {
        var list = new SvgImageCollection();
        foreach (var (name, path) in Paths)
            foreach (var (suffix, color) in Tones)
            {
                var svg = $"<svg xmlns='http://www.w3.org/2000/svg' viewBox='0 0 24 24'><g fill='none' stroke='{color}' stroke-width='1.8' stroke-linecap='round' stroke-linejoin='round'>{path}</g></svg>";
                list.Add(name + suffix, SvgImage.FromStream(new MemoryStream(Encoding.UTF8.GetBytes(svg))));
            }
        return list;
    }

    /// <summary>Yer türünün simgesi ve fotoğraf yokken kullanılan zemin rengi.</summary>
    public static (string Icon, string Back) Look(string category) => category switch
    {
        "Müze" or "Sanat galerisi" => ("sights", "#5B6BA8"),
        "Cami" or "Kilise" or "Tapınak" or "Sinagog" => ("dome", "#8A6FA8"),
        "Tarihî yer" => ("castle", "#A8794F"),
        "Manzara noktası" => ("walk", "#3E8CA8"),
        "Park ve bahçe" or "Park" or "Şelale" or "Mağara" => ("weather", "#4F9468"),
        "Plaj" => ("weather", "#2F9BA5"),
        "Çarşı ve pazar" or "Alışveriş merkezi" => ("bag", "#C2703D"),
        "Eğlence parkı" or "Hayvanat bahçesi" or "Akvaryum" => ("summary", "#C4587A"),
        "Restoran" => ("food", "#C2553D"),
        "Kafe" or "Pastane ve tatlıcı" or "Dondurmacı" or "Bar" => ("cup", "#9A6B4B"),
        "Otel" or "Hostel" or "Pansiyon" => ("stay", "#4B6E9A"),
        "Hastane" or "Eczane" or "Polis" => ("help", "#B84A4A"),
        _ => ("map", "#4C8580")
    };

    /// <summary>Metni şablona güvenle koyar: etiket ve veri bağlama işaretleri düz yazıya döner.</summary>
    public static string E(string s) => s.Replace('<', '‹').Replace('>', '›').Replace("${", "$ (").Replace("&", "+").Replace("\"", "”").Replace("\r", "").Replace("\n", "<br/>");
}
