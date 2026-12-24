using System.Text.RegularExpressions;
using DevExpress.Utils.Html;
using DevExpress.XtraEditors;

namespace SmartTravel.UI;

/// <summary>HTML ve CSS ile çizilen sayfa. id="eylem:değer" verilen öğelere tıklanınca Action olayı gelir.</summary>
sealed class HtmlPage : XtraUserControl
{
    readonly HtmlContentControl _html = new() { Dock = DockStyle.Fill, AutoScroll = true };
    DevExpress.XtraEditors.VScrollBar? Bar => _html.Controls.OfType<DevExpress.XtraEditors.VScrollBar>().FirstOrDefault();
    string[] _ids = [];
    public event Action<string, string>? Action;

    public HtmlPage(Color back)
    {
        BackColor = _html.BackColor = back;
        Dock = DockStyle.Fill;
        _html.HtmlImages = Theme.Icons;
        _html.HtmlTemplate.Styles = Theme.Css;
        _html.DataContext = new Context();
        _html.CustomFieldValue += (_, e) => { if (PhotoCache.Get(e.PropertyName) is { } img) e.Value = img; };
        _html.ElementMouseClick += Click;
        Controls.Add(_html);
    }

    new void Click(object? sender, DxHtmlElementMouseEventArgs e)
    {
        if (e.Button != MouseButtons.Left) return;
        // Yazıya ya da simgeye basılınca eylem onu saran karttadır; içteki öğe sonra yazıldığı için son eşleşme en yakın olandır.
        if (_ids.LastOrDefault(x => e.ElementId == x || e.ParentHasId(x)) is not { } id) return;
        e.CancelBubble = true;
        var parts = id.Split(':', 2);
        // Tıklama işlenirken sayfa yeniden çizilmesin.
        BeginInvoke(() => Action?.Invoke(parts[0], parts[1]));
    }

    public void Show(string html, bool keepScroll)
    {
        var at = Bar?.Value ?? 0;
        _ids = [.. Regex.Matches(html, "id='([a-z]+:[^']*)'").Select(m => m.Groups[1].Value)];
        _html.HtmlTemplate.Template = html;
        if (Bar is { } bar) bar.Value = keepScroll ? at : 0;
    }

    sealed class Context;
}
