using FraudDetectionSystem.Data;
using FraudDetectionSystem.Models;
using FraudDetectionSystem.Services;

namespace FraudDetectionSystem.UI;

/// <summary>
/// </summary>
public class TransactionForm : Form
{
    private readonly FraudPredictionService _predictionService;
    private readonly RiskEngine _riskEngine;
    private readonly DataValidationService _validationService;
    private readonly ReviewRepository _reviewRepository;
    private Func<RiskConfiguration> _getConfig;
    private Func<IReadOnlyList<TransactionRecord>> _getHistory;

    private TextBox _txtTransactionId = null!;
    private TextBox _txtAmount = null!;
    private TextBox _txtTime = null!;
    private TextBox _txtDetails = null!;
    private TextBox _txtPcaVector = null!;
    private CheckBox _chkAllowNonPositive = null!;
    private Button _btnAnalyze = null!;

    private Panel _demoBanner = null!;
    private Label _lblDemoBanner = null!;
    private Label _lblValidationError = null!;

    private Panel _riskBadgePanel = null!;
    private Label _lblRiskCategory = null!;
    private Label _lblRecommendedAction = null!;
    private Label _lblModelAScore = null!;
    private Label _lblModelASource = null!;
    private ProgressBar _barModelA = null!;
    private Label _lblModelBScore = null!;
    private ProgressBar _barModelB = null!;
    private Label _lblCombinedScore = null!;
    private ProgressBar _barCombined = null!;
    private Label _lblFormula = null!;
    private ListBox _lstIndicators = null!;
    private ListBox _lstReasons = null!;
    private Label _lblSaveStatus = null!;

    public event EventHandler<PredictionResult>? TransactionAnalyzed;

    public TransactionForm(
        FraudPredictionService predictionService,
        RiskEngine riskEngine,
        DataValidationService validationService,
        ReviewRepository reviewRepository,
        Func<RiskConfiguration> getConfig,
        Func<IReadOnlyList<TransactionRecord>> getHistory)
    {
        _predictionService = predictionService;
        _riskEngine = riskEngine;
        _validationService = validationService;
        _reviewRepository = reviewRepository;
        _getConfig = getConfig;
        _getHistory = getHistory;

        InitializeFormLayout();
        RefreshModelStatusBanner();
        GenerateNewTransactionId();
    }

    public void RefreshModelStatusBanner()
    {
        ModelStatusInfo status = _predictionService.Status;
        if (status.IsTrainedModelLoaded)
        {
            _demoBanner.BackColor = ThemeColors.LowRiskBg;
            _lblDemoBanner.ForeColor = ThemeColors.LowRiskGreen;
            _lblDemoBanner.Text =
                $"MODEL A ACTIVE: Trained ML.NET Binary Classifier ({status.AlgorithmName}) — Predictions use saved model weights.";
        }
        else
        {
            _demoBanner.BackColor = ThemeColors.DemoBannerBg;
            _lblDemoBanner.ForeColor = ThemeColors.DemoBannerText;
            _lblDemoBanner.Text =
                "DEMO MODE ACTIVE: No trained ML.NET model is loaded. Model A uses heuristic demo estimates (import Kaggle CSV on Fraud Detection page to train).";
        }
    }

    private void InitializeFormLayout()
    {
        Text = "Transaction Analysis";
        BackColor = ThemeColors.ContentBackground;
        Font = ThemeColors.FontBody;
        AutoScroll = true;

        var root = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 2,
            RowCount = 2,
            Padding = new Padding(16),
            BackColor = ThemeColors.ContentBackground
        };
        root.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 46f));
        root.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 54f));
        root.RowStyles.Add(new RowStyle(SizeType.Absolute, 48f));
        root.RowStyles.Add(new RowStyle(SizeType.Percent, 100f));

        // Top mode banner spanning both columns
        _demoBanner = new Panel
        {
            Dock = DockStyle.Fill,
            Padding = new Padding(12, 8, 12, 8),
            Margin = new Padding(4, 0, 4, 8),
            BackColor = ThemeColors.DemoBannerBg
        };
        _demoBanner.Paint += (_, e) =>
        {
            Color borderColor = _predictionService.IsTrainedModelLoaded
                ? ThemeColors.LowRiskGreen
                : ThemeColors.DemoBannerBorder;
            using var pen = new Pen(borderColor, 1);
            e.Graphics.DrawRectangle(pen, 0, 0, _demoBanner.Width - 1, _demoBanner.Height - 1);
        };
        _lblDemoBanner = new Label
        {
            Dock = DockStyle.Fill,
            Font = ThemeColors.FontBodyBold,
            TextAlign = ContentAlignment.MiddleLeft
        };
        _demoBanner.Controls.Add(_lblDemoBanner);
        root.Controls.Add(_demoBanner, 0, 0);
        root.SetColumnSpan(_demoBanner, 2);

        // Left: Input card
        Panel inputCard = BuildInputCard();
        inputCard.Dock = DockStyle.Fill;
        root.Controls.Add(inputCard, 0, 1);

        // Right: Result card
        Panel resultCard = BuildResultCard();
        resultCard.Dock = DockStyle.Fill;
        root.Controls.Add(resultCard, 1, 1);

        Controls.Add(root);
    }

    private Panel BuildInputCard()
    {
        Panel card = ThemeColors.CreateCard(new Padding(18));
        var layout = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 1,
            AutoScroll = true
        };
        layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100f));

        var lblHeader = new Label
        {
            Text = "Enter Transaction Details",
            Font = ThemeColors.FontSection,
            ForeColor = ThemeColors.TextPrimary,
            AutoSize = true,
            Margin = new Padding(0, 0, 0, 10)
        };
        layout.Controls.Add(lblHeader);

        // Transaction ID row
        layout.Controls.Add(CreateFieldLabel("Transaction ID *"));
        var idRow = new Panel { Height = 32, Dock = DockStyle.Top, Margin = new Padding(0, 2, 0, 8) };
        _txtTransactionId = new TextBox
        {
            Location = new Point(0, 2),
            Width = 240,
            Font = ThemeColors.FontBody
        };
        Button btnAutoId = ThemeColors.CreateSecondaryButton("Auto ID", 90, 28);
        btnAutoId.Location = new Point(248, 0);
        btnAutoId.Click += (_, _) => GenerateNewTransactionId();
        idRow.Controls.Add(_txtTransactionId);
        idRow.Controls.Add(btnAutoId);
        idRow.Resize += (_, _) =>
        {
            btnAutoId.Left = Math.Max(140, idRow.Width - btnAutoId.Width);
            _txtTransactionId.Width = Math.Max(120, btnAutoId.Left - 8);
        };
        layout.Controls.Add(idRow);

        // Amount row
        layout.Controls.Add(CreateFieldLabel("Transaction Amount (USD $) *"));
        _txtAmount = new TextBox
        {
            Dock = DockStyle.Top,
            Font = ThemeColors.FontBody,
            Text = "245.00",
            Margin = new Padding(0, 2, 0, 6)
        };
        layout.Controls.Add(_txtAmount);

        _chkAllowNonPositive = new CheckBox
        {
            Text = "Allow negative/zero amount to test Model B invalid-amount rule",
            AutoSize = true,
            Font = ThemeColors.FontSmall,
            ForeColor = ThemeColors.TextSecondary,
            Margin = new Padding(0, 0, 0, 8)
        };
        layout.Controls.Add(_chkAllowNonPositive);

        // Time row
        layout.Controls.Add(CreateFieldLabel("Transaction Time (seconds elapsed from start, 0–172792) *"));
        var timeRow = new Panel { Height = 32, Dock = DockStyle.Top, Margin = new Padding(0, 2, 0, 8) };
        _txtTime = new TextBox
        {
            Location = new Point(0, 2),
            Width = 170,
            Font = ThemeColors.FontBody,
            Text = "46800"
        };
        Button btnDayTime = ThemeColors.CreateSecondaryButton("Daytime (13:00)", 115, 28);
        btnDayTime.Click += (_, _) => _txtTime.Text = "46800";
        Button btnNightTime = ThemeColors.CreateSecondaryButton("Off-Hours (02:10)", 125, 28);
        btnNightTime.Click += (_, _) => _txtTime.Text = "7800";
        timeRow.Controls.Add(_txtTime);
        timeRow.Controls.Add(btnDayTime);
        timeRow.Controls.Add(btnNightTime);
        timeRow.Resize += (_, _) =>
        {
            btnNightTime.Left = Math.Max(220, timeRow.Width - btnNightTime.Width);
            btnDayTime.Left = Math.Max(110, btnNightTime.Left - btnDayTime.Width - 6);
            _txtTime.Width = Math.Max(80, btnDayTime.Left - 8);
        };
        layout.Controls.Add(timeRow);

        // Details / Notes
        layout.Controls.Add(CreateFieldLabel("Available Transaction Details / Context"));
        _txtDetails = new TextBox
        {
            Dock = DockStyle.Top,
            Multiline = true,
            Height = 56,
            Font = ThemeColors.FontBody,
            PlaceholderText = "e.g., Online card purchase, branch transfer, POS retail checkout...",
            Margin = new Padding(0, 2, 0, 8)
        };
        layout.Controls.Add(_txtDetails);

        // Optional V1-V28 vector
        layout.Controls.Add(CreateFieldLabel("Optional Kaggle PCA Vector (V1–V28 comma-separated; leave blank for 0s)"));
        _txtPcaVector = new TextBox
        {
            Dock = DockStyle.Top,
            Multiline = true,
            Height = 58,
            Font = ThemeColors.FontSmall,
            PlaceholderText = "Optional: 28 comma-separated numbers for Model A (V1 through V28)...",
            Margin = new Padding(0, 2, 0, 8)
        };
        layout.Controls.Add(_txtPcaVector);

        // Preset buttons for easy viva demonstration
        var presetFlow = new FlowLayoutPanel
        {
            Dock = DockStyle.Top,
            AutoSize = true,
            FlowDirection = FlowDirection.LeftToRight,
            WrapContents = true,
            Margin = new Padding(0, 0, 0, 10)
        };
        Button btnGenuinePreset = ThemeColors.CreateSecondaryButton("Load Genuine Preset", 145, 30);
        btnGenuinePreset.Click += (_, _) => ApplyPreset(SampleTransactionsProvider.CreateGenuinePreset());

        Button btnHighRiskPreset = ThemeColors.CreateSecondaryButton("Load High-Risk Preset", 150, 30);
        btnHighRiskPreset.Click += (_, _) => ApplyPreset(SampleTransactionsProvider.CreateHighRiskPreset());

        Button btnMicroPreset = ThemeColors.CreateSecondaryButton("Load Micro-Probe ($1.50)", 165, 30);
        btnMicroPreset.Click += (_, _) =>
        {
            GenerateNewTransactionId();
            _txtAmount.Text = "1.50";
            _txtTime.Text = "8100";
            _txtDetails.Text = "Micro-value authorization test (Demo Preset)";
            _txtPcaVector.Text = string.Empty;
        };

        Button btnClear = ThemeColors.CreateSecondaryButton("Clear", 75, 30);
        btnClear.Click += (_, _) => ClearInputs();

        presetFlow.Controls.AddRange(new Control[] { btnGenuinePreset, btnHighRiskPreset, btnMicroPreset, btnClear });
        layout.Controls.Add(presetFlow);

        _lblValidationError = new Label
        {
            AutoSize = true,
            MaximumSize = new Size(460, 0),
            ForeColor = ThemeColors.HighRiskRed,
            Font = ThemeColors.FontSmall,
            Visible = false,
            Margin = new Padding(0, 0, 0, 8)
        };
        layout.Controls.Add(_lblValidationError);

        _btnAnalyze = ThemeColors.CreatePrimaryButton("ANALYZE TRANSACTION", 240, 42);
        _btnAnalyze.Click += OnAnalyzeClicked;
        layout.Controls.Add(_btnAnalyze);

        card.Controls.Add(layout);
        return card;
    }

    private Panel BuildResultCard()
    {
        Panel card = ThemeColors.CreateCard(new Padding(18));
        var layout = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 1,
            AutoScroll = true
        };
        layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100f));

        var lblHeader = new Label
        {
            Text = "Risk Assessment Results (Models A, B & C)",
            Font = ThemeColors.FontSection,
            ForeColor = ThemeColors.TextPrimary,
            AutoSize = true,
            Margin = new Padding(0, 0, 0, 10)
        };
        layout.Controls.Add(lblHeader);

        // Risk Classification Banner
        _riskBadgePanel = new Panel
        {
            Dock = DockStyle.Top,
            Height = 76,
            BackColor = ThemeColors.ContentBackground,
            Padding = new Padding(14, 10, 14, 10),
            Margin = new Padding(0, 0, 0, 12)
        };
        _lblRiskCategory = new Label
        {
            Text = "AWAITING ANALYSIS",
            Font = new Font("Segoe UI", 14f, FontStyle.Bold),
            ForeColor = ThemeColors.TextSecondary,
            Dock = DockStyle.Top,
            Height = 28
        };
        _lblRecommendedAction = new Label
        {
            Text = "Enter transaction details and click ANALYZE TRANSACTION.",
            Font = ThemeColors.FontBodyBold,
            ForeColor = ThemeColors.TextSecondary,
            Dock = DockStyle.Fill
        };
        _riskBadgePanel.Controls.Add(_lblRecommendedAction);
        _riskBadgePanel.Controls.Add(_lblRiskCategory);
        layout.Controls.Add(_riskBadgePanel);

        // Score bars
        (_lblModelAScore, _lblModelASource, _barModelA) = AddScoreBlock(layout, "Model A — ML Fraud Probability", "Mode: Pending");
        (_lblModelBScore, _, _barModelB) = AddScoreBlock(layout, "Model B — Behavioural Risk Score", null);
        (_lblCombinedScore, _lblFormula, _barCombined) = AddScoreBlock(layout, "Model C — Combined Risk Score", "Formula: (0.70 × Model A) + (0.30 × Model B)");

        // Indicators
        layout.Controls.Add(CreateFieldLabel("Detected Suspicious Indicators (Model B)"));
        _lstIndicators = new ListBox
        {
            Dock = DockStyle.Top,
            Height = 96,
            Font = ThemeColors.FontSmall,
            BorderStyle = BorderStyle.FixedSingle,
            Margin = new Padding(0, 2, 0, 10)
        };
        layout.Controls.Add(_lstIndicators);

        // Assessment Reasons
        layout.Controls.Add(CreateFieldLabel("Risk Assessment Reasoning (Model C)"));
        _lstReasons = new ListBox
        {
            Dock = DockStyle.Top,
            Height = 115,
            Font = ThemeColors.FontSmall,
            BorderStyle = BorderStyle.FixedSingle,
            Margin = new Padding(0, 2, 0, 8)
        };
        layout.Controls.Add(_lstReasons);

        _lblSaveStatus = new Label
        {
            AutoSize = true,
            Font = ThemeColors.FontSmall,
            ForeColor = ThemeColors.TextSecondary,
            Text = string.Empty
        };
        layout.Controls.Add(_lblSaveStatus);

        card.Controls.Add(layout);
        return card;
    }

    private static (Label ScoreLabel, Label SubLabel, ProgressBar Bar) AddScoreBlock(
        TableLayoutPanel parent,
        string title,
        string? initialSubText)
    {
        var container = new Panel
        {
            Dock = DockStyle.Top,
            Height = initialSubText != null ? 64 : 48,
            Margin = new Padding(0, 0, 0, 8)
        };

        var lblTitle = new Label
        {
            Text = title,
            Font = ThemeColors.FontBodyBold,
            ForeColor = ThemeColors.TextPrimary,
            Location = new Point(0, 0),
            AutoSize = true
        };

        var lblScore = new Label
        {
            Text = "0.00%",
            Font = ThemeColors.FontBodyBold,
            ForeColor = ThemeColors.AccentBlue,
            AutoSize = true,
            Anchor = AnchorStyles.Top | AnchorStyles.Right
        };

        var bar = new ProgressBar
        {
            Location = new Point(0, 22),
            Width = 400,
            Height = 14,
            Minimum = 0,
            Maximum = 100,
            Value = 0,
            Style = ProgressBarStyle.Continuous
        };

        var lblSub = new Label
        {
            Text = initialSubText ?? string.Empty,
            Font = ThemeColors.FontSmall,
            ForeColor = ThemeColors.TextSecondary,
            Location = new Point(0, 40),
            AutoSize = true,
            Visible = initialSubText != null
        };

        container.Controls.Add(lblTitle);
        container.Controls.Add(lblScore);
        container.Controls.Add(bar);
        container.Controls.Add(lblSub);
        container.Resize += (_, _) =>
        {
            bar.Width = Math.Max(120, container.Width - 4);
            lblScore.Left = Math.Max(180, container.Width - lblScore.Width - 4);
        };

        parent.Controls.Add(container);
        return (lblScore, lblSub, bar);
    }

    private static Label CreateFieldLabel(string text) => new()
    {
        Text = text,
        Font = ThemeColors.FontBodyBold,
        ForeColor = ThemeColors.TextPrimary,
        AutoSize = true,
        Margin = new Padding(0, 4, 0, 2)
    };

    private void GenerateNewTransactionId()
    {
        _txtTransactionId.Text = $"TXN-{DateTime.Now:yyyyMMdd-HHmmss}";
    }

    private void ApplyPreset(TransactionRecord preset)
    {
        _txtTransactionId.Text = preset.TransactionId;
        _txtAmount.Text = preset.Amount.ToString("F2");
        _txtTime.Text = preset.Time.ToString("F0");
        _txtDetails.Text = preset.Details;
        float[] pca = preset.GetPcaFeatures();
        _txtPcaVector.Text = string.Join(", ", pca.Select(v => v.ToString("F2")));
        _lblValidationError.Visible = false;
    }

    private void ClearInputs()
    {
        GenerateNewTransactionId();
        _txtAmount.Text = string.Empty;
        _txtTime.Text = "46800";
        _txtDetails.Text = string.Empty;
        _txtPcaVector.Text = string.Empty;
        _chkAllowNonPositive.Checked = false;
        _lblValidationError.Visible = false;
    }

    private void OnAnalyzeClicked(object? sender, EventArgs e)
    {
        _lblValidationError.Visible = false;
        float[] parsedPca = new float[28];

        ValidationResult validation = _validationService.ValidateManualInput(
            _txtTransactionId.Text,
            _txtAmount.Text,
            _txtTime.Text,
            _chkAllowNonPositive.Checked,
            out float amount,
            out float time,
            _txtPcaVector.Text,
            parsedPca);

        if (!validation.IsValid)
        {
            _lblValidationError.Text = string.Join(Environment.NewLine, validation.Errors);
            _lblValidationError.Visible = true;
            return;
        }

        var record = new TransactionRecord
        {
            TransactionId = _txtTransactionId.Text.Trim(),
            Timestamp = DateTime.Now,
            Amount = amount,
            Time = time,
            Details = string.IsNullOrWhiteSpace(_txtDetails.Text)
                ? "Manual Transaction Analysis"
                : _txtDetails.Text.Trim(),
            Source = "Manual Entry"
        };

        if (!string.IsNullOrWhiteSpace(_txtPcaVector.Text))
        {
            record.SetPcaFeatures(parsedPca);
        }

        RiskConfiguration config = _getConfig();
        IReadOnlyList<TransactionRecord> history = _getHistory();

        PredictionResult result = _riskEngine.Evaluate(record, history, config);
        RiskEngine.ApplyResultToRecord(record, result);

        DisplayResult(result);

        if (config.AutoSaveAnalyzedTransactions)
        {
            bool saved = _reviewRepository.AddTransaction(record);
            _lblSaveStatus.ForeColor = saved ? ThemeColors.LowRiskGreen : ThemeColors.HighRiskRed;
            _lblSaveStatus.Text = saved
                ? $"Saved '{record.TransactionId}' to Transaction History ({Path.GetFileName(_reviewRepository.FilePath)})."
                : $"Warning: Could not save to JSON ({_reviewRepository.LastError}).";
        }
        else
        {
            _lblSaveStatus.ForeColor = ThemeColors.TextSecondary;
            _lblSaveStatus.Text = "Auto-save is disabled in Settings (analysis not persisted).";
        }

        TransactionAnalyzed?.Invoke(this, result);
        GenerateNewTransactionId();
    }

    private void DisplayResult(PredictionResult result)
    {
        Color riskColor = ThemeColors.GetRiskColor(result.RiskCategory);
        Color riskBg = ThemeColors.GetRiskBackground(result.RiskCategory);

        _riskBadgePanel.BackColor = riskBg;
        _lblRiskCategory.ForeColor = riskColor;
        _lblRiskCategory.Text = $"RISK LEVEL: {result.RiskCategory} ({result.CombinedRiskScore:P1})";
        _lblRecommendedAction.ForeColor = ThemeColors.TextPrimary;
        _lblRecommendedAction.Text = $"Recommended Action: {result.RecommendedAction}";

        _lblModelAScore.Text = $"{result.ModelAScore:P2}";
        _lblModelAScore.ForeColor = result.ModelAScore >= 0.50 ? ThemeColors.HighRiskRed : ThemeColors.AccentBlue;
        _barModelA.Value = Math.Clamp((int)Math.Round(result.ModelAScore * 100), 0, 100);
        _lblModelASource.Text = $"Source: {result.PredictionSourceLabel}";
        _lblModelASource.ForeColor = result.IsDemoMode ? ThemeColors.DemoBannerText : ThemeColors.LowRiskGreen;

        _lblModelBScore.Text = $"{result.ModelBScore:P2}";
        _lblModelBScore.ForeColor = result.ModelBScore >= 0.50 ? ThemeColors.MediumRiskAmber : ThemeColors.AccentBlue;
        _barModelB.Value = Math.Clamp((int)Math.Round(result.ModelBScore * 100), 0, 100);

        _lblCombinedScore.Text = $"{result.CombinedRiskScore:P2} ({result.CombinedRiskScore:F4})";
        _lblCombinedScore.ForeColor = riskColor;
        _barCombined.Value = Math.Clamp((int)Math.Round(result.CombinedRiskScore * 100), 0, 100);
        _lblFormula.Text = $"Formula: {result.FormulaBreakdown}";

        _lstIndicators.Items.Clear();
        foreach (string indicator in result.BehaviourIndicators)
        {
            _lstIndicators.Items.Add($"• {indicator}");
        }

        _lstReasons.Items.Clear();
        foreach (string reason in result.AssessmentReasons)
        {
            _lstReasons.Items.Add($"• {reason}");
        }
    }
}
