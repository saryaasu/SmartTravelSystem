using System.Collections.Concurrent;
using System.Net;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;

namespace SmartTravel.Data;

/// <summary>
/// Bütün ağ istekleri buradan geçer. Her istek kısa sürede ya sonuç verir ya vazgeçer,
/// böylece yavaş bir sunucu uygulamayı bekletemez. Yanıtlar diskte saklanır.
/// </summary>
public sealed class ApiClient : IDisposable
{
    public const string UserAgent = "SmartTravelSystem/2.2 (kisisel masaustu uygulamasi)";
    readonly HttpClient _http;
    readonly string _cache;
    readonly ConcurrentDictionary<string, DateTime> _resting = new();
    public TimeSpan RetryDelay { get; init; } = TimeSpan.FromSeconds(1);
    public int Attempts { get; init; } = 3;

    public static string DataFolder => Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "SmartTravelSystem");

    public ApiClient(string? cacheFolder = null, HttpMessageHandler? handler = null)
    {
        _http = new HttpClient(handler ?? new SocketsHttpHandler
        {
            AutomaticDecompression = DecompressionMethods.All, ConnectTimeout = TimeSpan.FromSeconds(6), MaxConnectionsPerServer = 2
        })
        { Timeout = TimeSpan.FromSeconds(9) };
        _http.DefaultRequestHeaders.TryAddWithoutValidation("User-Agent", UserAgent);
        _cache = cacheFolder ?? Path.Combine(DataFolder, "onbellek");
        Directory.CreateDirectory(_cache);
    }

    public async Task<JsonDocument> GetJsonAsync(string url, TimeSpan ttl, CancellationToken ct)
    {
        var bytes = await GetAsync(url, ttl, b => { using var _ = JsonDocument.Parse(b); }, ct);
        return JsonDocument.Parse(bytes);
    }

    /// <param name="check">Geçersiz içerikte hata fırlatır; bozuk yanıt önbelleğe girmez.</param>
    public async Task<byte[]> GetAsync(string url, TimeSpan ttl, Action<byte[]>? check, CancellationToken ct)
    {
        var host = new Uri(url).Host;
        var file = Path.Combine(_cache, Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(url)))[..32]);
        if (File.Exists(file) && DateTime.UtcNow - File.GetLastWriteTimeUtc(file) < ttl) return await File.ReadAllBytesAsync(file, ct);

        var reason = $"{host} yoğun";
        // Az önce "yavaşla" diyen sunucuyu bir dakika rahat bırak.
        if (!_resting.TryGetValue(host, out var until) || until < DateTime.UtcNow)
            for (var i = 0; i < Attempts; i++)
            {
                if (i > 0) await Task.Delay(RetryDelay * i, ct);
                try
                {
                    using var res = await _http.GetAsync(url, ct);
                    if (res.StatusCode == HttpStatusCode.TooManyRequests)
                    {
                        _resting[host] = DateTime.UtcNow.AddMinutes(1);
                        break;
                    }
                    if (res.IsSuccessStatusCode)
                    {
                        var bytes = await res.Content.ReadAsByteArrayAsync(ct);
                        check?.Invoke(bytes);
                        var tmp = file + "." + Guid.NewGuid().ToString("N")[..6];
                        await File.WriteAllBytesAsync(tmp, bytes, ct);
                        File.Move(tmp, file, true);
                        return bytes;
                    }
                    reason = $"{host} {(int)res.StatusCode} yanıtı verdi";
                    if ((int)res.StatusCode < 500) break;
                }
                catch (Exception e) when (!ct.IsCancellationRequested && e is HttpRequestException or JsonException or IOException or TaskCanceledException)
                {
                    reason = $"{host} yanıt vermedi";
                }
                ct.ThrowIfCancellationRequested();
            }
        if (File.Exists(file)) return await File.ReadAllBytesAsync(file, ct); // eski kayıt, hiç yoktan iyidir
        throw new HttpRequestException(reason);
    }

    /// <summary>Adresin yanıt kodunu verir; bağlantı kurulamazsa 0 döner. Önbellek kullanmaz.</summary>
    public async Task<int> StatusAsync(string url)
    {
        try
        {
            using var res = await _http.GetAsync(url, HttpCompletionOption.ResponseHeadersRead);
            return (int)res.StatusCode;
        }
        catch (Exception e) when (e is HttpRequestException or TaskCanceledException or IOException) { return 0; }
    }

    public void Dispose() => _http.Dispose();
}
