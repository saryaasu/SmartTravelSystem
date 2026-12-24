using System.Text.Json;
using System.Text.Json.Serialization;
using SmartTravel.Entities;

namespace SmartTravel.Data;

/// <summary>Veritabanından önceki sürümün "geziler" klasöründeki JSON kayıtlarını veritabanına aktarır.</summary>
public static class OldTripFiles
{
    static readonly JsonSerializerOptions Json = new() { PropertyNameCaseInsensitive = true, Converters = { new JsonStringEnumConverter() } };

    /// <summary>Aktarılan dosya silinmez, sonuna ".aktarildi" eklenir. Bozuk dosya olduğu yerde kalır. Aktarılan gezi sayısını verir.</summary>
    public static int Import(string folder, ITripRepository trips)
    {
        if (!Directory.Exists(folder)) return 0;
        var count = 0;
        foreach (var file in Directory.GetFiles(folder, "*.json"))
            try
            {
                if (JsonSerializer.Deserialize<Trip>(File.ReadAllText(file), Json) is not { } trip) continue;
                if (trips.Load(trip.Id) is null) trips.Save(trip);
                File.Move(file, file + ".aktarildi", true);
                count++;
            }
            catch (Exception e) when (e is JsonException or IOException or UnauthorizedAccessException) { /* sonraki açılışta yeniden denenir */ }
        return count;
    }
}
