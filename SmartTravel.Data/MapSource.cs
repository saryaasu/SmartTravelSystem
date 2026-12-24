namespace SmartTravel.Data;

/// <summary>
/// Harita görüntüsünün kaynağı. Varsayılan OpenStreetMap'tir; kullanıcı ücretsiz bir MapTiler anahtarı girerse o kullanılır.
/// Şablondaki {1}/{2}/{3} yakınlık, sütun ve satırdır; {0} DevExpress'te alt alan adıdır.
/// </summary>
public sealed record MapSource(string Name, string Template, string Credit, string CreditUrl)
{
    static string KeyFile => Path.Combine(ApiClient.DataFolder, "harita-anahtari.txt");

    public static MapSource Osm { get; } = new("osm", "https://tile.openstreetmap.org/{1}/{2}/{3}.png", "© OpenStreetMap katkıcıları", "https://www.openstreetmap.org/copyright");

    public static MapSource MapTiler(string key) => new("maptiler",
        "https://api.maptiler.com/maps/streets-v4/256/{1}/{2}/{3}.png?key=" + Uri.EscapeDataString(key), "© MapTiler © OpenStreetMap katkıcıları", "https://www.maptiler.com/copyright/");

    public static string LoadKey() => File.Exists(KeyFile) ? File.ReadAllText(KeyFile).Trim() : "";

    public static void SaveKey(string key)
    {
        Directory.CreateDirectory(ApiClient.DataFolder);
        File.WriteAllText(KeyFile, key.Trim());
    }

    /// <summary>Verilen konumu içeren harita parçasının adresi.</summary>
    public string TileUrl(double lat, double lon, int zoom)
    {
        var n = 1 << zoom;
        var rad = lat * Math.PI / 180;
        var x = Math.Clamp((int)((lon + 180) / 360 * n), 0, n - 1);
        var y = Math.Clamp((int)((1 - Math.Asinh(Math.Tan(rad)) / Math.PI) / 2 * n), 0, n - 1);
        return string.Format(System.Globalization.CultureInfo.InvariantCulture, Template, "", zoom, x, y);
    }
}
