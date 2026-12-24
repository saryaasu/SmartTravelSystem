using System.Globalization;
using DevExpress.LookAndFeel;
using DevExpress.XtraEditors;
using SmartTravel.Data;

namespace SmartTravel.UI;

static class Program
{
    [STAThread]
    static void Main()
    {
        CultureInfo.DefaultThreadCurrentCulture = CultureInfo.DefaultThreadCurrentUICulture =
            CultureInfo.CurrentCulture = CultureInfo.CurrentUICulture = new CultureInfo("tr-TR");
        ApplicationConfiguration.Initialize();
        WindowsFormsSettings.SetPerMonitorDpiAware();
        WindowsFormsSettings.DefaultFont = new Font("Segoe UI", 9.75f);
        UserLookAndFeel.Default.SetSkinStyle(SkinStyle.WXI);
        DevExpress.XtraEditors.Controls.Localizer.Active = new TurkishEditors();
        AppDomain.CurrentDomain.UnhandledException += (_, e) => Log(e.ExceptionObject);
        Application.ThreadException += (_, e) => { Log(e.Exception); XtraMessageBox.Show(Describe(e.Exception), "Beklenmeyen hata", MessageBoxButtons.OK, MessageBoxIcon.Error); };
        var trips = new SqliteTripRepository(SqliteTripRepository.DefaultFile);
        OldTripFiles.Import(Path.Combine(ApiClient.DataFolder, "geziler"), trips);
        Application.Run(new MainForm(trips));
    }

    /// <summary>Hata kutusunda gösterilen açıklama. Bazı hataların iletisi boş gelir, o zaman hatanın türü yazılır.</summary>
    static string Describe(Exception error)
    {
        var cause = error.GetBaseException();
        // Kurulum klasöründen bir .dll silinmişse .NET, dosya adı yerine derlemenin tam adını verir.
        if (cause is FileNotFoundException { FileName: { } name } && name.Contains(", Version="))
            return $"Uygulamanın bir dosyası eksik: {name[..name.IndexOf(',')]}.dll\n\nUygulamayı kapatıp kurulumu yeniden çalıştırın. Kayıtlı gezileriniz silinmez.";
        var message = string.IsNullOrWhiteSpace(cause.Message) ? cause.GetType().Name : cause.Message;
        return $"{message}\n\nAyrıntılar şu dosyaya yazıldı:\n{LogFile}";
    }

    static string LogFile => Path.Combine(ApiClient.DataFolder, "hata.txt");

    /// <summary>Hata ayrıntısını %LocalAppData%\SmartTravelSystem\hata.txt dosyasına ekler.</summary>
    static void Log(object error)
    {
        try
        {
            Directory.CreateDirectory(ApiClient.DataFolder);
            File.AppendAllText(LogFile, $"{DateTime.Now:s}\n{error}\n\n");
        }
        catch (IOException) { }
    }
}
