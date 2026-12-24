using System.Text;
using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Json.Serialization;
using SmartTravel.Entities;

namespace SmartTravel.Data;

public static class TripStore
{
    public static readonly JsonSerializerOptions Json = new()
    {
        WriteIndented = true, PropertyNameCaseInsensitive = true, IgnoreReadOnlyProperties = true,
        Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping,
        ReadCommentHandling = JsonCommentHandling.Skip, AllowTrailingCommas = true,
        Converters = { new JsonStringEnumConverter() }
    };

    public static void Save(Trip trip, string path)
    {
        // Önce yan dosyaya yaz: yarıda kesilirse eski kayıt bozulmaz.
        var tmp = path + ".tmp";
        File.WriteAllText(tmp, JsonSerializer.Serialize(trip, Json), Encoding.UTF8);
        File.Move(tmp, path, true);
    }

    public static Trip Load(string path) =>
        JsonSerializer.Deserialize<Trip>(File.ReadAllText(path), Json) ?? throw new InvalidDataException("Dosya boş.");

    static string Folder
    {
        get
        {
            var f = Path.Combine(ApiClient.DataFolder, "geziler");
            Directory.CreateDirectory(f);
            return f;
        }
    }

    /// <summary>Geziyi kullanıcı klasörüne kaydeder; ana sayfadaki "Gezilerim" buradan okunur.</summary>
    public static void AutoSave(Trip trip) => Save(trip, Path.Combine(Folder, trip.Id + ".json"));
    public static void Delete(string id) => File.Delete(Path.Combine(Folder, Path.GetFileName(id) + ".json"));

    public static List<Trip> All()
    {
        var list = new List<Trip>();
        foreach (var f in Directory.GetFiles(Folder, "*.json"))
            try { list.Add(Load(f)); }
            catch (Exception e) when (e is JsonException or IOException or InvalidDataException) { /* bozuk kayıt listede görünmez */ }
        return list.OrderBy(t => t.Request.Start).ToList();
    }
}
