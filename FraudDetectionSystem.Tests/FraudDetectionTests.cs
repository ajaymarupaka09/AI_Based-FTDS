using System.Globalization;
using System.Text;
using FraudDetectionSystem.Data;
using FraudDetectionSystem.Models;
using FraudDetectionSystem.Services;
using Xunit;

namespace FraudDetectionSystem.Tests;

public class FraudDetectionTests : IDisposable
{
    private readonly string _tempDir;

    public FraudDetectionTests()
    {
        _tempDir = Path.Combine(Path.GetTempPath(), $"ftds_tests_{Guid.NewGuid():N}");
        Directory.CreateDirectory(_tempDir);
    }

    public void Dispose()
    {
        try
        {
            if (Directory.Exists(_tempDir))
            {
                Directory.Delete(_tempDir, recursive: true);
            }
        }
        catch
        {
            // Ignore cleanup lock in temp dir
        }
    }

    [Fact]
    public void DataValidationService_ValidatesManualInputAndConfig()
    {
        var validator = new DataValidationService();

        ValidationResult bad = validator.ValidateManualInput(
            "!", "-50", "100", allowNonPositiveAmountForRuleTesting: false, out _, out _);
        Assert.False(bad.IsValid);
        Assert.True(bad.Errors.Count >= 2);

        ValidationResult allowedNegativeTest = validator.ValidateManualInput(
            "TXN-101", "-50", "100", allowNonPositiveAmountForRuleTesting: true, out float amt, out float time);
        Assert.True(allowedNegativeTest.IsValid);
        Assert.Equal(-50f, amt);
        Assert.Equal(100f, time);
        Assert.Single(allowedNegativeTest.Warnings);

        RiskConfiguration badConfig = RiskConfiguration.CreateDefault();
        badConfig.ModelAWeight = 0.80;
        badConfig.ModelBWeight = 0.40;
        Assert.False(validator.ValidateConfiguration(badConfig).IsValid);
        Assert.True(validator.ValidateConfiguration(RiskConfiguration.CreateDefault()).IsValid);
    }

    [Fact]
    public void BehaviourAnalyzer_FlagsNegativeAmountRepeatedAndBurstPatterns()
    {
        var analyzer = new BehaviourAnalyzer();
        var config = RiskConfiguration.CreateDefault();
        DateTime now = DateTime.Now;

        var negativeTx = new TransactionRecord { TransactionId = "NEG-1", Amount = -25f, Time = 40000f, Timestamp = now };
        BehaviourAnalysisResult negResult = analyzer.Analyze(negativeTx, Array.Empty<TransactionRecord>(), config);
        Assert.True(negResult.Score >= 0.50);
        Assert.Contains(negResult.Indicators, i => i.Contains("Invalid or non-positive", StringComparison.OrdinalIgnoreCase));

        var history = new List<TransactionRecord>
        {
            new() { TransactionId = "H1", Amount = 1.00f, Timestamp = now.AddMinutes(-8) },
            new() { TransactionId = "H2", Amount = 6000f, Timestamp = now.AddMinutes(-6) },
            new() { TransactionId = "H3", Amount = 6000f, Timestamp = now.AddMinutes(-4) },
            new() { TransactionId = "H4", Amount = 250f, Timestamp = now.AddMinutes(-2) }
        };

        var current = new TransactionRecord
        {
            TransactionId = "CURR-1",
            Amount = 6000f,
            Time = 7200f, // 02:00 AM off-hours
            Timestamp = now
        };

        BehaviourAnalysisResult patternResult = analyzer.Analyze(current, history, config);
        Assert.True(patternResult.Score >= 0.70);
        Assert.Contains(patternResult.Indicators, i => i.Contains("Repeated identical amount", StringComparison.OrdinalIgnoreCase));
        Assert.Contains(patternResult.Indicators, i => i.Contains("velocity burst", StringComparison.OrdinalIgnoreCase));
        Assert.Contains(patternResult.Indicators, i => i.Contains("micro-transaction probing", StringComparison.OrdinalIgnoreCase));
    }

    [Fact]
    public void FraudPredictionService_UsesDemoModeWhenMissingAndTrainsAndIgnoresClassWhenPredicting()
    {
        string missingModel = Path.Combine(_tempDir, "does_not_exist.zip");
        using var service = new FraudPredictionService();
        Assert.False(service.TryLoadSavedModel(missingModel));
        Assert.False(service.IsTrainedModelLoaded);

        var sampleTx = new TransactionRecord { TransactionId = "T1", Amount = 150f, Time = 45000f };
        ModelAPrediction demoPred = service.Predict(sampleTx);
        Assert.True(demoPred.IsDemoMode);
        Assert.Contains("DEMO MODE", demoPred.SourceLabel);

        // Create a temporary Kaggle-format CSV (40 genuine, 20 fraud)
        string csvPath = Path.Combine(_tempDir, "sample_kaggle.csv");
        WriteSyntheticKaggleSchemaCsv(csvPath, genuineRows: 40, fraudRows: 20);

        string savedModelPath = Path.Combine(_tempDir, "model.zip");
        TrainingOutcome outcome = service.TrainFromCsv(csvPath, savedModelPath);
        Assert.True(outcome.Success, outcome.ErrorMessage);
        Assert.True(File.Exists(savedModelPath));
        Assert.True(service.IsTrainedModelLoaded);
        Assert.NotNull(outcome.Status?.TestAccuracy);

        // Verify Class is NEVER used as prediction input
        var txClass0 = new TransactionRecord { TransactionId = "P1", Amount = 18000f, Time = 5000f, V1 = -5f, V14 = -6f, Class = 0 };
        var txClass1 = new TransactionRecord { TransactionId = "P1", Amount = 18000f, Time = 5000f, V1 = -5f, V14 = -6f, Class = 1 };

        ModelAPrediction pred0 = service.Predict(txClass0);
        ModelAPrediction pred1 = service.Predict(txClass1);
        Assert.False(pred0.IsDemoMode);
        Assert.Equal(pred0.FraudProbability, pred1.FraudProbability, precision: 6);

        // Reload saved model in a fresh service instance
        using var reloadedService = new FraudPredictionService();
        Assert.True(reloadedService.TryLoadSavedModel(savedModelPath));
        ModelAPrediction reloadedPred = reloadedService.Predict(txClass0);
        Assert.False(reloadedPred.IsDemoMode);
        Assert.Equal(pred0.FraudProbability, reloadedPred.FraudProbability, precision: 6);
    }

    [Fact]
    public void RiskEngine_CombinesModelsAndFlagsHighRiskForHumanReview()
    {
        using var predictionService = new FraudPredictionService();
        predictionService.SwitchToDemoMode();
        var analyzer = new BehaviourAnalyzer();
        var engine = new RiskEngine(predictionService, analyzer);
        var config = RiskConfiguration.CreateDefault();

        var highRiskTx = SampleTransactionsProvider.CreateHighRiskPreset();
        PredictionResult result = engine.Evaluate(highRiskTx, Array.Empty<TransactionRecord>(), config);

        double expected = Math.Clamp((0.70 * result.ModelAScore) + (0.30 * result.ModelBScore), 0.0, 1.0);
        Assert.Equal(expected, result.CombinedRiskScore, precision: 5);
        Assert.Equal("HIGH", result.RiskCategory);
        Assert.Contains("Human Review", result.RecommendedAction, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("Do Not Auto-Block", result.RecommendedAction, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void CsvDataLoader_And_ReviewRepository_HandleErrorsAndExports()
    {
        var loader = new CsvDataLoader();

        // Missing file check
        CsvLoadResult missing = loader.LoadKaggleCsv(Path.Combine(_tempDir, "missing.csv"));
        Assert.False(missing.Success);

        // Invalid schema check
        string badCsv = Path.Combine(_tempDir, "bad_schema.csv");
        File.WriteAllText(badCsv, "ColA,ColB\n1,2\n");
        CsvLoadResult invalidSchema = loader.LoadKaggleCsv(badCsv);
        Assert.False(invalidSchema.Success);
        Assert.Contains("Missing required columns", invalidSchema.ErrorMessage);

        // ReviewRepository persistence + CSV export
        string jsonPath = Path.Combine(_tempDir, "history.json");
        var repo = new ReviewRepository(jsonPath);
        var tx = new TransactionRecord
        {
            TransactionId = "TX-900",
            Amount = 420.50f,
            Time = 32000f,
            FraudProbability = 0.12,
            BehaviouralScore = 0.0,
            CombinedRiskScore = 0.084,
            RiskLevel = "LOW",
            Status = "Approved",
            Details = "Test \"quoted\", comma detail"
        };

        Assert.True(repo.AddTransaction(tx));
        Assert.Single(repo.LoadAll());
        Assert.True(repo.UpdateReviewStatus("TX-900", "Confirmed Genuine"));
        Assert.Equal("Confirmed Genuine", repo.LoadAll()[0].Status);

        string exportPath = Path.Combine(_tempDir, "export.csv");
        loader.ExportHistoryToCsv(exportPath, repo.LoadAll());
        string exportedText = File.ReadAllText(exportPath);
        Assert.Contains("\"TX-900\"", exportedText);
        Assert.Contains("\"Test \"\"quoted\"\", comma detail\"", exportedText);
    }

    private static void WriteSyntheticKaggleSchemaCsv(string path, int genuineRows, int fraudRows)
    {
        var sb = new StringBuilder();
        sb.Append("Time");
        for (int i = 1; i <= 28; i++) sb.Append($",V{i}");
        sb.AppendLine(",Amount,Class");

        var rng = new Random(42);
        for (int r = 0; r < genuineRows; r++)
        {
            sb.Append((10000 + r * 120).ToString(CultureInfo.InvariantCulture));
            for (int v = 1; v <= 28; v++)
            {
                double val = (rng.NextDouble() - 0.5) * 1.2;
                sb.Append(',').Append(val.ToString("F4", CultureInfo.InvariantCulture));
            }
            double amt = 10 + rng.NextDouble() * 200;
            sb.Append(',').Append(amt.ToString("F2", CultureInfo.InvariantCulture));
            sb.AppendLine(",\"0\"");
        }

        for (int r = 0; r < fraudRows; r++)
        {
            sb.Append((5000 + r * 90).ToString(CultureInfo.InvariantCulture));
            for (int v = 1; v <= 28; v++)
            {
                double val = v is 1 or 3 or 10 or 12 or 14 or 17
                    ? -4.5 - rng.NextDouble() * 2.5
                    : (rng.NextDouble() - 0.5) * 2.0;
                sb.Append(',').Append(val.ToString("F4", CultureInfo.InvariantCulture));
            }
            double amt = 4000 + rng.NextDouble() * 12000;
            sb.Append(',').Append(amt.ToString("F2", CultureInfo.InvariantCulture));
            sb.AppendLine(",\"1\"");
        }

        File.WriteAllText(path, sb.ToString());
    }
}
