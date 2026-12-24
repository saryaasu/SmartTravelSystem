namespace SmartTravel.Data;

public sealed record CountryInfo(string Code, string Currency, string Emergency, string Plugs, string Language, bool DrivesLeft = false)
{
    /// <summary>Türkiye'deki C/F fişler bu ülkede adaptörsüz takılır mı?</summary>
    public bool NeedsAdapter => !Plugs.Split('/').Any(p => p is "C" or "F" or "E");
    /// <summary>C/F yanında başka priz tipi de yaygınsa adaptör yine de önerilir.</summary>
    public bool MayNeedAdapter => !NeedsAdapter && Plugs.Split('/').Any(p => p is not ("C" or "F" or "E"));
}

public static class Countries
{
    static readonly Dictionary<string, CountryInfo> All = new CountryInfo[]
    {
        new("TR", "TRY", "112", "C/F", "tr"),
        new("DE", "EUR", "112 (polis 110)", "C/F", "de"),
        new("AT", "EUR", "112", "C/F", "de"),
        new("CH", "CHF", "112 (polis 117, ambulans 144)", "C/J", "de"),
        new("FR", "EUR", "112", "C/E", "fr"),
        new("BE", "EUR", "112", "C/E", "fr"),
        new("NL", "EUR", "112", "C/F", "nl"),
        new("IT", "EUR", "112", "C/F/L", "it"),
        new("ES", "EUR", "112", "C/F", "es"),
        new("PT", "EUR", "112", "C/F", "pt"),
        new("GR", "EUR", "112", "C/F", "el"),
        new("BG", "EUR", "112", "C/F", "bg"),
        new("RO", "RON", "112", "C/F", "ro"),
        new("HU", "HUF", "112", "C/F", "hu"),
        new("CZ", "CZK", "112", "C/E", "cs"),
        new("PL", "PLN", "112", "C/E", "pl"),
        new("HR", "EUR", "112", "C/F", "hr"),
        new("RS", "RSD", "192 polis, 194 ambulans, 193 itfaiye", "C/F", "sr"),
        new("BA", "BAM", "112 (polis 122, ambulans 124)", "C/F", "sr"),
        new("ME", "EUR", "112", "C/F", "sr"),
        new("MK", "MKD", "112", "C/F", "mk"),
        new("AL", "ALL", "112", "C/F", "sq"),
        new("SE", "SEK", "112", "C/F", "sv"),
        new("NO", "NOK", "112 polis, 113 ambulans, 110 itfaiye", "C/F", "no"),
        new("DK", "DKK", "112", "C/F/K", "da"),
        new("FI", "EUR", "112", "C/F", "fi"),
        new("IS", "ISK", "112", "C/F", "is"),
        new("IE", "EUR", "112 veya 999", "G", "en", true),
        new("GB", "GBP", "999 veya 112", "G", "en", true),
        new("CY", "EUR", "112", "G", "el", true),
        new("MT", "EUR", "112", "G", "en", true),
        new("US", "USD", "911", "A/B", "en"),
        new("CA", "CAD", "911", "A/B", "en"),
        new("MX", "MXN", "911", "A/B", "es"),
        new("BR", "BRL", "190 polis, 192 ambulans, 193 itfaiye", "C/N", "pt"),
        new("AR", "ARS", "911", "C/I", "es"),
        new("JP", "JPY", "110 polis, 119 ambulans ve itfaiye", "A/B", "ja", true),
        new("KR", "KRW", "112 polis, 119 ambulans ve itfaiye", "C/F", "ko"),
        new("CN", "CNY", "110 polis, 120 ambulans, 119 itfaiye", "A/C/I", "zh"),
        new("TH", "THB", "191 polis, 1669 ambulans, 1155 turist polisi", "A/B/C/O", "th", true),
        new("SG", "SGD", "999 polis, 995 ambulans ve itfaiye", "G", "en", true),
        new("MY", "MYR", "999", "G", "ms", true),
        new("ID", "IDR", "112", "C/F", "id", true),
        new("IN", "INR", "112", "C/D/M", "en", true),
        new("AE", "AED", "999 polis, 998 ambulans", "G", "ar"),
        new("SA", "SAR", "911 (bölgeye göre 999 polis, 997 ambulans)", "G", "ar"),
        new("QA", "QAR", "999", "G", "ar"),
        new("EG", "EGP", "122 polis, 123 ambulans, 126 turist polisi", "C/F", "ar"),
        new("MA", "MAD", "19 polis (şehir), 15 ambulans", "C/E", "ar"),
        new("TN", "TND", "197 polis, 190 ambulans", "C/E", "ar"),
        new("GE", "GEL", "112", "C/F", "ka"),
        new("AZ", "AZN", "112 (polis 102, ambulans 103)", "C/F", "az"),
        new("RU", "RUB", "112", "C/F", "ru"),
        new("AU", "AUD", "000", "I", "en", true),
        new("NZ", "NZD", "111", "I", "en", true),
        new("ZA", "ZAR", "112 (cepten), 10111 polis", "C/M/N", "en", true),
    }.ToDictionary(c => c.Code);

    public static CountryInfo? Find(string code) => All.GetValueOrDefault(code.ToUpperInvariant());

    /// <summary>Resmî vize bilgisi değişebildiği için uygulama vize durumu iddia etmez, kaynağa yönlendirir.</summary>
    public const string VisaUrl = "https://www.mfa.gov.tr/turk-vatandaslarinin-tabi-oldugu-vize-uygulamalari.tr.mfa";
}

public sealed record Phrase(string Turkce, string Yerel);

public static class Phrases
{
    static readonly string[] Keys =
        ["Merhaba", "Teşekkürler", "Lütfen", "Evet / Hayır", "Hesap, lütfen", "Ne kadar?", "Tuvalet nerede?", "İmdat!"];

    static readonly Dictionary<string, (string Name, string[] Text)> All = new()
    {
        ["en"] = ("İngilizce", ["Hello", "Thank you", "Please", "Yes / No", "The bill, please", "How much?", "Where is the toilet?", "Help!"]),
        ["de"] = ("Almanca", ["Hallo", "Danke", "Bitte", "Ja / Nein", "Die Rechnung, bitte", "Wie viel kostet das?", "Wo ist die Toilette?", "Hilfe!"]),
        ["fr"] = ("Fransızca", ["Bonjour", "Merci", "S'il vous plaît", "Oui / Non", "L'addition, s'il vous plaît", "Combien ça coûte ?", "Où sont les toilettes ?", "Au secours !"]),
        ["it"] = ("İtalyanca", ["Ciao / Buongiorno", "Grazie", "Per favore", "Sì / No", "Il conto, per favore", "Quanto costa?", "Dov'è il bagno?", "Aiuto!"]),
        ["es"] = ("İspanyolca", ["Hola", "Gracias", "Por favor", "Sí / No", "La cuenta, por favor", "¿Cuánto cuesta?", "¿Dónde está el baño?", "¡Ayuda!"]),
        ["pt"] = ("Portekizce", ["Olá", "Obrigado / Obrigada", "Por favor", "Sim / Não", "A conta, por favor", "Quanto custa?", "Onde fica a casa de banho?", "Socorro!"]),
        ["nl"] = ("Felemenkçe", ["Hallo", "Dank u wel", "Alstublieft", "Ja / Nee", "De rekening, alstublieft", "Hoeveel kost het?", "Waar is het toilet?", "Help!"]),
        ["el"] = ("Yunanca", ["Yia sas (Γεια σας)", "Efharisto (Ευχαριστώ)", "Parakalo (Παρακαλώ)", "Ne / Ohi (Ναι / Όχι)", "Ton logariasmo, parakalo", "Poso kani?", "Pu ine i tualeta?", "Voithia! (Βοήθεια!)"]),
        ["ru"] = ("Rusça", ["Zdravstvuyte (Здравствуйте)", "Spasibo (Спасибо)", "Pojaluysta (Пожалуйста)", "Da / Net (Да / Нет)", "Sçot, pojaluysta", "Skolko stoit?", "Gde tualet?", "Pomogite! (Помогите!)"]),
        ["ja"] = ("Japonca", ["Konnichiwa (こんにちは)", "Arigatō gozaimasu (ありがとうございます)", "Onegaishimasu (お願いします)", "Hai / Iie (はい / いいえ)", "Okaikei onegaishimasu", "Ikura desu ka?", "Toire wa doko desu ka?", "Tasukete! (助けて!)"]),
        ["ar"] = ("Arapça", ["Merhaba / Es-selâmu aleyküm", "Şukran (شكرا)", "Min fadlak (من فضلك)", "Neam / Lâ (نعم / لا)", "El-hisab, min fadlak", "Bikem?", "Eyne'l-hammam?", "En-necde! (النجدة!)"]),
        ["az"] = ("Azerbaycanca", ["Salam", "Təşəkkür edirəm", "Zəhmət olmasa", "Bəli / Xeyr", "Hesab, zəhmət olmasa", "Neçəyədir?", "Tualet haradadır?", "Kömək edin!"]),
    };

    /// <summary>Yerel dil listede yoksa İngilizce kalıplar döner.</summary>
    public static (string Language, List<Phrase> Items) For(string? lang)
    {
        var (name, text) = lang is not null && All.TryGetValue(lang, out var x) ? x : All["en"];
        return (name, Keys.Zip(text, (k, t) => new Phrase(k, t)).ToList());
    }
}
