using UglyToad.PdfPig.Content;
using UglyToad.PdfPig.Core;

namespace Modules.Tender.Reading;

internal readonly record struct Cell(double Left, double Right, double Bottom, double Top)
{
    public double CenterX => (Left + Right) / 2;
    public double CenterY => (Top + Bottom) / 2;
}

/// <summary>Sayfaya çizilmiş yatay ve dikey çizgiler. Bir noktanın hücresi, dört yönde ona en yakın çizgilerdir.</summary>
internal sealed class PageGrid
{
    private const double Tolerance = 1.5;

    private readonly record struct Rule(double At, double From, double To);

    private List<Rule> _vertical = [];
    private List<Rule> _horizontal = [];
    private readonly double _width;
    private readonly double _height;

    public PageGrid(Page page)
    {
        (_width, _height) = (page.Width, page.Height);
        foreach (var path in page.Paths.Where(p => p.IsStroked || p.IsFilled)) // kırpma alanları görünmez
        foreach (var subpath in path)
        {
            if (path.IsStroked)
                foreach (var line in subpath.Commands.OfType<PdfSubpath.Line>())
                    Add(line.From.X, line.From.Y, line.To.X, line.To.Y);
            // Dolgu olarak çizilen ince dikdörtgen de çizgidir; geniş dolgu (zemin rengi) değildir.
            else if (subpath.GetBoundingRectangle() is { } r)
                if (r.Width < r.Height) Add((r.Left + r.Right) / 2, r.Bottom, (r.Left + r.Right) / 2, r.Top, r.Width);
                else Add(r.Left, (r.Bottom + r.Top) / 2, r.Right, (r.Bottom + r.Top) / 2, r.Height);
        }
        _horizontal = Merge(_horizontal);
        _vertical = Merge(_vertical);
    }

    public Cell CellAt(double x, double y)
    {
        double left = 0, right = _width, bottom = 0, top = _height;
        foreach (var v in _vertical)
        {
            if (y < v.From - Tolerance || y > v.To + Tolerance) continue;
            if (v.At <= x) left = Math.Max(left, v.At); else right = Math.Min(right, v.At);
        }
        foreach (var h in _horizontal)
        {
            if (x < h.From - Tolerance || x > h.To + Tolerance) continue;
            // Hücreyi baştan başa geçmeyen çizgi (alt çizgi, kelime vurgusu) hücre sınırı değildir.
            // Dış kenarı çizilmemiş tabloda yalnız çizilmiş kenara bakılır.
            if ((left > 0 || right == _width) && h.From > left + 4 || (right < _width || left == 0) && h.To < right - 4) continue;
            if (h.At <= y) bottom = Math.Max(bottom, h.At); else top = Math.Min(top, h.At);
        }
        return new(left, right, bottom, top);
    }

    /// <summary>Aynı doğrultudaki parçalar tek çizgidir; tablo kenarları hücre hücre çizilir.</summary>
    private static List<Rule> Merge(List<Rule> rules)
    {
        var merged = new List<Rule>();
        foreach (var group in rules.GroupBy(r => Math.Round(r.At)))
        {
            Rule? open = null;
            foreach (var rule in group.OrderBy(r => r.From))
            {
                if (open is { } o && rule.From <= o.To + Tolerance) open = o with { To = Math.Max(o.To, rule.To) };
                else { if (open is { } done) merged.Add(done); open = rule; }
            }
            if (open is { } last) merged.Add(last);
        }
        return merged.Where(r => r.To - r.From >= 5).ToList();
    }

    private void Add(double x1, double y1, double x2, double y2, double thickness = 0)
    {
        if (thickness > 3) return;
        var (width, height) = (Math.Abs(x1 - x2), Math.Abs(y1 - y2));
        // Kısa parçalar da alınır: kalın kenarlıklar köşelerde birkaç parçadan oluşur ve sonradan birleştirilir.
        if (width < Tolerance && height > 0) _vertical.Add(new((x1 + x2) / 2, Math.Min(y1, y2), Math.Max(y1, y2)));
        else if (height < Tolerance && width > 0) _horizontal.Add(new((y1 + y2) / 2, Math.Min(x1, x2), Math.Max(x1, x2)));
    }
}
