using System.Diagnostics;
using DevExpress.XtraEditors;
using DevExpress.XtraMap;
using SmartTravel.Data;
using SmartTravel.Entities;

namespace SmartTravel.UI;

sealed class MapPage : XtraUserControl
{
    static readonly Color[] DayColors = new[] { "#E4633F", "#0F766E", "#5B6BA8", "#C49A2B", "#8A6FA8", "#3E8CA8", "#C4587A" }.Select(ColorTranslator.FromHtml).ToArray();
    readonly MapControl _map = new() { Dock = DockStyle.Fill, BackColor = Color.FromArgb(232, 238, 236) };
    readonly MapItemStorage _pins = new();
    readonly ComboBoxEdit _day = new() { Width = 270 };
    readonly HyperlinkLabelControl _credit = new() { Dock = DockStyle.Bottom, Padding = new Padding(8) };
    readonly LabelControl _problem = new() { Dock = DockStyle.Top, AutoSizeMode = LabelAutoSizeMode.Vertical, Padding = new Padding(20, 10, 20, 10), Visible = false };
    readonly ApiClient _http;
    ImageLayer? _tiles;
    MapSource _source = MapSource.Osm;
    Trip? _trip;

    public MapPage(ApiClient http)
    {
        _http = http;
        Dock = DockStyle.Fill;
        _map.Layers.Add(new VectorItemsLayer { Data = _pins, ToolTipPattern = "{Ad}" });
        _map.NavigationPanelOptions.Visible = false;
        _day.Properties.TextEditStyle = DevExpress.XtraEditors.Controls.TextEditStyles.DisableTextEditor;
        _day.SelectedIndexChanged += (_, _) => Draw();
        var route = new SimpleButton { Text = "Rotayı Google Haritalar'da aç", AutoSize = true, Padding = new Padding(8, 0, 8, 0) };
        route.Click += (_, _) => Browser.Open(Links.Route(Items().Select(i => (i.Lat, i.Lon)).ToList()));
        var source = new SimpleButton { Text = "Harita kaynağı", AutoSize = true, Padding = new Padding(8, 0, 8, 0) };
        source.Click += async (_, _) => await AskKeyAsync();
        var bar = new FlowLayoutPanel { Dock = DockStyle.Top, AutoSize = true, Padding = new Padding(20, 14, 20, 10), BackColor = Theme.Page };
        bar.Controls.AddRange([_day, route, source]);
        _problem.Appearance.BackColor = Color.FromArgb(255, 241, 234);
        _credit.Click += (_, _) => Browser.Open(_source.CreditUrl);
        Controls.Add(_map);
        Controls.Add(_problem);
        Controls.Add(bar);
        Controls.Add(_credit);
    }

    /// <summary>Kaynağı bir parçayla dener. Sunucu geri çevirirse uyarı resimleri yerine sade zeminde rota gösterilir.</summary>
    async Task LoadTilesAsync(Trip trip)
    {
        var key = MapSource.LoadKey();
        var source = key == "" ? MapSource.Osm : MapSource.MapTiler(key);
        if (_tiles is not null && _source == source) return;
        RemoveTiles();
        _source = source;
        var d = trip.Request.Destination;
        var status = await _http.StatusAsync(source.TileUrl(d.Lat, d.Lon, 13));
        if (IsDisposed || _source != source || _tiles is not null) return;
        _problem.Visible = status != 200;
        if (status != 200)
        {
            _problem.Text = status == 0
                ? "Harita görüntüsü indirilemedi, internet bağlantınızı kontrol edin. Duraklar ve rota aşağıda."
                : source == MapSource.Osm
                    ? $"OpenStreetMap harita görüntüsünü vermedi (kod {status}). Duraklar ve rota aşağıda. Harita kaynağı düğmesinden ücretsiz bir MapTiler anahtarı girebilirsiniz."
                    : $"MapTiler harita görüntüsünü vermedi (kod {status}). Harita kaynağı düğmesinden anahtarınızı kontrol edin.";
            return;
        }
        var provider = new OpenStreetMapDataProvider { Subdomains = [], TileUriTemplate = source.Template };
        // OpenStreetMap kuralı: parçaları en az 7 gün sakla, kendini kendi adınla tanıt, masaüstü uygulamasında Referer gönderme.
        // DevExpress kendiliğinden "openstreetmap.org" Referer'ı ekler; engellenmenin bilinen nedeni budur.
        provider.WebRequest += (_, e) => { e.UserAgent = ApiClient.UserAgent; e.Referer = null; };
        provider.CacheOptions.DiskFolder = Path.Combine(ApiClient.DataFolder, "harita2-" + source.Name);
        provider.CacheOptions.DiskExpireTime = TimeSpan.FromDays(7);
        provider.CacheOptions.DiskLimit = 200;
        _tiles = new ImageLayer { DataProvider = provider };
        _map.Layers.Insert(0, _tiles);
        _credit.Text = source.Credit;
    }

    void RemoveTiles()
    {
        if (_tiles is null) return;
        _map.Layers.Remove(_tiles);
        _tiles.Dispose();
        _tiles = null;
        _credit.Text = "";
    }

    async Task AskKeyAsync()
    {
        var old = MapSource.LoadKey();
        var key = XtraInputBox.Show(FindForm(), "MapTiler anahtarı (maptiler.com, ücretsiz hesap). Boş bırakırsanız OpenStreetMap kullanılır.", "Harita kaynağı", old);
        if (key is null || _trip is null) return;
        MapSource.SaveKey(key);
        RemoveTiles();
        await LoadTilesAsync(_trip);
    }

    public async void Show(Trip t)
    {
        _trip = t;
        _day.Properties.Items.Clear();
        _day.Properties.Items.Add("Bütün günler");
        foreach (var d in t.Plan.Select(p => p.DayLabel).Distinct()) _day.Properties.Items.Add(d);
        _day.SelectedIndex = -1;
        _day.SelectedIndex = 0;
        await LoadTilesAsync(t);
    }

    List<PlanItem> Items() => _trip is null ? [] : _trip.Plan.Where(p => p.PlaceId != "" && (_day.SelectedIndex <= 0 || p.Day == _day.SelectedIndex)).ToList();

    void Draw()
    {
        _pins.Items.Clear();
        var items = Items();
        foreach (var day in items.GroupBy(i => i.Day))
        {
            var color = DayColors[(day.Key - 1) % DayColors.Length];
            var line = new MapPolyline { Stroke = color, StrokeWidth = 3 };
            foreach (var i in day) line.Points.Add(new GeoPoint(i.Lat, i.Lon));
            _pins.Items.Add(line);
            var n = 0;
            foreach (var i in day)
            {
                var dot = new MapBubble { Location = new GeoPoint(i.Lat, i.Lon), Size = 30, Fill = color, Stroke = Color.White, StrokeWidth = 2 };
                dot.Attributes.Add(new MapItemAttribute { Name = "Ad", Type = typeof(string), Value = $"{i.Day}. gün {i.Start:HH\\:mm} {i.Title}" });
                _pins.Items.Add(dot);
                _pins.Items.Add(new MapCallout { Location = new GeoPoint(i.Lat, i.Lon), Text = $"{++n}. {i.Title}", Visible = _day.SelectedIndex > 0 });
            }
        }
        if (_trip is null) return;
        if (items.Count > 1)
        {
            const double pad = 0.006;
            _map.ZoomToRegion(new GeoPoint(items.Max(i => i.Lat) + pad, items.Min(i => i.Lon) - pad), new GeoPoint(items.Min(i => i.Lat) - pad, items.Max(i => i.Lon) + pad), 0.1);
        }
        else { _map.CenterPoint = new GeoPoint(_trip.Request.Destination.Lat, _trip.Request.Destination.Lon); _map.ZoomLevel = 13; }
    }
}

static class Browser
{
    public static void Open(string url)
    {
        if (!Uri.TryCreate(url, UriKind.Absolute, out var u) || u.Scheme != "https") return;
        try { Process.Start(new ProcessStartInfo(u.AbsoluteUri) { UseShellExecute = true }); }
        catch (System.ComponentModel.Win32Exception) { }
    }
}
