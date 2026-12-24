using SmartTravel.Data;
using SmartTravel.Entities;
using DevExpress.XtraEditors;
using DevExpress.XtraEditors.Controls;

namespace SmartTravel.UI;

/// <summary>Soldaki form: nereye, ne zaman, kim, nasıl.</summary>
sealed class RequestPanel : XtraUserControl
{
    readonly TravelApi _data;
    readonly ComboBoxEdit _where = new();
    readonly TextEdit _from = new();
    readonly SimpleButton _find = new() { Text = "Ara" };
    readonly ComboBoxEdit _matches = new();
    readonly DateEdit _start = new();
    readonly SpinEdit _days = Spin(1, 30, 3), _adults = Spin(1, 20, 1), _children = Spin(0, 10, 0), _budget = Spin(0, 100_000_000, 0);
    readonly ComboBoxEdit _transport = Combo("Uçak", "Araba", "Otobüs", "Tren"), _tempo = Combo("Sakin", "Normal", "Yoğun"),
        _level = Combo("Ekonomik", "Orta", "Konforlu"), _radius = Combo("3 km", "8 km", "15 km", "25 km");
    readonly CheckedListBoxControl _interests = new() { CheckOnClick = true, MultiColumn = true };
    static readonly int[] Radii = [3, 8, 15, 25];
    string _searched = "";

    public SimpleButton Create { get; } = new() { Text = "Planımı hazırla" };

    public RequestPanel(TravelApi data)
    {
        _data = data;
        AutoScroll = true;
        Padding = new Padding(14, 10, 14, 10);
        BackColor = Color.White;
        _where.Properties.Items.AddRange(Guide.Cities.Select(c => c.Destination.Name).Order(StringComparer.CurrentCulture).ToArray());
        _where.Properties.AutoComplete = true;
        _where.Properties.NullValuePrompt = "Örn. Roma, İzmir, Kapadokya";
        _from.Properties.NullValuePrompt = "İsteğe bağlı, örn. Ankara";
        _matches.Properties.TextEditStyle = TextEditStyles.DisableTextEditor;
        _matches.Properties.NullValuePrompt = "Önce yer adını yazıp arayın";
        _start.Properties.MinDate = DateTime.Today;
        _start.DateTime = DateTime.Today.AddDays(7);
        _budget.Properties.DisplayFormat.FormatType = DevExpress.Utils.FormatType.Numeric;
        _budget.Properties.DisplayFormat.FormatString = "#,0 TL";
        _budget.Properties.Increment = 1000;
        (_transport.SelectedIndex, _tempo.SelectedIndex, _level.SelectedIndex, _radius.SelectedIndex) = (0, 1, 1, 1);
        foreach (var (v, t) in new[] { (Interest.Tarih, "Tarih"), (Interest.Muze, "Müze ve sanat"), (Interest.Doga, "Doğa"), (Interest.Deniz, "Deniz"),
                     (Interest.Alisveris, "Alışveriş"), (Interest.Eglence, "Eğlence"), (Interest.Fotograf, "Fotoğraf") })
            _interests.Items.Add(v, t);

        var table = new TableLayoutPanel { Dock = DockStyle.Top, AutoSize = true, ColumnCount = 2 };
        table.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50));
        table.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50));
        Create.Height = 46;
        Create.Appearance.Font = new Font("Segoe UI", 11, FontStyle.Bold);
        Create.Appearance.BackColor = Theme.Accent;
        Create.Appearance.ForeColor = Color.White;

        var search = new TableLayoutPanel { Dock = DockStyle.Fill, AutoSize = true, ColumnCount = 2, Margin = Padding.Empty };
        search.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        search.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
        _where.Dock = DockStyle.Fill;
        _find.Size = new Size(64, 30);
        search.Controls.Add(_where, 0, 0);
        search.Controls.Add(_find, 1, 0);

        Wide("Nereye gidiyorsunuz?", search);
        Wide("Bulunan yer", _matches);
        Wide("Nereden", _from);
        Pair("Gidiş tarihi", _start, "Kaç gün", _days);
        Pair("Yetişkin", _adults, "Çocuk", _children);
        Pair("Ulaşım", _transport, "Tempo", _tempo);
        Pair("Harcama düzeyi", _level, "Arama yarıçapı", _radius);
        Wide("Toplam bütçe", _budget);
        _interests.SizeChanged += (_, _) => FitInterests();
        _interests.HandleCreated += (_, _) => FitInterests();
        Wide("İlgi alanları", _interests);
        var row = table.RowCount++;
        Create.Dock = DockStyle.Top;
        Create.Margin = new Padding(3, 12, 3, 3);
        table.Controls.Add(Create, 0, row);
        table.SetColumnSpan(Create, 2);
        Controls.Add(table);

        _find.Click += async (_, _) => await SearchAsync();
        _where.KeyDown += async (_, e) => { if (e.KeyCode == Keys.Enter) { e.SuppressKeyPress = true; await SearchAsync(); } };

        void Wide(string label, Control c)
        {
            AddLabel(label, 0, table.RowCount++, 2);
            c.Dock = DockStyle.Fill;
            table.Controls.Add(c, 0, table.RowCount);
            table.SetColumnSpan(c, 2);
            table.RowCount++;
        }
        void Pair(string l1, Control c1, string l2, Control c2)
        {
            AddLabel(l1, 0, table.RowCount, 1);
            AddLabel(l2, 1, table.RowCount++, 1);
            c1.Dock = c2.Dock = DockStyle.Fill;
            table.Controls.Add(c1, 0, table.RowCount);
            table.Controls.Add(c2, 1, table.RowCount++);
        }
        void AddLabel(string text, int col, int row, int span)
        {
            var l = new LabelControl { Text = text, Margin = new Padding(4, 8, 3, 2) };
            table.Controls.Add(l, col, row);
            table.SetColumnSpan(l, span);
        }
    }

    /// <summary>İlgi alanlarını iki sütuna sığdırır. Yazı boyu ekran ölçeğine göre değiştiği için ölçü sabit verilmez.</summary>
    void FitInterests()
    {
        if (!_interests.IsHandleCreated || _interests.ClientSize.Width < 50) return;
        var rows = (_interests.ItemCount + 1) / 2;
        _interests.ColumnWidth = (_interests.ClientSize.Width - 12) / 2;
        _interests.Height = rows * _interests.GetItemRectangle(0).Height + 14;
    }

    /// <summary>Ana sayfadaki bir şehir kartına basılınca formu doldurur.</summary>
    public void Pick(Destination d)
    {
        _where.Text = _searched = d.Name;
        _matches.Properties.Items.Clear();
        _matches.Properties.Items.Add(d);
        _matches.SelectedIndex = 0;
    }

    static SpinEdit Spin(int min, int max, int value)
    {
        var s = new SpinEdit();
        s.Properties.IsFloatValue = false;
        s.Properties.MinValue = min;
        s.Properties.MaxValue = max;
        s.EditValue = (decimal)value;
        return s;
    }

    static ComboBoxEdit Combo(params string[] items)
    {
        var c = new ComboBoxEdit();
        c.Properties.TextEditStyle = TextEditStyles.DisableTextEditor;
        c.Properties.Items.AddRange(items);
        return c;
    }

    /// <summary>Yeri arar; bulunan ilk sonucu seçer. Aynı adlı şehirler için listeden değiştirilebilir.</summary>
    async Task<bool> SearchAsync()
    {
        var text = _where.Text.Trim();
        if (text.Length < 2) { Warn("Gideceğiniz yerin adını yazın."); return false; }
        _find.Enabled = false;
        try
        {
            var found = await _data.SearchAsync(text);
            _matches.Properties.Items.Clear();
            _matches.Properties.Items.AddRange(found);
            _matches.SelectedIndex = found.Count > 0 ? 0 : -1;
            _searched = text;
            if (found.Count == 0) Warn($"“{text}” bulunamadı. En yakın şehir veya ilçe adıyla deneyin.");
            return found.Count > 0;
        }
        catch (Exception e) when (e is HttpRequestException or System.Text.Json.JsonException)
        {
            Warn("Yer araması yapılamadı. İnternet bağlantınızı kontrol edin.\n\n" + e.Message);
            return false;
        }
        finally { _find.Enabled = true; }
    }

    public async Task<TripRequest?> GetRequestAsync()
    {
        if (_matches.SelectedItem is not Destination || _where.Text.Trim() != _searched)
            if (!await SearchAsync()) return null;
        if (_matches.SelectedItem is not Destination d) return null;

        Destination? origin = null;
        if (_from.Text.Trim().Length > 1)
        {
            try { origin = (await _data.SearchAsync(_from.Text)).FirstOrDefault(); }
            catch (Exception e) when (e is HttpRequestException or System.Text.Json.JsonException) { }
            if (origin is null) { Warn($"Kalkış yeri “{_from.Text.Trim()}” bulunamadı. Düzeltin veya boş bırakın."); return null; }
        }
        var interests = _interests.CheckedItems.Cast<CheckedListBoxItem>().Aggregate(Interest.Yok, (a, i) => a | (Interest)i.Value);
        return new TripRequest
        {
            Destination = d, Origin = origin, Start = DateOnly.FromDateTime(_start.DateTime), Days = (int)_days.Value,
            Adults = (int)_adults.Value, Children = (int)_children.Value, TotalBudget = _budget.Value,
            Transport = (Transport)_transport.SelectedIndex, Tempo = (Tempo)_tempo.SelectedIndex,
            BudgetLevel = (BudgetLevel)_level.SelectedIndex, RadiusKm = Radii[_radius.SelectedIndex], Interests = interests
        };
    }

    void Warn(string text) => XtraMessageBox.Show(FindForm(), text, "Akıllı Seyahat", MessageBoxButtons.OK, MessageBoxIcon.Information);
}
