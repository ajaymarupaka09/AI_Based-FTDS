using FraudDetectionSystem.Data;
using FraudDetectionSystem.Models;
using FraudDetectionSystem.Services;

namespace FraudDetectionSystem.UI;

/// <summary>
/// </summary>
public partial class DashboardForm : Form
{
    private readonly FraudPredictionService _predictionService;
    private readonly BehaviourAnalyzer _behaviourAnalyzer;
    private readonly RiskEngine _riskEngine;
    private readonly DataValidationService _validationService;
    private readonly CsvDataLoader _csvLoader;
    private readonly ReviewRepository _reviewRepository;
    private readonly SettingsRepository _settingsRepository;

    private RiskConfiguration _config;
    private List<TransactionRecord> _history = new();

    private Panel _sidebarPanel = null!;
    private Panel _headerPanel = null!;
    private Label _lblPageTitle = null!;
    private Label _lblModelStatusPill = null!;
    private Panel _contentHost = null!;

    private readonly Dictionary<string, Button> _navButtons = new();
    private readonly Dictionary<string, Control> _pages = new();
    private string _activePageKey = "Overview";

    private TransactionForm _transactionForm = null!;

    // Overview controls
    private Panel _overviewDemoBanner = null!;
    private Label _lblOverviewDemoBanner = null!;
    private Label _lblKpiTotal = null!;
    private Label _lblKpiGenuine = null!;
    private Label _lblKpiFraud = null!;
    private Label _lblKpiHighRisk = null!;
    private Label _lblOverviewStats = null!;
    private DonutChartControl _overviewDonutChart = null!;
    private BarChartControl _overviewBarChart = null!;
    private DataGridView _recentTransactionsGrid = null!;

    public DashboardForm()
    {
        _predictionService = new FraudPredictionService();
        _behaviourAnalyzer = new BehaviourAnalyzer();
        _riskEngine = new RiskEngine(_predictionService, _behaviourAnalyzer);
        _validationService = new DataValidationService();
        _csvLoader = new CsvDataLoader();
        _reviewRepository = new ReviewRepository();
        _settingsRepository = new SettingsRepository();

        _config = _settingsRepository.Load();
        _predictionService.TryLoadSavedModel(_config.TrainedModelPath);

        LoadOrSeedInitialHistory();
        InitializeShellLayout();
        BuildAllPages();
        NavigateTo("Overview");
        RefreshAllViews();
    }

    private void LoadOrSeedInitialHistory()
    {
        _history = _reviewRepository.LoadAll();
        if (_history.Count == 0 && !File.Exists(_reviewRepository.FilePath))
        {
            _history = SampleTransactionsProvider.CreateSampleDemonstrationRecords(_riskEngine, _config);
            _reviewRepository.SaveAll(_history);
        }
    }

    private void InitializeShellLayout()
    {
        Text = "AI-Based Fraud Transaction Detection System";
        Size = new Size(1340, 840);
        MinimumSize = new Size(1120, 720);
        StartPosition = FormStartPosition.CenterScreen;
        BackColor = ThemeColors.ContentBackground;
        Font = ThemeColors.FontBody;

        // Sidebar
        _sidebarPanel = new Panel
        {
            Dock = DockStyle.Left,
            Width = 236,
            BackColor = ThemeColors.SidebarNavy
        };

        var brandPanel = new Panel
        {
            Dock = DockStyle.Top,
            Height = 86,
            BackColor = ThemeColors.SidebarNavy,
            Padding = new Padding(16, 16, 16, 10)
        };
        var lblBrandTitle = new Label
        {
            Text = "FTDS BANKGUARD",
            Font = new Font("Segoe UI", 13f, FontStyle.Bold),
            ForeColor = Color.White,
            Dock = DockStyle.Top,
            Height = 28
        };
        var lblBrandSub = new Label
        {
            Text = "AI Fraud Detection Prototype",
            Font = ThemeColors.FontSmall,
            ForeColor = Color.FromArgb(168, 188, 218),
            Dock = DockStyle.Top,
            Height = 20
        };
        brandPanel.Controls.Add(lblBrandSub);
        brandPanel.Controls.Add(lblBrandTitle);

        var navContainer = new FlowLayoutPanel
        {
            Dock = DockStyle.Fill,
            FlowDirection = FlowDirection.TopDown,
            WrapContents = false,
            Padding = new Padding(10, 8, 10, 10),
            BackColor = ThemeColors.SidebarNavy
        };

        AddNavButton(navContainer, "Overview", "  Dashboard Overview");
        AddNavButton(navContainer, "Analyze", "  Transaction Analysis");
        AddNavButton(navContainer, "FraudDetection", "  Fraud Detection (ML.NET)");
        AddNavButton(navContainer, "History", "  Transaction History");
        AddNavButton(navContainer, "Reports", "  Reports & Export");
        AddNavButton(navContainer, "Settings", "  Settings");

        var sidebarFooter = new Panel
        {
            Dock = DockStyle.Bottom,
            Height = 56,
            Padding = new Padding(14, 8, 14, 8),
            BackColor = Color.FromArgb(11, 23, 42)
        };
        var lblFooter = new Label
        {
            Text = "B.Tech CSE Prototype\n.NET 8 + ML.NET + WinForms",
            Font = ThemeColors.FontSmall,
            ForeColor = Color.FromArgb(148, 168, 198),
            Dock = DockStyle.Fill
        };
        sidebarFooter.Controls.Add(lblFooter);

        _sidebarPanel.Controls.Add(navContainer);
        _sidebarPanel.Controls.Add(brandPanel);
        _sidebarPanel.Controls.Add(sidebarFooter);

        // Header bar
        _headerPanel = new Panel
        {
            Dock = DockStyle.Top,
            Height = 62,
            BackColor = Color.White,
            Padding = new Padding(20, 10, 20, 10)
        };
        _headerPanel.Paint += (_, e) =>
        {
            using var pen = new Pen(ThemeColors.CardBorder, 1);
            e.Graphics.DrawLine(pen, 0, _headerPanel.Height - 1, _headerPanel.Width, _headerPanel.Height - 1);
        };

        _lblPageTitle = new Label
        {
            Text = "Dashboard Overview",
            Font = ThemeColors.FontTitle,
            ForeColor = ThemeColors.TextPrimary,
            AutoSize = true,
            Location = new Point(20, 16)
        };

        _lblModelStatusPill = new Label
        {
            AutoSize = true,
            Font = ThemeColors.FontSmall,
            Padding = new Padding(10, 5, 10, 5),
            Anchor = AnchorStyles.Top | AnchorStyles.Right,
            Cursor = Cursors.Hand
        };
        _lblModelStatusPill.Click += (_, _) => NavigateTo("FraudDetection");

        Button btnQuickAnalyze = ThemeColors.CreatePrimaryButton("+ Analyze Transaction", 168, 34);
        btnQuickAnalyze.Anchor = AnchorStyles.Top | AnchorStyles.Right;
        btnQuickAnalyze.Click += (_, _) => NavigateTo("Analyze");

        _headerPanel.Controls.Add(_lblPageTitle);
        _headerPanel.Controls.Add(_lblModelStatusPill);
        _headerPanel.Controls.Add(btnQuickAnalyze);
        _headerPanel.Resize += (_, _) =>
        {
            btnQuickAnalyze.Location = new Point(_headerPanel.Width - btnQuickAnalyze.Width - 20, 14);
            _lblModelStatusPill.Location = new Point(btnQuickAnalyze.Left - _lblModelStatusPill.Width - 12, 18);
        };

        // Main content container
        _contentHost = new Panel
        {
            Dock = DockStyle.Fill,
            BackColor = ThemeColors.ContentBackground
        };

        Controls.Add(_contentHost);
        Controls.Add(_headerPanel);
        Controls.Add(_sidebarPanel);
    }

    private void AddNavButton(FlowLayoutPanel container, string key, string text)
    {
        var btn = new Button
        {
            Text = text,
            Width = 214,
            Height = 42,
            FlatStyle = FlatStyle.Flat,
            TextAlign = ContentAlignment.MiddleLeft,
            Font = ThemeColors.FontBodyBold,
            ForeColor = Color.FromArgb(205, 218, 236),
            BackColor = ThemeColors.SidebarNavy,
            Margin = new Padding(0, 2, 0, 2),
            Cursor = Cursors.Hand
        };
        btn.FlatAppearance.BorderSize = 0;
        btn.FlatAppearance.MouseOverBackColor = ThemeColors.SidebarNavyHover;
        btn.Click += (_, _) => NavigateTo(key);

        _navButtons[key] = btn;
        container.Controls.Add(btn);
    }

    private void BuildAllPages()
    {
        _pages["Overview"] = BuildOverviewPage();

        _transactionForm = new TransactionForm(
            _predictionService,
            _riskEngine,
            _validationService,
            _reviewRepository,
            () => _config,
            () => _history)
        {
            TopLevel = false,
            FormBorderStyle = FormBorderStyle.None,
            Dock = DockStyle.Fill
        };
        _transactionForm.TransactionAnalyzed += (_, _) =>
        {
            ReloadHistoryFromDisk();
            RefreshAllViews();
        };
        _pages["Analyze"] = _transactionForm;

        _pages["FraudDetection"] = BuildFraudDetectionPage();
        _pages["History"] = BuildHistoryPage();
        _pages["Reports"] = BuildReportsPage();
        _pages["Settings"] = BuildSettingsPage();

        foreach (Control page in _pages.Values)
        {
            page.Dock = DockStyle.Fill;
            page.Visible = false;
            _contentHost.Controls.Add(page);
            if (page is Form form)
            {
                form.Show();
            }
        }
    }

    private void NavigateTo(string key)
    {
        if (!_pages.TryGetValue(key, out Control? target))
        {
            return;
        }

        _activePageKey = key;
        foreach ((string k, Control page) in _pages)
        {
            page.Visible = k == key;
        }

        foreach ((string k, Button btn) in _navButtons)
        {
            bool active = k == key;
            btn.BackColor = active ? ThemeColors.SidebarNavyActive : ThemeColors.SidebarNavy;
            btn.ForeColor = active ? Color.White : Color.FromArgb(205, 218, 236);
        }

        _lblPageTitle.Text = key switch
        {
            "Overview" => "Dashboard Overview",
            "Analyze" => "Transaction Analysis",
            "FraudDetection" => "Fraud Detection Engine (Model A — ML.NET)",
            "History" => "Transaction History & Human Review",
            "Reports" => "Fraud Analytics & Reports",
            "Settings" => "System Configuration & Thresholds",
            _ => "Dashboard"
        };

        RefreshAllViews();
    }

    private Control BuildOverviewPage()
    {
        var page = new Panel
        {
            Dock = DockStyle.Fill,
            AutoScroll = true,
            Padding = new Padding(16),
            BackColor = ThemeColors.ContentBackground
        };

        var root = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 1,
            RowCount = 5,
            BackColor = ThemeColors.ContentBackground
        };
        root.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100f));
        root.RowStyles.Add(new RowStyle(SizeType.Absolute, 44f));  // Mode banner
        root.RowStyles.Add(new RowStyle(SizeType.Absolute, 114f)); // KPI cards
        root.RowStyles.Add(new RowStyle(SizeType.Absolute, 42f));  // Stats summary bar
        root.RowStyles.Add(new RowStyle(SizeType.Absolute, 250f)); // Charts
        root.RowStyles.Add(new RowStyle(SizeType.Percent, 100f));  // Recent table

        // 1. Mode banner
        _overviewDemoBanner = new Panel
        {
            Dock = DockStyle.Fill,
            Margin = new Padding(4, 0, 4, 6),
            Padding = new Padding(12, 6, 12, 6),
            BackColor = ThemeColors.DemoBannerBg
        };
        _lblOverviewDemoBanner = new Label
        {
            Dock = DockStyle.Fill,
            Font = ThemeColors.FontBodyBold,
            TextAlign = ContentAlignment.MiddleLeft
        };
        _overviewDemoBanner.Controls.Add(_lblOverviewDemoBanner);
        root.Controls.Add(_overviewDemoBanner, 0, 0);

        // 2. KPI Cards row
        var kpiRow = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 4,
            RowCount = 1,
            Margin = new Padding(0, 0, 0, 6)
        };
        for (int i = 0; i < 4; i++)
        {
            kpiRow.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 25f));
        }

        _lblKpiTotal = CreateKpiCard(kpiRow, 0, "TOTAL TRANSACTIONS", ThemeColors.HeaderNavy, "All analyzed records");
        _lblKpiGenuine = CreateKpiCard(kpiRow, 1, "GENUINE TRANSACTIONS", ThemeColors.LowRiskGreen, "Approved / Low-risk records");
        _lblKpiFraud = CreateKpiCard(kpiRow, 2, "FRAUDULENT / FLAGGED", ThemeColors.HighRiskRed, "Confirmed fraud or flagged alerts");
        _lblKpiHighRisk = CreateKpiCard(kpiRow, 3, "HIGH-RISK TRANSACTIONS", ThemeColors.MediumRiskAmber, "Score >= HIGH threshold (human review)");
        root.Controls.Add(kpiRow, 0, 1);

        // 3. Stats & quick actions bar
        Panel statsCard = ThemeColors.CreateCard(new Padding(12, 6, 12, 6));
        statsCard.Dock = DockStyle.Fill;
        statsCard.Margin = new Padding(4, 0, 4, 6);
        _lblOverviewStats = new Label
        {
            Dock = DockStyle.Fill,
            Font = ThemeColors.FontSmall,
            ForeColor = ThemeColors.TextSecondary,
            TextAlign = ContentAlignment.MiddleLeft
        };
        Button btnSeedDemo = ThemeColors.CreateSecondaryButton("Reset / Load Sample Data", 170, 26);
        btnSeedDemo.Dock = DockStyle.Right;
        btnSeedDemo.Click += (_, _) =>
        {
            _history = SampleTransactionsProvider.CreateSampleDemonstrationRecords(_riskEngine, _config);
            _reviewRepository.SaveAll(_history);
            RefreshAllViews();
        };
        statsCard.Controls.Add(_lblOverviewStats);
        statsCard.Controls.Add(btnSeedDemo);
        root.Controls.Add(statsCard, 0, 2);

        // 4. Charts row
        var chartRow = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 2,
            RowCount = 1,
            Margin = new Padding(0, 0, 0, 6)
        };
        chartRow.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 48f));
        chartRow.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 52f));

        _overviewDonutChart = new DonutChartControl { Dock = DockStyle.Fill, Margin = new Padding(4) };
        _overviewBarChart = new BarChartControl { Dock = DockStyle.Fill, Margin = new Padding(4) };
        chartRow.Controls.Add(_overviewDonutChart, 0, 0);
        chartRow.Controls.Add(_overviewBarChart, 1, 0);
        root.Controls.Add(chartRow, 0, 3);

        // 5. Recent transactions table card
        Panel recentCard = ThemeColors.CreateCard(new Padding(14));
        recentCard.Dock = DockStyle.Fill;
        recentCard.Margin = new Padding(4, 2, 4, 0);

        var recentHeader = new Panel { Dock = DockStyle.Top, Height = 30 };
        var lblRecent = new Label
        {
            Text = "Recent Analyzed Transactions",
            Font = ThemeColors.FontSection,
            ForeColor = ThemeColors.TextPrimary,
            Dock = DockStyle.Left,
            AutoSize = true
        };
        Button btnViewAll = ThemeColors.CreateSecondaryButton("Open Full History →", 150, 26);
        btnViewAll.Dock = DockStyle.Right;
        btnViewAll.Click += (_, _) => NavigateTo("History");
        recentHeader.Controls.Add(lblRecent);
        recentHeader.Controls.Add(btnViewAll);

        _recentTransactionsGrid = new DataGridView { Dock = DockStyle.Fill };
        ThemeColors.StyleDataGridView(_recentTransactionsGrid);
        ConfigureTransactionGridColumns(_recentTransactionsGrid, compact: true);
        _recentTransactionsGrid.CellFormatting += OnRiskGridCellFormatting;

        recentCard.Controls.Add(_recentTransactionsGrid);
        recentCard.Controls.Add(recentHeader);
        root.Controls.Add(recentCard, 0, 4);

        page.Controls.Add(root);
        return page;
    }

    private static Label CreateKpiCard(TableLayoutPanel parent, int column, string title, Color accentColor, string subtitle)
    {
        Panel card = ThemeColors.CreateCard(new Padding(14, 12, 14, 10));
        card.Dock = DockStyle.Fill;
        card.Margin = new Padding(4);

        var accentBar = new Panel
        {
            Dock = DockStyle.Left,
            Width = 5,
            BackColor = accentColor
        };

        var body = new Panel { Dock = DockStyle.Fill, Padding = new Padding(10, 0, 0, 0) };
        var lblTitle = new Label
        {
            Text = title,
            Font = ThemeColors.FontSmall,
            ForeColor = ThemeColors.TextSecondary,
            Dock = DockStyle.Top,
            Height = 18
        };
        var lblValue = new Label
        {
            Text = "0",
            Font = ThemeColors.FontKpiValue,
            ForeColor = ThemeColors.TextPrimary,
            Dock = DockStyle.Top,
            Height = 40
        };
        var lblSub = new Label
        {
            Text = subtitle,
            Font = ThemeColors.FontSmall,
            ForeColor = ThemeColors.TextMuted,
            Dock = DockStyle.Fill
        };

        body.Controls.Add(lblSub);
        body.Controls.Add(lblValue);
        body.Controls.Add(lblTitle);

        card.Controls.Add(body);
        card.Controls.Add(accentBar);
        parent.Controls.Add(card, column, 0);
        return lblValue;
    }

    private void ReloadHistoryFromDisk()
    {
        _history = _reviewRepository.LoadAll();
    }

    private void RefreshAllViews()
    {
        RefreshHeaderPill();
        _transactionForm?.RefreshModelStatusBanner();
        RefreshOverviewPage();
        RefreshFraudDetectionPage();
        RefreshHistoryPage();
        RefreshReportsPage();
        RefreshSettingsInputs();
    }

    private void RefreshHeaderPill()
    {
        ModelStatusInfo status = _predictionService.Status;
        if (status.IsTrainedModelLoaded)
        {
            _lblModelStatusPill.BackColor = ThemeColors.LowRiskBg;
            _lblModelStatusPill.ForeColor = ThemeColors.LowRiskGreen;
            _lblModelStatusPill.Text = "MODEL A: TRAINED ML.NET MODEL";
        }
        else
        {
            _lblModelStatusPill.BackColor = ThemeColors.DemoBannerBg;
            _lblModelStatusPill.ForeColor = ThemeColors.DemoBannerText;
            _lblModelStatusPill.Text = "MODEL A: DEMO MODE (NO TRAINED MODEL)";
        }

        _headerPanel.PerformLayout();
        if (_headerPanel.Controls.Count >= 3)
        {
            Control btn = _headerPanel.Controls[2];
            btn.Location = new Point(_headerPanel.Width - btn.Width - 20, 14);
            _lblModelStatusPill.Location = new Point(btn.Left - _lblModelStatusPill.Width - 12, 18);
        }
    }

    private void RefreshOverviewPage()
    {
        ModelStatusInfo modelStatus = _predictionService.Status;
        if (modelStatus.IsTrainedModelLoaded)
        {
            _overviewDemoBanner.BackColor = ThemeColors.LowRiskBg;
            _lblOverviewDemoBanner.ForeColor = ThemeColors.LowRiskGreen;
            _lblOverviewDemoBanner.Text =
                $"ACTIVE ENGINE: {modelStatus.AlgorithmName} loaded from {Path.GetFileName(modelStatus.ModelFilePath)} | Combined Risk = ({_config.ModelAWeight:F2} × Model A) + ({_config.ModelBWeight:F2} × Model B).";
        }
        else
        {
            _overviewDemoBanner.BackColor = ThemeColors.DemoBannerBg;
            _lblOverviewDemoBanner.ForeColor = ThemeColors.DemoBannerText;
            _lblOverviewDemoBanner.Text =
                "DEMO MODE NOTICE: No Kaggle ML.NET model is currently trained/loaded. Sample & live predictions show heuristic Demo estimates until you train a CSV model in 'Fraud Detection'.";
        }

        int total = _history.Count;
        int highRisk = _history.Count(r => r.RiskLevel.Equals("HIGH", StringComparison.OrdinalIgnoreCase));
        int fraudFlagged = _history.Count(r =>
            r.Status.Equals("Confirmed Fraud", StringComparison.OrdinalIgnoreCase) ||
            r.Status.Equals("Flagged for Human Review", StringComparison.OrdinalIgnoreCase));
        int genuine = _history.Count(r =>
            !r.Status.Equals("Confirmed Fraud", StringComparison.OrdinalIgnoreCase) &&
            !r.Status.Equals("Flagged for Human Review", StringComparison.OrdinalIgnoreCase) &&
            !r.RiskLevel.Equals("HIGH", StringComparison.OrdinalIgnoreCase));

        int pendingReview = _history.Count(r =>
            r.Status.Equals("Flagged for Human Review", StringComparison.OrdinalIgnoreCase) ||
            r.Status.Equals("Pending Verification", StringComparison.OrdinalIgnoreCase));
        double avgRisk = total > 0 ? _history.Average(r => r.CombinedRiskScore) : 0.0;
        int demoCount = _history.Count(r => r.PredictionMode.Equals("Demo", StringComparison.OrdinalIgnoreCase));
        int mlCount = total - demoCount;

        _lblKpiTotal.Text = total.ToString("N0");
        _lblKpiGenuine.Text = genuine.ToString("N0");
        _lblKpiFraud.Text = fraudFlagged.ToString("N0");
        _lblKpiHighRisk.Text = highRisk.ToString("N0");

        _lblOverviewStats.Text =
            $"Pending Review: {pendingReview:N0}   |   Avg Combined Risk: {avgRisk:P1}   |   " +
            $"ML.NET Predictions: {mlCount:N0}   |   Demo Predictions: {demoCount:N0}   |   " +
            $"Thresholds: LOW < {_config.LowThreshold:F2}, HIGH >= {_config.HighThreshold:F2}";

        int lowCount = _history.Count(r => r.RiskLevel.Equals("LOW", StringComparison.OrdinalIgnoreCase));
        int medCount = _history.Count(r => r.RiskLevel.Equals("MEDIUM", StringComparison.OrdinalIgnoreCase));

        _overviewDonutChart.SetData(
            "Risk Level Distribution",
            $"{total}\nTotal",
            [
                new ChartSlice("LOW Risk", lowCount, ThemeColors.LowRiskGreen),
                new ChartSlice("MEDIUM Risk", medCount, ThemeColors.MediumRiskAmber),
                new ChartSlice("HIGH Risk", highRisk, ThemeColors.HighRiskRed)
            ]);

        List<ChartSlice> recentBars = _history
            .Take(7)
            .Reverse()
            .Select(r => new ChartSlice(
                r.TransactionId.Length > 10 ? r.TransactionId[^8..] : r.TransactionId,
                r.CombinedRiskScore * 100.0,
                ThemeColors.GetRiskColor(r.RiskLevel)))
            .ToList();

        _overviewBarChart.SetData("Recent Transactions — Combined Risk Score (%)", recentBars, isPercentageScale: true);

        BindGrid(_recentTransactionsGrid, _history.Take(12).ToList());
    }

    private static void ConfigureTransactionGridColumns(DataGridView grid, bool compact)
    {
        grid.AutoGenerateColumns = false;
        grid.Columns.Clear();

        grid.Columns.Add(new DataGridViewTextBoxColumn
        {
            Name = "TransactionId",
            HeaderText = "Transaction ID",
            DataPropertyName = nameof(TransactionRecord.TransactionId),
            FillWeight = 18
        });
        grid.Columns.Add(new DataGridViewTextBoxColumn
        {
            Name = "Amount",
            HeaderText = "Amount ($)",
            DataPropertyName = nameof(TransactionRecord.Amount),
            DefaultCellStyle = { Format = "N2" },
            FillWeight = 11
        });
        grid.Columns.Add(new DataGridViewTextBoxColumn
        {
            Name = "FraudProbability",
            HeaderText = "Model A Prob.",
            DataPropertyName = nameof(TransactionRecord.FraudProbability),
            DefaultCellStyle = { Format = "P1" },
            FillWeight = 11
        });
        if (!compact)
        {
            grid.Columns.Add(new DataGridViewTextBoxColumn
            {
                Name = "BehaviouralScore",
                HeaderText = "Model B Score",
                DataPropertyName = nameof(TransactionRecord.BehaviouralScore),
                DefaultCellStyle = { Format = "P1" },
                FillWeight = 11
            });
        }
        grid.Columns.Add(new DataGridViewTextBoxColumn
        {
            Name = "CombinedRiskScore",
            HeaderText = "Risk Score",
            DataPropertyName = nameof(TransactionRecord.CombinedRiskScore),
            DefaultCellStyle = { Format = "P1" },
            FillWeight = 10
        });
        grid.Columns.Add(new DataGridViewTextBoxColumn
        {
            Name = "RiskLevel",
            HeaderText = "Risk Level",
            DataPropertyName = nameof(TransactionRecord.RiskLevel),
            FillWeight = 10
        });
        grid.Columns.Add(new DataGridViewTextBoxColumn
        {
            Name = "PredictionMode",
            HeaderText = "Mode",
            DataPropertyName = nameof(TransactionRecord.PredictionMode),
            FillWeight = 9
        });
        grid.Columns.Add(new DataGridViewTextBoxColumn
        {
            Name = "Status",
            HeaderText = "Status",
            DataPropertyName = nameof(TransactionRecord.Status),
            FillWeight = 18
        });
        if (!compact)
        {
            grid.Columns.Add(new DataGridViewTextBoxColumn
            {
                Name = "Timestamp",
                HeaderText = "Analyzed At",
                DataPropertyName = nameof(TransactionRecord.Timestamp),
                DefaultCellStyle = { Format = "yyyy-MM-dd HH:mm" },
                FillWeight = 14
            });
        }
    }

    private static void BindGrid(DataGridView grid, List<TransactionRecord> records)
    {
        grid.DataSource = null;
        grid.DataSource = records;
    }

    private static void OnRiskGridCellFormatting(object? sender, DataGridViewCellFormattingEventArgs e)
    {
        if (sender is not DataGridView grid || e.RowIndex < 0)
        {
            return;
        }

        string colName = grid.Columns[e.ColumnIndex].Name;
        if (colName == "RiskLevel" && e.Value is string risk)
        {
            e.CellStyle!.ForeColor = ThemeColors.GetRiskColor(risk);
            e.CellStyle.BackColor = ThemeColors.GetRiskBackground(risk);
            e.CellStyle.Font = ThemeColors.FontBodyBold;
        }
        else if (colName == "PredictionMode" && e.Value is string mode)
        {
            if (mode.Equals("Demo", StringComparison.OrdinalIgnoreCase))
            {
                e.CellStyle!.ForeColor = ThemeColors.DemoBannerText;
                e.CellStyle.Font = ThemeColors.FontBodyBold;
            }
            else
            {
                e.CellStyle!.ForeColor = ThemeColors.LowRiskGreen;
                e.CellStyle.Font = ThemeColors.FontBodyBold;
            }
        }
    }
}
