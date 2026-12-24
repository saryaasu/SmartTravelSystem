using DevExpress.XtraEditors;
using SmartTravel.Data;
using SmartTravel.Entities;
using SmartTravel.Services;

namespace SmartTravel.UI;

sealed class MainForm : XtraForm
{
    readonly ITripRepository _trips;
    readonly ApiClient _http = new();
    readonly TravelApi _api;
    readonly RequestPanel _request;
    readonly HtmlPage _side = new(Theme.Dark), _page = new(Theme.Page);
    readonly MapPage _map;
    readonly MemoEdit _notes = new() { Dock = DockStyle.Fill };
    readonly Panel _notesPage = new() { Dock = DockStyle.Fill, Padding = new Padding(32, 28, 32, 32), BackColor = Color.FromArgb(244, 246, 244), Visible = false };
    readonly Panel _left = new() { Dock = DockStyle.Left, Width = 236 }, _form = new() { Dock = DockStyle.Left, Width = 330, BackColor = Color.White };
    readonly System.Windows.Forms.Timer _redraw = new() { Interval = 250 };
    Trip? _trip;
    string _current = "ana", _filter = "";
    CancellationTokenSource? _work;
    static DateOnly Today => DateOnly.FromDateTime(DateTime.Today);

    public MainForm(ITripRepository trips)
    {
        _trips = trips;
        _api = new TravelApi(_http);
        _map = new MapPage(_http) { Visible = false };
        PhotoCache.Api = _api;
        _request = new RequestPanel(_api) { Dock = DockStyle.Fill };
        Text = "Akıllı Seyahat";
        IconOptions.Icon = Icon.ExtractAssociatedIcon(Environment.ProcessPath!);
        Size = new Size(1360, 860);
        MinimumSize = new Size(1040, 680);
        StartPosition = FormStartPosition.CenterScreen;
        BackColor = Theme.Page;

        _left.Controls.Add(_side);
        _form.Controls.Add(_request);
        _notes.Properties.NullValuePrompt = "Rezervasyon numaraları, adresler, aklınıza gelenler…";
        _notesPage.Controls.Add(_notes);
        _notesPage.Controls.Add(new LabelControl { Text = "Notlarım", Dock = DockStyle.Top, Padding = new Padding(0, 0, 0, 14), Appearance = { Font = new Font("Segoe UI", 20, FontStyle.Bold), ForeColor = Theme.Dark } });
        Controls.AddRange([_page, _map, _notesPage, _form, _left]);

        _side.Action += Act;
        _page.Action += Act;
        _request.Create.Click += async (_, _) => await CreateAsync();
        _notes.EditValueChanged += (_, _) => { if (_trip is not null) _trip.Notes = _notes.Text; };
        // Art arda gelen veri ve fotoğraflar tek çizimde toplanır.
        _redraw.Tick += (_, _) => { _redraw.Stop(); Draw(true); };
        PhotoCache.Loaded += () => { if (IsHandleCreated && !IsDisposed) BeginInvoke(_redraw.Start); };
        FormClosing += (_, _) => { _work?.Cancel(); Save(); };
        // Form paneli yazıyla birlikte ekran ölçeğine göre büyür (%125, %150).
        HandleCreated += (_, _) => _form.Width = LogicalToDeviceUnits(330);
        DpiChanged += (_, _) => _form.Width = LogicalToDeviceUnits(330);
        Shown += (_, _) => Go("ana");
    }

    // ---------- Gezinme ----------
    void Go(string page)
    {
        Save();
        _current = page;
        _filter = "";
        Draw(false);
    }

    void Draw(bool keepScroll)
    {
        _side.Show(Pages.Side(_current, _trip), true);
        _form.Visible = _current == "ana";
        _map.Visible = _current == "harita";
        _notesPage.Visible = _current == "not";
        _page.Visible = !_map.Visible && !_notesPage.Visible;
        if (_current == "ana") { _page.Show(Pages.Home(_trips.List()), keepScroll); return; }
        if (_trip is not { } t) return;
        switch (_current)
        {
            case "harita": if (!keepScroll) _map.Show(t); break;
            case "not": if (!keepScroll) _notes.Text = t.Notes; break;
            default:
                _page.Show(_current switch
                {
                    "plan" => Pages.Plan(t),
                    "gezi" => Pages.Sights(t, _filter),
                    "yemek" => Pages.List(t, "Yeme içme", "Gezeceğiniz yerlerin çevresindeki restoran, kafe, tatlıcı ve parklar. Yorumlar için yere basın.", _filter, PlaceKind.YemeIcme, PlaceKind.Oturma),
                    "otel" => Pages.List(t, "Konaklama ve sağlık", "Yakındaki oteller, hastaneler ve eczaneler. Fiyat ve boş oda bilgisi içermez.", _filter, PlaceKind.Konaklama, PlaceKind.Acil),
                    "hava" => Pages.Weather(t),
                    "valiz" => Pages.Pack(t),
                    "yapilacak" => Pages.Todo(t, Today),
                    "butce" => Pages.Budget(t),
                    "bilgi" => Pages.Info(t),
                    _ => Pages.Summary(t, _work is not null, Today)
                }, keepScroll);
                break;
        }
    }

    // ---------- Tıklamalar ----------
    async void Act(string action, string value)
    {
        switch (action)
        {
            case "sayfa": Go(value); return;
            case "sehir": _request.Pick(Guide.Find(value)!.Destination); return;
            case "ac": Open(value); return;
            case "sil":
                if (Ask("Bu gezi silinsin mi?")) { _trips.Delete(value); if (_trip?.Id == value) { _work?.Cancel(); _trip = null; } Draw(true); }
                return;
        }
        if (_trip is not { } t) return;
        switch (action)
        {
            case "yer": if (t.Places.FirstOrDefault(p => p.Id == value) is { } place) Browser.Open(place.MapsUrl); return;
            case "rota": Browser.Open(Links.Route(t.Plan.Where(p => p.Day == int.Parse(value) && p.PlaceId != "").Select(p => (p.Lat, p.Lon)).ToList())); return;
            case "vize": Browser.Open(Countries.VisaUrl); return;
            case "pdf": ExportPdf(t); return;
            case "takvim": ExportCalendar(t); return;
            case "yenile": await EnrichAsync(t); return;
            case "filtre": _filter = value; Draw(false); return;
            case "cikar": TripService.Exclude(t, value); break;
            case "ekle":
                TripService.Pin(t, value);
                if (t.Plan.All(p => p.PlaceId != value)) Tell("Bu yer sabitlendi ama günlere sığmadı. Gün sayısını artırın ya da plandan bir yer çıkarın.");
                break;
            case "esya": Toggle(t.Packing[int.Parse(value)]); break;
            case "is": t.Todos[int.Parse(value)].Done ^= true; break;
            case "esyaekle":
                if (XtraInputBox.Show(this, "Eşyanın adı", "Eşya ekle", "")?.Trim() is not { Length: > 0 } name) return;
                t.Packing.Add(new PackingItem { Group = Packing.Own, Name = name });
                break;
            case "harca": if (AskMoney("Eklenecek harcama (TL)", 0) is { } spent) t.Budget[int.Parse(value)].Spent += spent; break;
            case "pay": if (AskMoney("Bu kaleme ayrılan tutar (TL)", t.Budget[int.Parse(value)].Planned) is { } share) t.Budget[int.Parse(value)].Planned = share; break;
            case "toplam":
                if (AskMoney("Toplam bütçe (TL)", t.Budget.Sum(b => b.Planned)) is not { } total) return;
                t.Request.TotalBudget = total;
                var old = t.Budget;
                t.Budget = BudgetPlan.Build(t.Request);
                foreach (var b in t.Budget) b.Spent = old.FirstOrDefault(o => o.Category == b.Category)?.Spent ?? 0;
                break;
        }
        Save();
        Draw(true);
    }

    static void Toggle(PackingItem p) => p.Packed ^= true;

    decimal? AskMoney(string label, decimal now)
    {
        var text = XtraInputBox.Show(this, label, "Bütçe", now == 0 ? "" : now.ToString("0", Tr.Culture));
        if (string.IsNullOrWhiteSpace(text)) return null;
        if (decimal.TryParse(text, System.Globalization.NumberStyles.Number, Tr.Culture, out var v) && v is >= 0 and < 1_000_000_000) return v;
        Tell("Geçerli bir tutar yazın, örneğin 1500.");
        return null;
    }

    // ---------- Gezi oluşturma ----------
    async Task CreateAsync()
    {
        _request.Create.Enabled = false;
        try
        {
            if (await _request.GetRequestAsync() is not { } r) return;
            Save();
            _trip = TripService.Create(r, Today);
            Go("ozet");
        }
        finally { _request.Create.Enabled = true; }
        await EnrichAsync(_trip!);
    }

    void Open(string id)
    {
        if (_trips.Load(id) is not { } trip) return;
        _work?.Cancel();
        _trip = trip;
        Go("ozet");
    }

    async Task EnrichAsync(Trip trip)
    {
        _work?.Cancel();
        var work = _work = new CancellationTokenSource();
        Draw(true);
        try
        {
            // Değişiklikler hep arayüz iş parçacığında uygulanır; ekranda başka gezi açıldıysa çizilmez.
            await Task.Run(() => new TripService(_api).EnrichAsync(trip, Today, change =>
            {
                if (IsDisposed || work.IsCancellationRequested) return;
                Invoke(() => { change(); if (_trip == trip) { _redraw.Stop(); _redraw.Start(); } });
            }, work.Token));
        }
        catch (Exception e) when (e is OperationCanceledException or ObjectDisposedException or InvalidOperationException && work.IsCancellationRequested) { return; }
        finally
        {
            if (_work == work) _work = null;
            work.Dispose();
        }
        if (IsDisposed) return;
        Save(trip);
        if (_trip == trip) Draw(true);
    }

    // ---------- Kayıt ve dışa aktarma ----------
    void Save()
    {
        if (_trip is not null) Save(_trip);
    }

    void Save(Trip trip)
    {
        try { _trips.Save(trip); }
        catch (System.Data.Common.DbException e) { Tell("Gezi kaydedilemedi.\n\n" + e.Message); }
    }

    void ExportPdf(Trip t) => Export(t, "PDF|*.pdf", ".pdf", path => PdfReport.Write(Report.Build(t, true), path));
    void ExportCalendar(Trip t) => Export(t, "Takvim dosyası|*.ics", ".ics", path => File.WriteAllText(path, Ics.Build(t)));

    void Export(Trip t, string filter, string ext, Action<string> write)
    {
        var name = string.Concat($"{t.Request.Destination.Name} {t.Request.Start:yyyy-MM-dd}".Split(Path.GetInvalidFileNameChars()));
        using var dlg = new SaveFileDialog { Filter = filter, FileName = name + ext };
        if (dlg.ShowDialog(this) != DialogResult.OK) return;
        try { write(dlg.FileName); Tell("Dosya hazır:\n" + dlg.FileName); }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException) { Tell("Dosya yazılamadı.\n\n" + e.Message); }
    }

    void Tell(string text) => XtraMessageBox.Show(this, text, "Akıllı Seyahat", MessageBoxButtons.OK, MessageBoxIcon.Information);
    bool Ask(string text) => XtraMessageBox.Show(this, text, "Akıllı Seyahat", MessageBoxButtons.YesNo, MessageBoxIcon.Question) == DialogResult.Yes;

    protected override void Dispose(bool disposing)
    {
        if (disposing) { _redraw.Dispose(); _http.Dispose(); }
        base.Dispose(disposing);
    }
}
