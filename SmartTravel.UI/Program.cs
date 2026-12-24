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
        Application.ThreadException += (_, e) => { Log(e.Exception); XtraMessageBox.Show(e.Exception.Message, "Beklenmeyen hata", MessageBoxButtons.OK, MessageBoxIcon.Error); };
        var trips = new SqliteTripRepository(SqliteTripRepository.DefaultFile);
        OldTripFiles.Import(Path.Combine(ApiClient.DataFolder, "geziler"), trips);
        Application.Run(new MainForm(trips));
    }

    /// <summary>Hata ayrıntısını %LocalAppData%\SmartTravelSystem\hata.txt dosyasına ekler.</summary>
    static void Log(object error)
    {
        try
        {
            Directory.CreateDirectory(ApiClient.DataFolder);
            File.AppendAllText(Path.Combine(ApiClient.DataFolder, "hata.txt"), $"{DateTime.Now:s}\n{error}\n\n");
        }
        catch (IOException) { }
    }
}
