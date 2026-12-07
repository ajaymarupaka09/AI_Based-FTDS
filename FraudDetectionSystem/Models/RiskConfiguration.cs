namespace FraudDetectionSystem.Models;

/// <summary>
/// Configurable weights and thresholds for Model B (behavioural rules) and Model C (risk engine).
/// </summary>
public class RiskConfiguration
{
    public double ModelAWeight { get; set; } = 0.70;
    public double ModelBWeight { get; set; } = 0.30;

    // Risk categories: LOW < LowThreshold, MEDIUM in [LowThreshold, HighThreshold), HIGH >= HighThreshold.
    public double LowThreshold { get; set; } = 0.30;
    public double HighThreshold { get; set; } = 0.70;

    // Behavioural thresholds (Model B)
    public double HighAmountThreshold { get; set; } = 5000.0;
    public double VeryHighAmountThreshold { get; set; } = 15000.0;
    public double MicroTransactionThreshold { get; set; } = 2.0;
    public int RepeatedTransactionWindowMinutes { get; set; } = 15;
    public int BurstWindowMinutes { get; set; } = 10;
    public int BurstCountThreshold { get; set; } = 4;

    public string TrainedModelPath { get; set; } = Path.Combine("TrainedModels", "fraud_model.zip");
    public bool AutoSaveAnalyzedTransactions { get; set; } = true;

    public RiskConfiguration Clone() => (RiskConfiguration)MemberwiseClone();

    public static RiskConfiguration CreateDefault() => new();
}
