using FraudDetectionSystem.Data;
using FraudDetectionSystem.Models;
using FraudDetectionSystem.Services;

namespace FraudDetectionSystem.UI;

public partial class DashboardForm
{
    // Fraud Detection page controls
    private TextBox _txtCsvPath = null!;
    private ComboBox _cmbMaxRows = null!;
    private Button _btnTrainModel = null!;
    private Button _btnBatchAnalyze = null!;
    private Label _lblTrainingStatus = null!;
    private Label _lblModelMode = null!;
    private Label _lblModelAlgo = null!;
    private Label _lblModelDataset = null!;
    private Label _lblModelCounts = null!;
    private Label _lblModelMetrics = null!;

    // History page controls
    private TextBox _txtHistorySearch = null!;
    private ComboBox _cmbFilterRisk = null!;
    private ComboBox _cmbFilterStatus = null!;
    private ComboBox _cmbFilterMode = null!;
    private DataGridView _historyGrid = null!;
    private Label _lblHistoryCount = null!;

    // Reports page controls
    private Label _lblReportTotal = null!;
    private Label _lblReportGenuine = null!;
    private Label _lblReportFraud = null!;
    private Label _lblReportRiskDist = null!;
    private DonutChartControl _reportDonutChart = null!;
    private BarChartControl _reportBarChart = null!;

    // Settings page controls
    private NumericUpDown _numWeightA = null!;
    private NumericUpDown _numWeightB = null!;
    private NumericUpDown _numLowThreshold = null!;
    private NumericUpDown _numHighThreshold = null!;
    private NumericUpDown _numHighAmount = null!;
    private NumericUpDown _numVeryHighAmount = null!;
    private NumericUpDown _numMicroThreshold = null!;
    private NumericUpDown _numRepeatWindow = null!;
    private NumericUpDown _numBurstWindow = null!;
    private NumericUpDown _numBurstCount = null!;
    private CheckBox _chkAutoSave = null!;
    private Label _lblSettingsMessage = null!;

    private Control BuildFraudDetectionPage()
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
            ColumnCount = 2,
            RowCount = 1
        };
        root.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 52f));
        root.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 48f));

        // Left: Dataset import & training card
        Panel trainCard = ThemeColors.CreateCard(new Padding(18));
        trainCard.Dock = DockStyle.Fill;
        var trainLayout = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, AutoScroll = true };
        trainLayout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100f));

        trainLayout.Controls.Add(new Label
        {
            Text = "Model A — Kaggle Dataset Import & ML.NET Training",
            Font = ThemeColors.FontSection,
            ForeColor = ThemeColors.TextPrimary,
            AutoSize = true,
            Margin = new Padding(0, 0, 0, 8)
        });

        trainLayout.Controls.Add(new Label
        {
            Text = "Supports Kaggle Credit Card Fraud Detection CSV (Time, V1–V28, Amount, Class).\n" +
                   "Class (0 = genuine, 1 = fraud) is used strictly as the training label and NEVER as a prediction input.",
            Font = ThemeColors.FontSmall,
            ForeColor = ThemeColors.TextSecondary,
            AutoSize = true,
            Margin = new Padding(0, 0, 0, 12)
        });

        trainLayout.Controls.Add(new Label
        {
            Text = "Dataset CSV File Path (e.g., Dataset/creditcard.csv)",
            Font = ThemeColors.FontBodyBold,
            AutoSize = true
        });

        var pathRow = new Panel { Dock = DockStyle.Top, Height = 34, Margin = new Padding(0, 4, 0, 10) };
        _txtCsvPath = new TextBox
        {
            Location = new Point(0, 3),
            Width = 340,
            Font = ThemeColors.FontBody,
            Text = Path.Combine(AppPaths.DatasetDirectory, "creditcard.csv")
        };
        Button btnBrowseCsv = ThemeColors.CreateSecondaryButton("Browse CSV...", 115, 30);
        btnBrowseCsv.Click += (_, _) => BrowseCsvInto(_txtCsvPath);
        pathRow.Controls.Add(_txtCsvPath);
        pathRow.Controls.Add(btnBrowseCsv);
        pathRow.Resize += (_, _) =>
        {
            btnBrowseCsv.Left = Math.Max(160, pathRow.Width - btnBrowseCsv.Width);
            _txtCsvPath.Width = Math.Max(140, btnBrowseCsv.Left - 8);
        };
        trainLayout.Controls.Add(pathRow);

        trainLayout.Controls.Add(new Label
        {
            Text = "Row Limit for Training (use 'All Rows' for full 284,807-row Kaggle dataset, or cap for quick demo)",
            Font = ThemeColors.FontBodyBold,
            AutoSize = true
        });
        _cmbMaxRows = new ComboBox
        {
            Dock = DockStyle.Top,
            DropDownStyle = ComboBoxStyle.DropDownList,
            Font = ThemeColors.FontBody,
            Margin = new Padding(0, 4, 0, 14)
        };
        _cmbMaxRows.Items.AddRange(["All Rows (Full Dataset)", "50,000 Rows (Fast Demo)", "100,000 Rows"]);
        _cmbMaxRows.SelectedIndex = 0;
        trainLayout.Controls.Add(_cmbMaxRows);

        var actionFlow = new FlowLayoutPanel
        {
            Dock = DockStyle.Top,
            AutoSize = true,
            WrapContents = true,
            Margin = new Padding(0, 0, 0, 12)
        };

        _btnTrainModel = ThemeColors.CreatePrimaryButton("Train & Save ML.NET Model", 215, 38);
        _btnTrainModel.Click += OnTrainModelClicked;

        _btnBatchAnalyze = ThemeColors.CreateSecondaryButton("Batch Score CSV (First 200)", 190, 38);
        _btnBatchAnalyze.Click += OnBatchScoreCsvClicked;

        Button btnReloadSaved = ThemeColors.CreateSecondaryButton("Reload Saved Model", 160, 34);
        btnReloadSaved.Click += (_, _) =>
        {
            bool ok = _predictionService.TryLoadSavedModel(_config.TrainedModelPath);
            _lblTrainingStatus.ForeColor = ok ? ThemeColors.LowRiskGreen : ThemeColors.DemoBannerText;
            _lblTrainingStatus.Text = _predictionService.Status.StatusMessage;
            RefreshAllViews();
        };

        Button btnDemoMode = ThemeColors.CreateSecondaryButton("Use Demo Mode", 130, 34);
        btnDemoMode.Click += (_, _) =>
        {
            _predictionService.SwitchToDemoMode();
            _lblTrainingStatus.ForeColor = ThemeColors.DemoBannerText;
            _lblTrainingStatus.Text = _predictionService.Status.StatusMessage;
            RefreshAllViews();
        };

        actionFlow.Controls.AddRange(new Control[] { _btnTrainModel, _btnBatchAnalyze, btnReloadSaved, btnDemoMode });
        trainLayout.Controls.Add(actionFlow);

        _lblTrainingStatus = new Label
        {
            AutoSize = true,
            MaximumSize = new Size(520, 0),
            Font = ThemeColors.FontBody,
            ForeColor = ThemeColors.TextSecondary,
            Text = _predictionService.Status.StatusMessage
        };
        trainLayout.Controls.Add(_lblTrainingStatus);

        trainCard.Controls.Add(trainLayout);

        // Right: Model Status & Verified Test Metrics Card
        Panel statusCard = ThemeColors.CreateCard(new Padding(18));
        statusCard.Dock = DockStyle.Fill;
        var statusLayout = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, AutoScroll = true };
        statusLayout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100f));

        statusLayout.Controls.Add(new Label
        {
            Text = "Model A Status & Verified Evaluation Metrics",
            Font = ThemeColors.FontSection,
            ForeColor = ThemeColors.TextPrimary,
            AutoSize = true,
            Margin = new Padding(0, 0, 0, 12)
        });

        _lblModelMode = AddKeyValueLabel(statusLayout, "Operational Mode:");
        _lblModelAlgo = AddKeyValueLabel(statusLayout, "Algorithm:");
        _lblModelDataset = AddKeyValueLabel(statusLayout, "Dataset & Saved Path:");
        _lblModelCounts = AddKeyValueLabel(statusLayout, "Training Split Counts:");

        statusLayout.Controls.Add(new Label
        {
            Text = "Held-Out Test Split Metrics (only shown after actual ML.NET evaluation):",
            Font = ThemeColors.FontBodyBold,
            ForeColor = ThemeColors.TextPrimary,
            AutoSize = true,
            Margin = new Padding(0, 12, 0, 4)
        });
        _lblModelMetrics = new Label
        {
            AutoSize = true,
            Font = ThemeColors.FontBody,
            ForeColor = ThemeColors.TextSecondary,
            Margin = new Padding(0, 0, 0, 12)
        };
        statusLayout.Controls.Add(_lblModelMetrics);

        statusLayout.Controls.Add(new Label
        {
            Text = "Important Design Note (Model B & Privacy):\n" +
                   "Anonymized Kaggle columns V1–V28 are PCA components and are NEVER assumed to represent customer identity, merchant details, or account history.",
            Font = ThemeColors.FontSmall,
            ForeColor = ThemeColors.TextSecondary,
            AutoSize = true
        });

        statusCard.Controls.Add(statusLayout);

        root.Controls.Add(trainCard, 0, 0);
        root.Controls.Add(statusCard, 1, 0);
        page.Controls.Add(root);
        return page;
    }

    private static Label AddKeyValueLabel(TableLayoutPanel parent, string heading)
    {
        parent.Controls.Add(new Label
        {
            Text = heading,
            Font = ThemeColors.FontSmall,
            ForeColor = ThemeColors.TextMuted,
            AutoSize = true,
            Margin = new Padding(0, 4, 0, 0)
        });
        var val = new Label
        {
            Text = "-",
            Font = ThemeColors.FontBodyBold,
            ForeColor = ThemeColors.TextPrimary,
            AutoSize = true,
            MaximumSize = new Size(480, 0),
            Margin = new Padding(0, 1, 0, 6)
        };
        parent.Controls.Add(val);
        return val;
    }

    private async void OnTrainModelClicked(object? sender, EventArgs e)
    {
        string csvPath = _txtCsvPath.Text.Trim();
        if (!File.Exists(csvPath))
        {
            MessageBox.Show(
                $"Dataset file not found:\n{csvPath}\n\nPlease download 'creditcard.csv' from Kaggle and place it in the Dataset folder or browse to its path.",
                "Dataset Not Found",
                MessageBoxButtons.OK,
                MessageBoxIcon.Warning);
            return;
        }

        int? maxRows = _cmbMaxRows.SelectedIndex switch
        {
            1 => 50_000,
            2 => 100_000,
            _ => null
        };

        _btnTrainModel.Enabled = false;
        _btnBatchAnalyze.Enabled = false;
        _lblTrainingStatus.ForeColor = ThemeColors.AccentBlue;
        _lblTrainingStatus.Text = "Starting CSV import and ML.NET training...";

        var progress = new Progress<string>(msg => _lblTrainingStatus.Text = msg);
        TrainingOutcome outcome = await Task.Run(() =>
            _predictionService.TrainFromCsv(csvPath, _config.TrainedModelPath, maxRows, progress));

        _btnTrainModel.Enabled = true;
        _btnBatchAnalyze.Enabled = true;

        if (outcome.Success && outcome.Status != null)
        {
            _lblTrainingStatus.ForeColor = ThemeColors.LowRiskGreen;
            string warnText = outcome.Warnings.Count > 0 ? $" ({string.Join(" ", outcome.Warnings)})" : string.Empty;
            _lblTrainingStatus.Text = $"Training succeeded! Saved to {outcome.Status.ModelFilePath}.{warnText}";
            RefreshAllViews();
        }
        else
        {
            _lblTrainingStatus.ForeColor = ThemeColors.HighRiskRed;
            _lblTrainingStatus.Text = $"Training failed: {outcome.ErrorMessage}";
            MessageBox.Show(outcome.ErrorMessage ?? "Unknown training error.", "Training Failed",
                MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
    }

    private async void OnBatchScoreCsvClicked(object? sender, EventArgs e)
    {
        using var dialog = new OpenFileDialog
        {
            Title = "Select Kaggle-format CSV to Batch Score (First 200 rows)",
            Filter = "CSV Files (*.csv)|*.csv|All Files (*.*)|*.*",
            InitialDirectory = AppPaths.DatasetDirectory
        };

        if (dialog.ShowDialog(this) != DialogResult.OK)
        {
            return;
        }

        _btnBatchAnalyze.Enabled = false;
        _lblTrainingStatus.ForeColor = ThemeColors.AccentBlue;
        _lblTrainingStatus.Text = "Loading up to 200 rows for batch risk analysis...";

        CsvLoadResult loadResult = await Task.Run(() =>
            _csvLoader.LoadKaggleCsv(dialog.FileName, requireClassLabel: false, maxRows: 200));

        _btnBatchAnalyze.Enabled = true;

        if (!loadResult.Success)
        {
            _lblTrainingStatus.ForeColor = ThemeColors.HighRiskRed;
            _lblTrainingStatus.Text = loadResult.ErrorMessage ?? "Failed to load CSV.";
            return;
        }

        int highCount = 0;
        int medCount = 0;
        int lowCount = 0;
        var runningHistory = new List<TransactionRecord>(_history);

        foreach (TransactionRecord row in loadResult.Records)
        {
            // Class is ignored completely during prediction inside RiskEngine / FraudPredictionService.
            row.TransactionId = $"BATCH-{row.TransactionId}";
            row.Source = "CSV Batch";
            PredictionResult result = _riskEngine.Evaluate(row, runningHistory, _config);
            RiskEngine.ApplyResultToRecord(row, result);
            runningHistory.Insert(0, row);

            if (result.RiskCategory == "HIGH") highCount++;
            else if (result.RiskCategory == "MEDIUM") medCount++;
            else lowCount++;
        }

        _history = runningHistory;
        _reviewRepository.SaveAll(_history);
        RefreshAllViews();

        _lblTrainingStatus.ForeColor = ThemeColors.LowRiskGreen;
        _lblTrainingStatus.Text =
            $"Batch scored {loadResult.Records.Count} CSV rows ({(_predictionService.IsTrainedModelLoaded ? "Trained ML.NET" : "DEMO MODE")}): " +
            $"LOW={lowCount}, MEDIUM={medCount}, HIGH={highCount}. Added to Transaction History.";
    }

    private void RefreshFraudDetectionPage()
    {
        ModelStatusInfo s = _predictionService.Status;
        _lblModelMode.Text = s.ModeLabel;
        _lblModelMode.ForeColor = s.IsTrainedModelLoaded ? ThemeColors.LowRiskGreen : ThemeColors.DemoBannerText;
        _lblModelAlgo.Text = s.AlgorithmName;
        _lblModelDataset.Text = s.IsTrainedModelLoaded
            ? $"Dataset: {s.DatasetFileName ?? "Unknown"} | Saved: {s.ModelFilePath}"
            : $"No model file loaded ({s.ModelFilePath})";

        _lblModelCounts.Text = s.TotalRowsLoaded.HasValue
            ? $"Total={s.TotalRowsLoaded:N0} | Train={s.TrainingRowCount:N0} | Test={s.TestRowCount:N0} | Genuine={s.GenuineCount:N0} | Fraud={s.FraudCount:N0}"
            : "N/A (No dataset trained in this session/model)";

        if (s.IsTrainedModelLoaded && s.TestAccuracy.HasValue)
        {
            _lblModelMetrics.Text =
                $"• Accuracy: {s.TestAccuracy:P2}\n" +
                $"• Area Under ROC Curve (AUC): {(s.TestAreaUnderRocCurve.HasValue ? $"{s.TestAreaUnderRocCurve:F4}" : "N/A")}\n" +
                $"• F1 Score: {(s.TestF1Score.HasValue ? $"{s.TestF1Score:F4}" : "N/A")}\n" +
                $"• Positive Precision: {(s.TestPositivePrecision.HasValue ? $"{s.TestPositivePrecision:P2}" : "N/A")}\n" +
                $"• Positive Recall: {(s.TestPositiveRecall.HasValue ? $"{s.TestPositiveRecall:P2}" : "N/A")}";
        }
        else
        {
            _lblModelMetrics.Text = "N/A — No real evaluation metrics available until a labelled dataset is trained.";
        }
    }

    private Control BuildHistoryPage()
    {
        var page = new Panel
        {
            Dock = DockStyle.Fill,
            Padding = new Padding(16),
            BackColor = ThemeColors.ContentBackground
        };

        var root = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 1,
            RowCount = 3
        };
        root.RowStyles.Add(new RowStyle(SizeType.Absolute, 62f));
        root.RowStyles.Add(new RowStyle(SizeType.Percent, 100f));
        root.RowStyles.Add(new RowStyle(SizeType.Absolute, 54f));

        // Filter bar
        Panel filterCard = ThemeColors.CreateCard(new Padding(12, 10, 12, 10));
        filterCard.Dock = DockStyle.Fill;
        var filterFlow = new FlowLayoutPanel
        {
            Dock = DockStyle.Fill,
            WrapContents = false,
            AutoSize = false
        };

        _txtHistorySearch = new TextBox
        {
            Width = 220,
            Font = ThemeColors.FontBody,
            PlaceholderText = "Search ID, details, or status..."
        };
        _txtHistorySearch.TextChanged += (_, _) => RefreshHistoryPage();

        _cmbFilterRisk = new ComboBox { Width = 125, DropDownStyle = ComboBoxStyle.DropDownList, Font = ThemeColors.FontBody };
        _cmbFilterRisk.Items.AddRange(["All Risks", "LOW", "MEDIUM", "HIGH"]);
        _cmbFilterRisk.SelectedIndex = 0;
        _cmbFilterRisk.SelectedIndexChanged += (_, _) => RefreshHistoryPage();

        _cmbFilterStatus = new ComboBox { Width = 175, DropDownStyle = ComboBoxStyle.DropDownList, Font = ThemeColors.FontBody };
        _cmbFilterStatus.Items.AddRange([
            "All Statuses",
            "Approved",
            "Pending Verification",
            "Flagged for Human Review",
            "Confirmed Genuine",
            "Confirmed Fraud"
        ]);
        _cmbFilterStatus.SelectedIndex = 0;
        _cmbFilterStatus.SelectedIndexChanged += (_, _) => RefreshHistoryPage();

        _cmbFilterMode = new ComboBox { Width = 115, DropDownStyle = ComboBoxStyle.DropDownList, Font = ThemeColors.FontBody };
        _cmbFilterMode.Items.AddRange(["All Modes", "ML.NET", "Demo"]);
        _cmbFilterMode.SelectedIndex = 0;
        _cmbFilterMode.SelectedIndexChanged += (_, _) => RefreshHistoryPage();

        _lblHistoryCount = new Label
        {
            AutoSize = true,
            Font = ThemeColors.FontBodyBold,
            ForeColor = ThemeColors.TextSecondary,
            Padding = new Padding(10, 6, 0, 0)
        };

        filterFlow.Controls.AddRange(new Control[]
        {
            _txtHistorySearch, _cmbFilterRisk, _cmbFilterStatus, _cmbFilterMode, _lblHistoryCount
        });
        filterCard.Controls.Add(filterFlow);
        root.Controls.Add(filterCard, 0, 0);

        // DataGridView card
        Panel gridCard = ThemeColors.CreateCard(new Padding(10));
        gridCard.Dock = DockStyle.Fill;
        _historyGrid = new DataGridView { Dock = DockStyle.Fill };
        ThemeColors.StyleDataGridView(_historyGrid);
        ConfigureTransactionGridColumns(_historyGrid, compact: false);
        _historyGrid.CellFormatting += OnRiskGridCellFormatting;
        _historyGrid.CellDoubleClick += (_, _) => ShowSelectedTransactionDetails();
        gridCard.Controls.Add(_historyGrid);
        root.Controls.Add(gridCard, 0, 1);

        // Review actions bar
        Panel actionBar = ThemeColors.CreateCard(new Padding(10, 8, 10, 8));
        actionBar.Dock = DockStyle.Fill;
        var actionFlow = new FlowLayoutPanel { Dock = DockStyle.Fill, WrapContents = false };

        Button btnInspect = ThemeColors.CreatePrimaryButton("Inspect Details", 135, 32);
        btnInspect.Click += (_, _) => ShowSelectedTransactionDetails();

        Button btnConfirmGenuine = ThemeColors.CreateSecondaryButton("Confirm Genuine", 140, 32);
        btnConfirmGenuine.Click += (_, _) => UpdateSelectedRecordStatus("Confirmed Genuine");

        Button btnConfirmFraud = ThemeColors.CreateSecondaryButton("Confirm Fraud", 130, 32);
        btnConfirmFraud.Click += (_, _) => UpdateSelectedRecordStatus("Confirmed Fraud");

        Button btnFlagReview = ThemeColors.CreateSecondaryButton("Flag for Human Review", 165, 32);
        btnFlagReview.Click += (_, _) => UpdateSelectedRecordStatus("Flagged for Human Review");

        Button btnClearHistory = ThemeColors.CreateSecondaryButton("Clear History", 115, 32);
        btnClearHistory.Click += (_, _) =>
        {
            if (MessageBox.Show("Clear all stored transaction history?", "Confirm Clear",
                    MessageBoxButtons.YesNo, MessageBoxIcon.Question) == DialogResult.Yes)
            {
                _reviewRepository.ClearAll();
                _history.Clear();
                RefreshAllViews();
            }
        };

        actionFlow.Controls.AddRange(new Control[]
        {
            btnInspect, btnConfirmGenuine, btnConfirmFraud, btnFlagReview, btnClearHistory
        });
        actionBar.Controls.Add(actionFlow);
        root.Controls.Add(actionBar, 0, 2);

        page.Controls.Add(root);
        return page;
    }

    private void RefreshHistoryPage()
    {
        if (_historyGrid == null) return;

        string query = _txtHistorySearch.Text.Trim();
        string riskFilter = _cmbFilterRisk.SelectedItem?.ToString() ?? "All Risks";
        string statusFilter = _cmbFilterStatus.SelectedItem?.ToString() ?? "All Statuses";
        string modeFilter = _cmbFilterMode.SelectedItem?.ToString() ?? "All Modes";

        List<TransactionRecord> filtered = _history.Where(r =>
        {
            if (riskFilter != "All Risks" && !r.RiskLevel.Equals(riskFilter, StringComparison.OrdinalIgnoreCase))
                return false;
            if (statusFilter != "All Statuses" && !r.Status.Equals(statusFilter, StringComparison.OrdinalIgnoreCase))
                return false;
            if (modeFilter != "All Modes" && !r.PredictionMode.Equals(modeFilter, StringComparison.OrdinalIgnoreCase))
                return false;

            if (!string.IsNullOrEmpty(query))
            {
                bool match =
                    r.TransactionId.Contains(query, StringComparison.OrdinalIgnoreCase) ||
                    r.Details.Contains(query, StringComparison.OrdinalIgnoreCase) ||
                    r.Status.Contains(query, StringComparison.OrdinalIgnoreCase) ||
                    r.RecommendedAction.Contains(query, StringComparison.OrdinalIgnoreCase);
                if (!match) return false;
            }
            return true;
        }).ToList();

        BindGrid(_historyGrid, filtered);
        _lblHistoryCount.Text = $"Showing {filtered.Count:N0} of {_history.Count:N0} records";
    }

    private void UpdateSelectedRecordStatus(string newStatus)
    {
        if (_historyGrid.CurrentRow?.DataBoundItem is not TransactionRecord selected)
        {
            MessageBox.Show("Select a transaction row first.", "No Row Selected",
                MessageBoxButtons.OK, MessageBoxIcon.Information);
            return;
        }

        _reviewRepository.UpdateReviewStatus(selected.TransactionId, newStatus);
        ReloadHistoryFromDisk();
        RefreshAllViews();
    }

    private void ShowSelectedTransactionDetails()
    {
        if (_historyGrid.CurrentRow?.DataBoundItem is not TransactionRecord r)
        {
            MessageBox.Show("Select a transaction row to inspect.", "No Row Selected",
                MessageBoxButtons.OK, MessageBoxIcon.Information);
            return;
        }

        string indicators = r.DetectedIndicators.Count > 0
            ? string.Join("\n  • ", r.DetectedIndicators)
            : "None";
        string reasons = r.AssessmentReasons.Count > 0
            ? string.Join("\n  • ", r.AssessmentReasons)
            : "None";

        string summary =
            $"Transaction ID: {r.TransactionId}\n" +
            $"Timestamp: {r.Timestamp:yyyy-MM-dd HH:mm:ss}\n" +
            $"Amount: ${r.Amount:N2}   |   Time (sec): {r.Time:F0}\n" +
            $"Source: {r.Source}   |   Prediction Mode: {r.PredictionMode}\n" +
            $"Details: {r.Details}\n\n" +
            $"Model A Fraud Probability: {r.FraudProbability:P2}\n" +
            $"Model B Behavioural Score: {r.BehaviouralScore:P2}\n" +
            $"Model C Combined Score: {r.CombinedRiskScore:P2} ({r.RiskLevel})\n" +
            $"Status: {r.Status}\n" +
            $"Recommended Action: {r.RecommendedAction}\n\n" +
            $"Detected Indicators:\n  • {indicators}\n\n" +
            $"Assessment Reasons:\n  • {reasons}";

        MessageBox.Show(summary, $"Transaction Details — {r.TransactionId}",
            MessageBoxButtons.OK, MessageBoxIcon.Information);
    }

    private Control BuildReportsPage()
    {
        var page = new Panel
        {
            Dock = DockStyle.Fill,
            Padding = new Padding(16),
            BackColor = ThemeColors.ContentBackground
        };

        var root = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 1,
            RowCount = 3
        };
        root.RowStyles.Add(new RowStyle(SizeType.Absolute, 126f));
        root.RowStyles.Add(new RowStyle(SizeType.Percent, 100f));
        root.RowStyles.Add(new RowStyle(SizeType.Absolute, 58f));

        // Summary KPI strip
        var kpiRow = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 4, RowCount = 1 };
        for (int i = 0; i < 4; i++) kpiRow.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 25f));

        _lblReportTotal = CreateKpiCard(kpiRow, 0, "TOTAL ANALYZED", ThemeColors.HeaderNavy, "Stored in JSON repository");
        _lblReportGenuine = CreateKpiCard(kpiRow, 1, "GENUINE / LOW-RISK", ThemeColors.LowRiskGreen, "Approved or Confirmed Genuine");
        _lblReportFraud = CreateKpiCard(kpiRow, 2, "FRAUD / FLAGGED", ThemeColors.HighRiskRed, "Flagged for Review or Confirmed Fraud");
        _lblReportRiskDist = CreateKpiCard(kpiRow, 3, "HIGH-RISK SHARE", ThemeColors.MediumRiskAmber, "Percentage classified HIGH risk");
        root.Controls.Add(kpiRow, 0, 0);

        // Charts
        var chartRow = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 2, RowCount = 1 };
        chartRow.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50f));
        chartRow.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50f));

        _reportDonutChart = new DonutChartControl { Dock = DockStyle.Fill, Margin = new Padding(4) };
        _reportBarChart = new BarChartControl { Dock = DockStyle.Fill, Margin = new Padding(4) };
        chartRow.Controls.Add(_reportDonutChart, 0, 0);
        chartRow.Controls.Add(_reportBarChart, 1, 0);
        root.Controls.Add(chartRow, 0, 1);

        // Export footer
        Panel exportCard = ThemeColors.CreateCard(new Padding(14, 10, 14, 10));
        exportCard.Dock = DockStyle.Fill;

        var lblExportNote = new Label
        {
            Text = "Export complete analyzed transaction history (including Model A, B, C scores, risk levels, and review statuses) to CSV.",
            Font = ThemeColors.FontBody,
            ForeColor = ThemeColors.TextSecondary,
            Dock = DockStyle.Left,
            AutoSize = true,
            Padding = new Padding(0, 6, 0, 0)
        };
        Button btnExportCsv = ThemeColors.CreatePrimaryButton("Export Transaction History to CSV", 250, 34);
        btnExportCsv.Dock = DockStyle.Right;
        btnExportCsv.Click += OnExportCsvClicked;

        exportCard.Controls.Add(lblExportNote);
        exportCard.Controls.Add(btnExportCsv);
        root.Controls.Add(exportCard, 0, 2);

        page.Controls.Add(root);
        return page;
    }

    private void RefreshReportsPage()
    {
        if (_lblReportTotal == null) return;

        int total = _history.Count;
        int fraudOrFlagged = _history.Count(r =>
            r.Status.Equals("Confirmed Fraud", StringComparison.OrdinalIgnoreCase) ||
            r.Status.Equals("Flagged for Human Review", StringComparison.OrdinalIgnoreCase));
        int genuine = total - fraudOrFlagged;

        int low = _history.Count(r => r.RiskLevel.Equals("LOW", StringComparison.OrdinalIgnoreCase));
        int med = _history.Count(r => r.RiskLevel.Equals("MEDIUM", StringComparison.OrdinalIgnoreCase));
        int high = _history.Count(r => r.RiskLevel.Equals("HIGH", StringComparison.OrdinalIgnoreCase));
        double highPct = total > 0 ? (double)high / total * 100.0 : 0.0;

        _lblReportTotal.Text = total.ToString("N0");
        _lblReportGenuine.Text = genuine.ToString("N0");
        _lblReportFraud.Text = fraudOrFlagged.ToString("N0");
        _lblReportRiskDist.Text = $"{highPct:F1}%";

        _reportDonutChart.SetData(
            "Genuine vs. Fraudulent / Flagged Transactions",
            $"{total}\nAnalyzed",
            [
                new ChartSlice("Genuine / Cleared", genuine, ThemeColors.LowRiskGreen),
                new ChartSlice("Fraud / Flagged", fraudOrFlagged, ThemeColors.HighRiskRed)
            ]);

        _reportBarChart.SetData(
            "Risk-Level Distribution (Transaction Count)",
            [
                new ChartSlice("LOW", low, ThemeColors.LowRiskGreen),
                new ChartSlice("MEDIUM", med, ThemeColors.MediumRiskAmber),
                new ChartSlice("HIGH", high, ThemeColors.HighRiskRed)
            ],
            isPercentageScale: false);
    }

    private void OnExportCsvClicked(object? sender, EventArgs e)
    {
        if (_history.Count == 0)
        {
            MessageBox.Show("There are no transactions to export yet.", "Empty History",
                MessageBoxButtons.OK, MessageBoxIcon.Information);
            return;
        }

        using var dialog = new SaveFileDialog
        {
            Title = "Export Transaction History to CSV",
            Filter = "CSV Files (*.csv)|*.csv",
            FileName = $"fraud_report_{DateTime.Now:yyyyMMdd_HHmm}.csv",
            InitialDirectory = AppPaths.DataDirectory
        };

        if (dialog.ShowDialog(this) != DialogResult.OK)
        {
            return;
        }

        try
        {
            _csvLoader.ExportHistoryToCsv(dialog.FileName, _history);
            MessageBox.Show($"Exported {_history.Count:N0} transaction(s) to:\n{dialog.FileName}",
                "CSV Export Complete", MessageBoxButtons.OK, MessageBoxIcon.Information);
        }
        catch (Exception ex)
        {
            MessageBox.Show($"Export failed: {ex.Message}", "Export Error",
                MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
    }

    private Control BuildSettingsPage()
    {
        var page = new Panel
        {
            Dock = DockStyle.Fill,
            AutoScroll = true,
            Padding = new Padding(16),
            BackColor = ThemeColors.ContentBackground
        };

        Panel card = ThemeColors.CreateCard(new Padding(20));
        card.Dock = DockStyle.Top;
        card.Height = 560;

        var layout = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 2,
            AutoScroll = true
        };
        layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 55f));
        layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 45f));

        var title = new Label
        {
            Text = "Configurable Risk Engine (Model C) & Behavioural Thresholds (Model B)",
            Font = ThemeColors.FontSection,
            ForeColor = ThemeColors.TextPrimary,
            AutoSize = true,
            Margin = new Padding(0, 0, 0, 12)
        };
        layout.Controls.Add(title, 0, 0);
        layout.SetColumnSpan(title, 2);

        _numWeightA = AddSettingNumeric(layout, "Model A Weight (ML.NET / Demo Score):", 0.00m, 1.00m, 0.05m, 2);
        _numWeightB = AddSettingNumeric(layout, "Model B Weight (Behavioural Score):", 0.00m, 1.00m, 0.05m, 2);
        _numLowThreshold = AddSettingNumeric(layout, "LOW Risk Upper Threshold (< value = LOW):", 0.05m, 0.90m, 0.05m, 2);
        _numHighThreshold = AddSettingNumeric(layout, "HIGH Risk Lower Threshold (>= value = HIGH):", 0.10m, 0.95m, 0.05m, 2);
        _numHighAmount = AddSettingNumeric(layout, "Elevated Transaction Amount Threshold ($):", 100m, 500000m, 500m, 0);
        _numVeryHighAmount = AddSettingNumeric(layout, "Very High Transaction Amount Threshold ($):", 500m, 1000000m, 1000m, 0);
        _numMicroThreshold = AddSettingNumeric(layout, "Micro-Probe Amount Threshold ($):", 0m, 100m, 0.50m, 2);
        _numRepeatWindow = AddSettingNumeric(layout, "Repeated Transaction Window (minutes):", 1m, 1440m, 5m, 0);
        _numBurstWindow = AddSettingNumeric(layout, "Velocity Burst Window (minutes):", 1m, 240m, 5m, 0);
        _numBurstCount = AddSettingNumeric(layout, "Velocity Burst Count Threshold:", 2m, 100m, 1m, 0);

        _chkAutoSave = new CheckBox
        {
            Text = "Automatically save analyzed transactions to local JSON history",
            AutoSize = true,
            Font = ThemeColors.FontBody,
            Margin = new Padding(0, 10, 0, 10)
        };
        layout.Controls.Add(_chkAutoSave);
        layout.SetColumnSpan(_chkAutoSave, 2);

        var btnFlow = new FlowLayoutPanel { AutoSize = true, Dock = DockStyle.Top, Margin = new Padding(0, 6, 0, 8) };
        Button btnSave = ThemeColors.CreatePrimaryButton("Save Settings", 150, 36);
        btnSave.Click += OnSaveSettingsClicked;

        Button btnReset = ThemeColors.CreateSecondaryButton("Reset Defaults", 145, 36);
        btnReset.Click += (_, _) =>
        {
            _config = RiskConfiguration.CreateDefault();
            _settingsRepository.Save(_config);
            RefreshAllViews();
            _lblSettingsMessage.ForeColor = ThemeColors.LowRiskGreen;
            _lblSettingsMessage.Text = "Restored default prototype configuration (0.70 / 0.30 weights, 0.30 / 0.70 thresholds).";
        };
        btnFlow.Controls.AddRange(new Control[] { btnSave, btnReset });
        layout.Controls.Add(btnFlow);
        layout.SetColumnSpan(btnFlow, 2);

        _lblSettingsMessage = new Label
        {
            AutoSize = true,
            Font = ThemeColors.FontBody,
            ForeColor = ThemeColors.TextSecondary
        };
        layout.Controls.Add(_lblSettingsMessage);
        layout.SetColumnSpan(_lblSettingsMessage, 2);

        card.Controls.Add(layout);
        page.Controls.Add(card);
        return page;
    }

    private static NumericUpDown AddSettingNumeric(
        TableLayoutPanel layout,
        string labelText,
        decimal min,
        decimal max,
        decimal increment,
        int decimalPlaces)
    {
        var lbl = new Label
        {
            Text = labelText,
            Font = ThemeColors.FontBody,
            ForeColor = ThemeColors.TextPrimary,
            AutoSize = true,
            Padding = new Padding(0, 6, 0, 4)
        };
        var num = new NumericUpDown
        {
            Minimum = min,
            Maximum = max,
            Increment = increment,
            DecimalPlaces = decimalPlaces,
            Width = 140,
            Font = ThemeColors.FontBody,
            Margin = new Padding(0, 2, 0, 6)
        };
        layout.Controls.Add(lbl);
        layout.Controls.Add(num);
        return num;
    }

    private void RefreshSettingsInputs()
    {
        if (_numWeightA == null) return;

        _numWeightA.Value = Math.Clamp((decimal)_config.ModelAWeight, _numWeightA.Minimum, _numWeightA.Maximum);
        _numWeightB.Value = Math.Clamp((decimal)_config.ModelBWeight, _numWeightB.Minimum, _numWeightB.Maximum);
        _numLowThreshold.Value = Math.Clamp((decimal)_config.LowThreshold, _numLowThreshold.Minimum, _numLowThreshold.Maximum);
        _numHighThreshold.Value = Math.Clamp((decimal)_config.HighThreshold, _numHighThreshold.Minimum, _numHighThreshold.Maximum);
        _numHighAmount.Value = Math.Clamp((decimal)_config.HighAmountThreshold, _numHighAmount.Minimum, _numHighAmount.Maximum);
        _numVeryHighAmount.Value = Math.Clamp((decimal)_config.VeryHighAmountThreshold, _numVeryHighAmount.Minimum, _numVeryHighAmount.Maximum);
        _numMicroThreshold.Value = Math.Clamp((decimal)_config.MicroTransactionThreshold, _numMicroThreshold.Minimum, _numMicroThreshold.Maximum);
        _numRepeatWindow.Value = Math.Clamp(_config.RepeatedTransactionWindowMinutes, (int)_numRepeatWindow.Minimum, (int)_numRepeatWindow.Maximum);
        _numBurstWindow.Value = Math.Clamp(_config.BurstWindowMinutes, (int)_numBurstWindow.Minimum, (int)_numBurstWindow.Maximum);
        _numBurstCount.Value = Math.Clamp(_config.BurstCountThreshold, (int)_numBurstCount.Minimum, (int)_numBurstCount.Maximum);
        _chkAutoSave.Checked = _config.AutoSaveAnalyzedTransactions;
    }

    private void OnSaveSettingsClicked(object? sender, EventArgs e)
    {
        RiskConfiguration candidate = _config.Clone();
        candidate.ModelAWeight = (double)_numWeightA.Value;
        candidate.ModelBWeight = (double)_numWeightB.Value;
        candidate.LowThreshold = (double)_numLowThreshold.Value;
        candidate.HighThreshold = (double)_numHighThreshold.Value;
        candidate.HighAmountThreshold = (double)_numHighAmount.Value;
        candidate.VeryHighAmountThreshold = (double)_numVeryHighAmount.Value;
        candidate.MicroTransactionThreshold = (double)_numMicroThreshold.Value;
        candidate.RepeatedTransactionWindowMinutes = (int)_numRepeatWindow.Value;
        candidate.BurstWindowMinutes = (int)_numBurstWindow.Value;
        candidate.BurstCountThreshold = (int)_numBurstCount.Value;
        candidate.AutoSaveAnalyzedTransactions = _chkAutoSave.Checked;

        ValidationResult validation = _validationService.ValidateConfiguration(candidate);
        if (!validation.IsValid)
        {
            _lblSettingsMessage.ForeColor = ThemeColors.HighRiskRed;
            _lblSettingsMessage.Text = string.Join(" | ", validation.Errors);
            return;
        }

        _config = candidate;
        _settingsRepository.Save(_config);
        _lblSettingsMessage.ForeColor = ThemeColors.LowRiskGreen;
        _lblSettingsMessage.Text = "Settings saved successfully.";
        RefreshAllViews();
    }

    private void BrowseCsvInto(TextBox target)
    {
        using var dialog = new OpenFileDialog
        {
            Title = "Select Kaggle Credit Card Fraud CSV Dataset",
            Filter = "CSV Files (*.csv)|*.csv|All Files (*.*)|*.*",
            InitialDirectory = AppPaths.DatasetDirectory
        };
        if (dialog.ShowDialog(this) == DialogResult.OK)
        {
            target.Text = dialog.FileName;
        }
    }

    protected override void OnFormClosed(FormClosedEventArgs e)
    {
        _predictionService.Dispose();
        base.OnFormClosed(e);
    }
}
