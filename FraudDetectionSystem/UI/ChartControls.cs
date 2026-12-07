using System.Drawing.Drawing2D;

namespace FraudDetectionSystem.UI;

public sealed record ChartSlice(string Label, double Value, Color Color);

/// <summary>
/// </summary>
public class DonutChartControl : Control
{
    private List<ChartSlice> _slices = new();
    private string _title = string.Empty;
    private string _centerLabel = string.Empty;

    public DonutChartControl()
    {
        SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.UserPaint |
                 ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
        BackColor = Color.White;
    }

    public void SetData(string title, string centerLabel, IEnumerable<ChartSlice> slices)
    {
        _title = title;
        _centerLabel = centerLabel;
        _slices = slices.Where(s => s.Value > 0).ToList();
        Invalidate();
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        base.OnPaint(e);
        Graphics g = e.Graphics;
        g.SmoothingMode = SmoothingMode.AntiAlias;
        g.TextRenderingHint = System.Drawing.Text.TextRenderingHint.ClearTypeGridFit;

        using var borderPen = new Pen(ThemeColors.CardBorder, 1);
        g.DrawRectangle(borderPen, 0, 0, Width - 1, Height - 1);

        using var titleBrush = new SolidBrush(ThemeColors.TextPrimary);
        g.DrawString(_title, ThemeColors.FontSection, titleBrush, 14, 12);

        double total = _slices.Sum(s => s.Value);
        if (total <= 0)
        {
            using var mutedBrush = new SolidBrush(ThemeColors.TextMuted);
            var sf = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center };
            g.DrawString("No transaction data available yet.", ThemeColors.FontBody, mutedBrush,
                new RectangleF(12, 42, Width - 24, Height - 54), sf);
            return;
        }

        int topOffset = 46;
        int availHeight = Math.Max(100, Height - topOffset - 16);
        int diameter = Math.Max(80, Math.Min(Width / 2 - 20, availHeight - 10));
        var ringRect = new Rectangle(20, topOffset + (availHeight - diameter) / 2, diameter, diameter);

        float startAngle = -90f;
        foreach (ChartSlice slice in _slices)
        {
            float sweep = (float)(slice.Value / total * 360.0);
            using var brush = new SolidBrush(slice.Color);
            g.FillPie(brush, ringRect, startAngle, sweep);
            startAngle += sweep;
        }

        int innerDiameter = (int)(diameter * 0.56);
        int innerOffset = (diameter - innerDiameter) / 2;
        var innerRect = new Rectangle(ringRect.X + innerOffset, ringRect.Y + innerOffset, innerDiameter, innerDiameter);
        using (var innerBrush = new SolidBrush(BackColor))
        {
            g.FillEllipse(innerBrush, innerRect);
        }

        using (var centerSf = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center })
        {
            g.DrawString(_centerLabel, ThemeColors.FontBodyBold, titleBrush, innerRect, centerSf);
        }

        
        int legendX = ringRect.Right + 22;
        int legendY = ringRect.Y + 6;
        using var secondaryBrush = new SolidBrush(ThemeColors.TextSecondary);

        foreach (ChartSlice slice in _slices)
        {
            if (legendY + 24 > Height - 8) break;
            using var swatch = new SolidBrush(slice.Color);
            g.FillRectangle(swatch, legendX, legendY + 4, 12, 12);

            double pct = slice.Value / total * 100.0;
            string line = $"{slice.Label}: {slice.Value:N0} ({pct:F1}%)";
            g.DrawString(line, ThemeColors.FontBody, titleBrush, legendX + 18, legendY);
            legendY += 26;
        }
    }
}

/// <summary>
/// </summary>
public class BarChartControl : Control
{
    private List<ChartSlice> _bars = new();
    private string _title = string.Empty;
    private bool _isPercentageScale;

    public BarChartControl()
    {
        SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.UserPaint |
                 ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
        BackColor = Color.White;
    }

    public void SetData(string title, IEnumerable<ChartSlice> bars, bool isPercentageScale = false)
    {
        _title = title;
        _bars = bars.ToList();
        _isPercentageScale = isPercentageScale;
        Invalidate();
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        base.OnPaint(e);
        Graphics g = e.Graphics;
        g.SmoothingMode = SmoothingMode.AntiAlias;
        g.TextRenderingHint = System.Drawing.Text.TextRenderingHint.ClearTypeGridFit;

        using var borderPen = new Pen(ThemeColors.CardBorder, 1);
        g.DrawRectangle(borderPen, 0, 0, Width - 1, Height - 1);

        using var titleBrush = new SolidBrush(ThemeColors.TextPrimary);
        using var mutedBrush = new SolidBrush(ThemeColors.TextSecondary);
        g.DrawString(_title, ThemeColors.FontSection, titleBrush, 14, 12);

        if (_bars.Count == 0)
        {
            var sf = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center };
            g.DrawString("No chart data available yet.", ThemeColors.FontBody, mutedBrush,
                new RectangleF(12, 42, Width - 24, Height - 54), sf);
            return;
        }

        int leftMargin = 48;
        int rightMargin = 20;
        int topMargin = 50;
        int bottomMargin = 38;

        int plotW = Math.Max(60, Width - leftMargin - rightMargin);
        int plotH = Math.Max(50, Height - topMargin - bottomMargin);

        double maxVal = _isPercentageScale
            ? 100.0
            : Math.Max(1.0, _bars.Max(b => b.Value) * 1.15);

        using var gridPen = new Pen(Color.FromArgb(236, 240, 246), 1);
        for (int i = 0; i <= 4; i++)
        {
            int y = topMargin + plotH - (int)(plotH * i / 4.0);
            g.DrawLine(gridPen, leftMargin, y, leftMargin + plotW, y);
            double tickVal = maxVal * i / 4.0;
            string tickText = _isPercentageScale ? $"{tickVal:F0}%" : $"{tickVal:F0}";
            g.DrawString(tickText, ThemeColors.FontSmall, mutedBrush, 6, y - 7);
        }

        int count = _bars.Count;
        float slotW = (float)plotW / count;
        int barW = Math.Clamp((int)(slotW * 0.52f), 14, 56);

        var labelSf = new StringFormat { Alignment = StringAlignment.Center };
        for (int i = 0; i < count; i++)
        {
            ChartSlice bar = _bars[i];
            int centerX = leftMargin + (int)(slotW * (i + 0.5f));
            int barX = centerX - barW / 2;
            double ratio = Math.Clamp(bar.Value / maxVal, 0.0, 1.0);
            int barH = (int)(plotH * ratio);
            int barY = topMargin + plotH - barH;

            using var barBrush = new SolidBrush(bar.Color);
            if (barH > 0)
            {
                g.FillRectangle(barBrush, barX, barY, barW, barH);
            }

            string valLabel = _isPercentageScale ? $"{bar.Value:F1}%" : $"{bar.Value:N0}";
            g.DrawString(valLabel, ThemeColors.FontSmall, titleBrush,
                new RectangleF(centerX - slotW / 2, Math.Max(topMargin - 16, barY - 18), slotW, 16), labelSf);

            g.DrawString(bar.Label, ThemeColors.FontSmall, mutedBrush,
                new RectangleF(centerX - slotW / 2, topMargin + plotH + 6, slotW, 24), labelSf);
        }
    }
}
