# Akıllı Seyahat Sistemi (SmartTravelSystem)

Gideceğiniz yeri yazınca günlük gezi planını, görülecek yerleri, yeme içme ve oturma önerilerini, haritayı, havayı, valiz listesini, yapılacakları ve bütçeyi hazırlayan Windows masaüstü uygulaması. C#, .NET 10 ve DevExpress WinForms ile yazıldı.

## Çalıştırma (Visual Studio)

1. Visual Studio 2026 ve [.NET 10 SDK](https://dotnet.microsoft.com/download/dotnet/10.0) kurulu olsun.
2. `SmartTravelSystem.slnx` dosyasını açın.
3. Çözüm Gezgini'nde **SmartTravel.UI** projesine sağ tıklayıp **Başlangıç Projesi Olarak Ayarla** deyin.
4. **F5** tuşuna basın. İlk açılışta DevExpress paketleri nuget.org'dan iner, birkaç GB boş yer gerekir.

VS Code ile: klasörü açın, Microsoft'un **C#** eklentisini ekleyin, F5'e basın. Terminalden: `dotnet run --project SmartTravel.UI`

**DevExpress anahtarı:** [Download Manager](https://www.devexpress.com/ClientCenter/DownloadManager/) sayfasından alıp `%AppData%\DevExpress\DevExpress_License.txt` olarak kaydedin. Anahtar yoksa deneme penceresi çıkar, kapatınca uygulama açılır. Lisansınız başka sürüm içinse `SmartTravel.UI.csproj` içindeki `DevExpressVersion` değerini değiştirin.

## Sık çıkan uyarılar

| Uyarı | Anlamı ve çözümü |
|---|---|
| DX1000, DX1001 veya "Trial Version" penceresi | DevExpress anahtarı tanıtılmamış ya da deneme sürümü. Uygulama yine çalışır. |
| DX1004 | Deneme süresi bitmiş, lisans anahtarı gerekir. |
| NETSDK1045 | .NET 10 SDK kurulu değil. Kurup Visual Studio'yu yeniden açın. |
| CS8104 veya "disk dolu" | Diskte yer kalmamış. Projeyi başka diske taşıyın ya da yer açın. |
| "Sınıf Kitaplığı doğrudan başlatılamaz" | Başlangıç projesini SmartTravel.UI yapın. |

## Katmanlar

| Proje | İçinde ne var |
|---|---|
| `SmartTravel.Entities` | Gezi, yer, gün, valiz ve bütçe sınıfları |
| `SmartTravel.Data` | Hazır şehir rehberi (`rehber.txt`), internet kaynakları, önbellek, gezi kaydı |
| `SmartTravel.Services` | Günlük plan, valiz, yapılacaklar, bütçe, rapor |
| `SmartTravel.UI` | DevExpress arayüzü |
| `SmartTravel.Tests` | Testler: `dotnet test SmartTravel.Tests` |

Yeni şehir eklemek için `SmartTravel.Data/rehber.txt` dosyasındaki bir şehri örnek alın.

## Veriler nereden geliyor

| Bilgi | Kaynak |
|---|---|
| 36 şehrin görülecek yerleri, lezzetleri, semtleri | Uygulamanın içindeki rehber, internetsiz de çalışır |
| Restoran, kafe, otel, eczane, diğer yerler | OpenStreetMap, [Photon](https://photon.komoot.io) üzerinden |
| Yer arama ve hava | [Open-Meteo](https://open-meteo.com), ticari olmayan kullanım için ücretsiz |
| Açıklama ve fotoğraf | Türkçe Vikipedi (CC BY-SA) ve Wikimedia Commons, her fotoğrafın lisansı kendi sayfasındadır |
| Harita | [OpenStreetMap](https://operations.osmfoundation.org/policies/tiles/), atıf yazısını kaldırmayın. İsterseniz **Harita kaynağı** düğmesinden ücretsiz [MapTiler](https://www.maptiler.com/cloud/pricing/) anahtarı girebilirsiniz |
| Döviz | [Frankfurter](https://frankfurter.dev) |

Hiçbiri anahtar istemez. Çok kullanıcılı ya da ticari bir ürün için ücretli sürümlere veya kendi sunucunuza geçin.

## Bilmeniz gerekenler

- Plan önce hazır rehberle açılır, internet verisi geldikçe eklenir. Sunucu yanıt vermezse 40 saniyede beklemeyi bırakır.
- Yorum puanı, fiyat ve boş oda bilgisi yoktur. Bir yere basınca Google Haritalar açılır.
- Rehberdeki konum ve süreler yaklaşıktır. Açılış saatlerini gitmeden doğrulayın.
- 14 günden uzak tarihlerde son üç yılın aynı günlerinin ortalaması gösterilir.
- Geziler `%LocalAppData%\SmartTravelSystem` klasöründe saklanır. Hata ayrıntıları aynı yerdeki `hata.txt` dosyasındadır.
