using System.Drawing.Printing;
using SmartTravel.Services;
using DevExpress.XtraPrinting;

namespace SmartTravel.UI;

/// <summary>Rapor parçalarını DevExpress baskı altyapısıyla A4 PDF'e çizer.</summary>
static class PdfReport
{
    static readonly Color Accent = Color.FromArgb(11, 92, 90), Line = Color.FromArgb(203, 213, 213);

    public static void Write(List<Block> blocks, string path)
    {
        using var ps = new PrintingSystem();
        using var link = new Link(ps)
        {
            PaperKind = DevExpress.Drawing.Printing.DXPaperKind.A4, Margins = new Margins(60, 60, 60, 60)
        };
        link.CreateDetailArea += (_, e) => Draw(e.Graph, blocks);
        link.CreateDocument();
        ps.ExportToPdf(path);
    }

    static void Draw(BrickGraphics g, List<Block> blocks)
    {
        using Font body = new("Segoe UI", 9.5f), bold = new("Segoe UI", 9.5f, FontStyle.Bold), title = new("Segoe UI", 20, FontStyle.Bold),
            heading = new("Segoe UI", 13, FontStyle.Bold), small = new("Segoe UI", 7.5f);
        var width = g.ClientPageSize.Width;
        var wrap = new BrickStringFormat(DevExpress.Drawing.DXStringAlignment.Near, DevExpress.Drawing.DXStringAlignment.Near);
        float y = 0;
        g.StringFormat = wrap;

        foreach (var b in blocks)
        {
            if (b.Kind == BlockKind.Table) { Table(b); continue; }
            var (font, color, before, after) = b.Kind switch
            {
                BlockKind.Title => (title, Accent, 0f, 6f),
                BlockKind.Heading => (heading, Accent, 14f, 4f),
                BlockKind.Warning => (body, Color.FromArgb(163, 58, 0), 2f, 5f),
                BlockKind.Small => (small, Color.Gray, 12f, 0f),
                _ => (b.Text == "" ? bold : body, Color.Black, 0f, 5f)
            };
            y += before;
            Text(b.Bold == "" ? b.Text : b.Text == "" ? b.Bold : $"{b.Bold} {b.Text}" + (b.Url == "" ? "" : " " + b.Url), font, color, 0, width);
            y += after;
        }

        void Text(string s, Font font, Color color, float x, float w)
        {
            var h = Height(s, font, w);
            g.Font = font;
            g.BackColor = Color.Transparent;
            g.DrawString(s, color, new RectangleF(x, y, w, h), BorderSide.None);
            y += h;
        }

        float Height(string s, Font font, float w)
        {
            g.Font = font;
            return (float)Math.Ceiling(g.MeasureString(s == "" ? " " : s, (int)w - 2, wrap.Value).Height) + 2;
        }

        void Table(Block b)
        {
            var widths = b.Widths!.Select(p => width * p / 100f).ToArray();
            Row(b.Head!, bold, Color.FromArgb(227, 240, 239));
            foreach (var row in b.Rows!) Row(row, body, Color.White);
            y += 10;

            void Row(string[] cells, Font font, Color back)
            {
                var h = cells.Select((c, i) => Height(c, font, widths[i] - 10)).Max() + 6;
                float x = 0;
                for (var i = 0; i < cells.Length; i++)
                {
                    g.Font = font;
                    g.BackColor = back;
                    g.BorderColor = Line;
                    var brick = g.DrawString(cells[i], Color.Black, new RectangleF(x, y, widths[i], h), BorderSide.All);
                    brick.Padding = new PaddingInfo(4, 4, 3, 2);
                    x += widths[i];
                }
                y += h;
            }
        }
    }
}
