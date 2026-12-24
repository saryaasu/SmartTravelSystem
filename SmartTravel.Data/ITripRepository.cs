using SmartTravel.Entities;

namespace SmartTravel.Data;

/// <summary>Kayıtlı gezilerin saklandığı yer. Arayüz yalnızca bunu bilir, veritabanını bilmez.</summary>
public interface ITripRepository
{
    /// <summary>Bütün geziler, yalnızca liste bilgileriyle (yerler, plan ve listeler boş gelir).</summary>
    List<Trip> List();
    /// <summary>Gezinin tamamı; kayıt yoksa null.</summary>
    Trip? Load(string id);
    void Save(Trip trip);
    void Delete(string id);
}
