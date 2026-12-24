using System.Collections.Concurrent;
using SmartTravel.Data;

namespace SmartTravel.UI;

/// <summary>Fotoğrafları arka planda indirir; gelen fotoğraf sayfaya sonradan eklenir.</summary>
static class PhotoCache
{
    static readonly ConcurrentDictionary<string, Image?> Images = new();
    static readonly SemaphoreSlim Gate = new(2);
    public static TravelApi? Api { get; set; }
    public static event Action? Loaded;

    static string Key(string url) => "foto" + Convert.ToHexString(System.Security.Cryptography.SHA1.HashData(System.Text.Encoding.UTF8.GetBytes(url)))[..16];

    public static Image? Get(string key) => Images.GetValueOrDefault(key);

    /// <summary>Fotoğraf hazırsa şablondaki adını verir, değilse indirmeyi başlatıp null döner.</summary>
    public static string? Name(string url)
    {
        // Vikipedi fotoğrafları upload. ya da thumb.wikimedia.org adresinden verir.
        if (!Uri.TryCreate(url, UriKind.Absolute, out var u) || u.Scheme != "https" || !u.Host.EndsWith(".wikimedia.org", StringComparison.Ordinal)) return null;
        var key = Key(url);
        if (Images.TryGetValue(key, out var img)) return img is null ? null : key;
        if (Images.TryAdd(key, null)) _ = LoadAsync(key, url);
        return null;
    }

    static async Task LoadAsync(string key, string url)
    {
        await Gate.WaitAsync();
        try
        {
            var bytes = await Api!.PhotoAsync(url, default);
            using var raw = Image.FromStream(new MemoryStream(bytes));
            Images[key] = new Bitmap(raw);
            Loaded?.Invoke();
        }
        catch (Exception e) when (e is HttpRequestException or IOException or ArgumentException or OperationCanceledException) { /* renkli zemin kalır */ }
        finally { Gate.Release(); }
    }
}
