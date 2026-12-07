using System.Text.Json;
using FraudDetectionSystem.Data;
using FraudDetectionSystem.Models;
using Microsoft.ML;
using Microsoft.ML.Data;

namespace FraudDetectionSystem.Services;

/// <summary>
/// Model A: ML.NET binary classification service supporting the Kaggle Credit Card Fraud Detection
/// schema (Time, V1-V28, Amount; Class used strictly as training label).
/// Falls back to a clearly labelled Demo Mode when no trained model is available.
/// </summary>
public class FraudPredictionService : IDisposable
{
    private static readonly string[] FeatureColumns =
    [
        "Time",
        "V1", "V2", "V3", "V4", "V5", "V6", "V7", "V8", "V9", "V10",
        "V11", "V12", "V13", "V14", "V15", "V16", "V17", "V18", "V19", "V20",
        "V21", "V22", "V23", "V24", "V25", "V26", "V27", "V28",
        "Amount"
    ];

    private readonly MLContext _mlContext = new(seed: 42);
    private readonly object _modelLock = new();
    private ITransformer? _trainedModel;
    private PredictionEngine<ModelPredictionInput, ModelOutput>? _predictionEngine;
    private ModelStatusInfo _status = new();

    public ModelStatusInfo Status
    {
        get
        {
            lock (_modelLock)
            {
                return _status;
            }
        }
    }

    public bool IsTrainedModelLoaded
    {
        get
        {
            lock (_modelLock)
            {
                return _trainedModel != null && _predictionEngine != null;
            }
        }
    }

    public bool TryLoadSavedModel(string? modelPath = null)
    {
        string resolvedPath = AppPaths.ResolvePath(modelPath ?? AppPaths.DefaultModelFile);
        string metaPath = Path.ChangeExtension(resolvedPath, ".meta.json");

        lock (_modelLock)
        {
            if (!File.Exists(resolvedPath))
            {
                ResetToDemoMode($"No saved model found at '{resolvedPath}'. Running in Demo Mode.");
                return false;
            }

            try
            {
                ITransformer loadedModel = _mlContext.Model.Load(resolvedPath, out _);
                PredictionEngine<ModelPredictionInput, ModelOutput> engine =
                    _mlContext.Model.CreatePredictionEngine<ModelPredictionInput, ModelOutput>(loadedModel);

                DisposeEngineUnsafe();
                _trainedModel = loadedModel;
                _predictionEngine = engine;

                ModelStatusInfo? meta = null;
                if (File.Exists(metaPath))
                {
                    try
                    {
                        string metaJson = File.ReadAllText(metaPath);
                        meta = JsonSerializer.Deserialize<ModelStatusInfo>(metaJson);
                    }
                    catch
                    {
                        meta = null;
                    }
                }

                _status = meta ?? new ModelStatusInfo();
                _status.IsTrainedModelLoaded = true;
                _status.ModeLabel = "Trained ML.NET Model";
                _status.ModelFilePath = resolvedPath;
                if (string.IsNullOrWhiteSpace(_status.AlgorithmName) ||
                    _status.AlgorithmName.Contains("Demo", StringComparison.OrdinalIgnoreCase))
                {
                    _status.AlgorithmName = "SdcaLogisticRegression (ML.NET)";
                }

                _status.StatusMessage = $"Loaded trained ML.NET model from '{Path.GetFileName(resolvedPath)}'.";
                return true;
            }
            catch (Exception ex)
            {
                ResetToDemoMode($"Failed to load saved model ({ex.Message}). Running in Demo Mode.");
                return false;
            }
        }
    }

    public TrainingOutcome TrainFromCsv(
        string csvPath,
        string? saveModelPath = null,
        int? maxRows = null,
        IProgress<string>? statusProgress = null,
        CancellationToken cancellationToken = default)
    {
        var loader = new CsvDataLoader();
        statusProgress?.Report("Loading and validating CSV dataset...");

        var rowProgress = new Progress<int>(count =>
            statusProgress?.Report($"Parsed {count:N0} CSV rows..."));

        CsvLoadResult loadResult = loader.LoadKaggleCsv(
            csvPath,
            requireClassLabel: true,
            maxRows: maxRows,
            progress: rowProgress,
            cancellationToken: cancellationToken);

        if (!loadResult.Success)
        {
            return TrainingOutcome.Fail(loadResult.ErrorMessage ?? "Failed to load CSV dataset.");
        }

        statusProgress?.Report(
            $"Loaded {loadResult.Records.Count:N0} valid rows ({loadResult.GenuineCount:N0} genuine, {loadResult.FraudCount:N0} fraud). Training ML.NET model...");

        return TrainFromRecords(
            loadResult.Records,
            Path.GetFileName(csvPath),
            saveModelPath,
            loadResult.Warnings,
            cancellationToken);
    }

    public TrainingOutcome TrainFromRecords(
        IReadOnlyList<TransactionRecord> records,
        string? datasetName = null,
        string? saveModelPath = null,
        IReadOnlyList<string>? priorWarnings = null,
        CancellationToken cancellationToken = default)
    {
        if (records == null || records.Count < 20)
        {
            return TrainingOutcome.Fail("At least 20 valid labelled records are required to split and train the ML.NET model.");
        }

        List<ModelTrainingInput> trainingInputs = records
            .Where(r => r.Class is 0 or 1)
            .Select(ToTrainingInput)
            .ToList();

        int fraudCount = trainingInputs.Count(r => r.Label);
        int genuineCount = trainingInputs.Count - fraudCount;

        if (fraudCount < 2 || genuineCount < 2)
        {
            return TrainingOutcome.Fail(
                $"Dataset must contain at least 2 genuine (Class=0) and 2 fraudulent (Class=1) records. Found {genuineCount} genuine and {fraudCount} fraud.");
        }

        cancellationToken.ThrowIfCancellationRequested();

        try
        {
            IDataView fullData = _mlContext.Data.LoadFromEnumerable(trainingInputs);
            DataOperationsCatalog.TrainTestData split = _mlContext.Data.TrainTestSplit(fullData, testFraction: 0.2, seed: 42);

            var pipeline = _mlContext.Transforms.Concatenate("Features", FeatureColumns)
                .Append(_mlContext.Transforms.NormalizeMeanVariance("Features"))
                .Append(_mlContext.BinaryClassification.Trainers.SdcaLogisticRegression(
                    labelColumnName: nameof(ModelTrainingInput.Label),
                    featureColumnName: "Features",
                    maximumNumberOfIterations: 100));

            ITransformer trained = pipeline.Fit(split.TrainSet);
            cancellationToken.ThrowIfCancellationRequested();

            IDataView testPredictions = trained.Transform(split.TestSet);
            CalibratedBinaryClassificationMetrics metrics = _mlContext.BinaryClassification.Evaluate(
                testPredictions,
                labelColumnName: nameof(ModelTrainingInput.Label));

            int trainCount = (int)Math.Round(trainingInputs.Count * 0.8);
            int testCount = trainingInputs.Count - trainCount;

            string resolvedModelPath = AppPaths.ResolvePath(saveModelPath ?? AppPaths.DefaultModelFile);
            string? modelDir = Path.GetDirectoryName(resolvedModelPath);
            if (!string.IsNullOrEmpty(modelDir))
            {
                Directory.CreateDirectory(modelDir);
            }

            _mlContext.Model.Save(trained, split.TrainSet.Schema, resolvedModelPath);

            var newStatus = new ModelStatusInfo
            {
                IsTrainedModelLoaded = true,
                ModeLabel = "Trained ML.NET Model",
                AlgorithmName = "SdcaLogisticRegression (ML.NET)",
                ModelFilePath = resolvedModelPath,
                TrainedAtUtc = DateTime.UtcNow,
                DatasetFileName = datasetName ?? "Dataset",
                TotalRowsLoaded = trainingInputs.Count,
                TrainingRowCount = trainCount,
                TestRowCount = testCount,
                GenuineCount = genuineCount,
                FraudCount = fraudCount,
                TestAccuracy = SanitizeMetric(metrics.Accuracy),
                TestAreaUnderRocCurve = SanitizeMetric(metrics.AreaUnderRocCurve),
                TestF1Score = SanitizeMetric(metrics.F1Score),
                TestPositivePrecision = SanitizeMetric(metrics.PositivePrecision),
                TestPositiveRecall = SanitizeMetric(metrics.PositiveRecall),
                StatusMessage = $"Trained ML.NET model saved to '{Path.GetFileName(resolvedModelPath)}'."
            };

            string metaPath = Path.ChangeExtension(resolvedModelPath, ".meta.json");
            File.WriteAllText(metaPath, JsonSerializer.Serialize(newStatus, new JsonSerializerOptions { WriteIndented = true }));

            PredictionEngine<ModelPredictionInput, ModelOutput> engine =
                _mlContext.Model.CreatePredictionEngine<ModelPredictionInput, ModelOutput>(trained);

            lock (_modelLock)
            {
                DisposeEngineUnsafe();
                _trainedModel = trained;
                _predictionEngine = engine;
                _status = newStatus;
            }

            return TrainingOutcome.Ok(newStatus, priorWarnings);
        }
        catch (OperationCanceledException)
        {
            return TrainingOutcome.Fail("Model training was cancelled.");
        }
        catch (Exception ex)
        {
            return TrainingOutcome.Fail($"ML.NET training failed: {ex.Message}");
        }
    }

    public void SwitchToDemoMode()
    {
        lock (_modelLock)
        {
            ResetToDemoMode("Switched to Demo Mode manually. Predictions use heuristic estimation, not a trained ML.NET model.");
        }
    }

    /// <summary>
    /// Predicts fraud probability using the trained ML.NET model if loaded, or clearly labelled Demo Mode otherwise.
    /// TransactionRecord.Class is NEVER used as a prediction input.
    /// </summary>
    public ModelAPrediction Predict(TransactionRecord record)
    {
        lock (_modelLock)
        {
            if (_predictionEngine != null)
            {
                try
                {
                    ModelPredictionInput input = ToPredictionInput(record);
                    ModelOutput output = _predictionEngine.Predict(input);
                    double prob = ClampProbability(output.Probability);
                    return new ModelAPrediction
                    {
                        FraudProbability = prob,
                        PredictedFraud = output.PredictedLabel,
                        IsDemoMode = false,
                        SourceLabel = "Trained ML.NET Model"
                    };
                }
                catch
                {
                    // Fall back cleanly rather than crashing if an unexpected runtime error occurs.
                }
            }
        }

        double demoProb = ComputeDemoFallbackProbability(record);
        return new ModelAPrediction
        {
            FraudProbability = demoProb,
            PredictedFraud = demoProb >= 0.50,
            IsDemoMode = true,
            SourceLabel = "DEMO MODE (Heuristic Fallback — No Trained Model)"
        };
    }

    private static double ComputeDemoFallbackProbability(TransactionRecord record)
    {
        // Deterministic illustrative demo estimate ONLY when no trained ML.NET model exists.
        // Never misreported as a trained ML model output.
        double score = 0.08;

        if (record.Amount <= 0f)
        {
            score += 0.35;
        }
        else if (record.Amount >= 15000f)
        {
            score += 0.42;
        }
        else if (record.Amount >= 5000f)
        {
            score += 0.25;
        }
        else if (record.Amount <= 2.0f)
        {
            score += 0.16;
        }

        if (record.HasPcaFeatures)
        {
            float[] pca = record.GetPcaFeatures();
            double sumSquares = 0;
            for (int i = 0; i < pca.Length; i++)
            {
                sumSquares += pca[i] * pca[i];
            }

            double rms = Math.Sqrt(sumSquares / pca.Length);
            // Extreme PCA magnitudes in standardized space increase heuristic demo anomaly score.
            score += Math.Min(0.45, rms * 0.08);
        }

        return ClampProbability(score);
    }

    private static ModelTrainingInput ToTrainingInput(TransactionRecord r) => new()
    {
        Time = r.Time,
        V1 = r.V1, V2 = r.V2, V3 = r.V3, V4 = r.V4, V5 = r.V5,
        V6 = r.V6, V7 = r.V7, V8 = r.V8, V9 = r.V9, V10 = r.V10,
        V11 = r.V11, V12 = r.V12, V13 = r.V13, V14 = r.V14, V15 = r.V15,
        V16 = r.V16, V17 = r.V17, V18 = r.V18, V19 = r.V19, V20 = r.V20,
        V21 = r.V21, V22 = r.V22, V23 = r.V23, V24 = r.V24, V25 = r.V25,
        V26 = r.V26, V27 = r.V27, V28 = r.V28,
        Amount = r.Amount,
        Label = r.Class == 1
    };

    private static ModelPredictionInput ToPredictionInput(TransactionRecord r) => new()
    {
        Time = r.Time,
        V1 = r.V1, V2 = r.V2, V3 = r.V3, V4 = r.V4, V5 = r.V5,
        V6 = r.V6, V7 = r.V7, V8 = r.V8, V9 = r.V9, V10 = r.V10,
        V11 = r.V11, V12 = r.V12, V13 = r.V13, V14 = r.V14, V15 = r.V15,
        V16 = r.V16, V17 = r.V17, V18 = r.V18, V19 = r.V19, V20 = r.V20,
        V21 = r.V21, V22 = r.V22, V23 = r.V23, V24 = r.V24, V25 = r.V25,
        V26 = r.V26, V27 = r.V27, V28 = r.V28,
        Amount = r.Amount
    };

    private void ResetToDemoMode(string message)
    {
        DisposeEngineUnsafe();
        _trainedModel = null;
        _status = new ModelStatusInfo
        {
            IsTrainedModelLoaded = false,
            ModeLabel = "Demo Mode (No Trained Model)",
            AlgorithmName = "Demo Heuristic Estimator",
            ModelFilePath = AppPaths.DefaultModelFile,
            StatusMessage = message
        };
    }

    private void DisposeEngineUnsafe()
    {
        _predictionEngine?.Dispose();
        _predictionEngine = null;
    }

    private static double ClampProbability(double p)
    {
        if (double.IsNaN(p) || double.IsInfinity(p))
        {
            return 0.0;
        }
        return Math.Clamp(p, 0.0, 1.0);
    }

    private static double? SanitizeMetric(double value)
    {
        return double.IsNaN(value) || double.IsInfinity(value) ? null : value;
    }

    public void Dispose()
    {
        lock (_modelLock)
        {
            DisposeEngineUnsafe();
        }
        GC.SuppressFinalize(this);
    }

    private class ModelPredictionInput
    {
        public float Time { get; set; }
        public float V1 { get; set; }
        public float V2 { get; set; }
        public float V3 { get; set; }
        public float V4 { get; set; }
        public float V5 { get; set; }
        public float V6 { get; set; }
        public float V7 { get; set; }
        public float V8 { get; set; }
        public float V9 { get; set; }
        public float V10 { get; set; }
        public float V11 { get; set; }
        public float V12 { get; set; }
        public float V13 { get; set; }
        public float V14 { get; set; }
        public float V15 { get; set; }
        public float V16 { get; set; }
        public float V17 { get; set; }
        public float V18 { get; set; }
        public float V19 { get; set; }
        public float V20 { get; set; }
        public float V21 { get; set; }
        public float V22 { get; set; }
        public float V23 { get; set; }
        public float V24 { get; set; }
        public float V25 { get; set; }
        public float V26 { get; set; }
        public float V27 { get; set; }
        public float V28 { get; set; }
        public float Amount { get; set; }
    }

    private sealed class ModelTrainingInput : ModelPredictionInput
    {
        public bool Label { get; set; }
    }

    private sealed class ModelOutput
    {
        [ColumnName("PredictedLabel")]
        public bool PredictedLabel { get; set; }

        [ColumnName("Probability")]
        public float Probability { get; set; }

        [ColumnName("Score")]
        public float Score { get; set; }
    }
}

public sealed class ModelAPrediction
{
    public double FraudProbability { get; set; }
    public bool PredictedFraud { get; set; }
    public bool IsDemoMode { get; set; }
    public string SourceLabel { get; set; } = string.Empty;
}

public sealed class TrainingOutcome
{
    public bool Success { get; init; }
    public string? ErrorMessage { get; init; }
    public ModelStatusInfo? Status { get; init; }
    public List<string> Warnings { get; init; } = new();

    public static TrainingOutcome Ok(ModelStatusInfo status, IReadOnlyList<string>? warnings = null) => new()
    {
        Success = true,
        Status = status,
        Warnings = warnings?.ToList() ?? new List<string>()
    };

    public static TrainingOutcome Fail(string error) => new()
    {
        Success = false,
        ErrorMessage = error
    };
}
