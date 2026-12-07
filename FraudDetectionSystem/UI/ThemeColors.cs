namespace FraudDetectionSystem.UI;

/// <summary>
/// </summary>
public static class ThemeColors
{
    public static readonly Color SidebarNavy = Color.FromArgb(15, 30, 54);
    public static readonly Color SidebarNavyHover = Color.FromArgb(26, 48, 84);
    public static readonly Color SidebarNavyActive = Color.FromArgb(37, 72, 128);
    public static readonly Color HeaderNavy = Color.FromArgb(20, 40, 72);
    public static readonly Color AccentBlue = Color.FromArgb(37, 99, 235);
    public static readonly Color AccentBlueHover = Color.FromArgb(29, 78, 216);

    public static readonly Color ContentBackground = Color.FromArgb(244, 246, 249);
    public static readonly Color CardBackground = Color.White;
    public static readonly Color CardBorder = Color.FromArgb(222, 228, 236);
    public static readonly Color TableAlternateRow = Color.FromArgb(248, 250, 252);

    public static readonly Color TextPrimary = Color.FromArgb(20, 32, 51);
    public static readonly Color TextSecondary = Color.FromArgb(95, 110, 130);
    public static readonly Color TextMuted = Color.FromArgb(135, 148, 166);

    public static readonly Color LowRiskGreen = Color.FromArgb(22, 163, 74);
    public static readonly Color LowRiskBg = Color.FromArgb(220, 252, 231);

    public static readonly Color MediumRiskAmber = Color.FromArgb(217, 119, 6);
    public static readonly Color MediumRiskBg = Color.FromArgb(254, 243, 199);

    public static readonly Color HighRiskRed = Color.FromArgb(220, 38, 38);
    public static readonly Color HighRiskBg = Color.FromArgb(254, 226, 226);

    public static readonly Color DemoBannerBg = Color.FromArgb(255, 247, 237);
    public static readonly Color DemoBannerBorder = Color.FromArgb(251, 146, 60);
    public static readonly Color DemoBannerText = Color.FromArgb(154, 52, 18);

    public static readonly Font FontTitle = new("Segoe UI", 16f, FontStyle.Bold);
    public static readonly Font FontSection = new("Segoe UI", 11.5f, FontStyle.Bold);
    public static readonly Font FontBody = new("Segoe UI", 9.5f, FontStyle.Regular);
    public static readonly Font FontBodyBold = new("Segoe UI", 9.5f, FontStyle.Bold);
    public static readonly Font FontSmall = new("Segoe UI", 8.5f, FontStyle.Regular);
    public static readonly Font FontKpiValue = new("Segoe UI", 22f, FontStyle.Bold);

    public static Color GetRiskColor(string riskLevel) => riskLevel.ToUpperInvariant() switch
    {
        "HIGH" => HighRiskRed,
        "MEDIUM" => MediumRiskAmber,
        _ => LowRiskGreen
    };

    public static Color GetRiskBackground(string riskLevel) => riskLevel.ToUpperInvariant() switch
    {
        "HIGH" => HighRiskBg,
        "MEDIUM" => MediumRiskBg,
        _ => LowRiskBg
    };

    public static Panel CreateCard(Padding? padding = null)
    {
        var panel = new Panel
        {
            BackColor = CardBackground,
            Padding = padding ?? new Padding(16),
            Margin = new Padding(6)
        };
        panel.Paint += (_, e) =>
        {
            using var pen = new Pen(CardBorder, 1);
            e.Graphics.DrawRectangle(pen, 0, 0, panel.Width - 1, panel.Height - 1);
        };
        return panel;
    }

    public static Button CreatePrimaryButton(string text, int width = 180, int height = 38)
    {
        var btn = new Button
        {
            Text = text,
            Size = new Size(width, height),
            BackColor = AccentBlue,
            ForeColor = Color.White,
            FlatStyle = FlatStyle.Flat,
            Font = FontBodyBold,
            Cursor = Cursors.Hand
        };
        btn.FlatAppearance.BorderSize = 0;
        btn.FlatAppearance.MouseOverBackColor = AccentBlueHover;
        return btn;
    }

    public static Button CreateSecondaryButton(string text, int width = 150, int height = 34)
    {
        var btn = new Button
        {
            Text = text,
            Size = new Size(width, height),
            BackColor = Color.White,
            ForeColor = TextPrimary,
            FlatStyle = FlatStyle.Flat,
            Font = FontBody,
            Cursor = Cursors.Hand
        };
        btn.FlatAppearance.BorderColor = CardBorder;
        btn.FlatAppearance.BorderSize = 1;
        btn.FlatAppearance.MouseOverBackColor = ContentBackground;
        return btn;
    }

    public static void StyleDataGridView(DataGridView grid)
    {
        grid.BackgroundColor = CardBackground;
        grid.BorderStyle = BorderStyle.None;
        grid.CellBorderStyle = DataGridViewCellBorderStyle.SingleHorizontal;
        grid.ColumnHeadersBorderStyle = DataGridViewHeaderBorderStyle.None;
        grid.EnableHeadersVisualStyles = false;
        grid.GridColor = CardBorder;
        grid.RowHeadersVisible = false;
        grid.AllowUserToAddRows = false;
        grid.AllowUserToDeleteRows = false;
        grid.AllowUserToResizeRows = false;
        grid.ReadOnly = true;
        grid.SelectionMode = DataGridViewSelectionMode.FullRowSelect;
        grid.MultiSelect = false;
        grid.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill;
        grid.RowTemplate.Height = 34;

        grid.ColumnHeadersDefaultCellStyle = new DataGridViewCellStyle
        {
            BackColor = SidebarNavy,
            ForeColor = Color.White,
            Font = FontBodyBold,
            Padding = new Padding(8, 6, 8, 6),
            Alignment = DataGridViewContentAlignment.MiddleLeft
        };
        grid.ColumnHeadersHeight = 38;

        grid.DefaultCellStyle = new DataGridViewCellStyle
        {
            BackColor = CardBackground,
            ForeColor = TextPrimary,
            Font = FontBody,
            Padding = new Padding(8, 4, 8, 4),
            SelectionBackColor = Color.FromArgb(224, 235, 255),
            SelectionForeColor = TextPrimary
        };

        grid.AlternatingRowsDefaultCellStyle = new DataGridViewCellStyle
        {
            BackColor = TableAlternateRow,
            ForeColor = TextPrimary,
            Font = FontBody,
            Padding = new Padding(8, 4, 8, 4),
            SelectionBackColor = Color.FromArgb(224, 235, 255),
            SelectionForeColor = TextPrimary
        };
    }
}
