namespace FraudDetectionSystem.Models;

/// <summary>
/// Describes the current operational state and verified training metadata (if any) of Model A.
/// Evaluation metrics remain null unless measured directly on a held-out test split during training.
/// </summary>
public class ModelStatusInfo
{
    public bool IsTrainedModelLoaded { get; set; }
    public string ModeLabel { get; set; } = "Demo Mode (No Trained Model)";
    public string AlgorithmName { get; set; } = "Demo Heuristic Estimator";
    public string ModelFilePath { get; set; } = string.Empty;
    public DateTime? TrainedAtUtc { get; set; }
    public string? DatasetFileName { get; set; }

    public int? TotalRowsLoaded { get; set; }
    public int? TrainingRowCount { get; set; }
    public int? TestRowCount { get; set; }
    public int? GenuineCount { get; set; }
    public int? FraudCount { get; set; }

    // Genuine evaluation metrics measured on held-out test split; null when not trained/evaluated.
    public double? TestAccuracy { get; set; }
    public double? TestAreaUnderRocCurve { get; set; }
    public double? TestF1Score { get; set; }
    public double? TestPositivePrecision { get; set; }
    public double? TestPositiveRecall { get; set; }

    public string StatusMessage { get; set; } =
        "No trained ML.NET model found. Running in Demo Mode until a Kaggle-format dataset is trained.";
}
