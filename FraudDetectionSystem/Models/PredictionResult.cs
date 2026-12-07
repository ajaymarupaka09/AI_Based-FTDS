namespace FraudDetectionSystem.Models;

/// <summary>
/// Consolidated output from Model A (ML.NET / Demo), Model B (Behavioural Analysis),
/// and Model C (Risk Assessment Engine).
/// </summary>
public class PredictionResult
{
    public string TransactionId { get; set; } = string.Empty;
    public float Amount { get; set; }
    public float Time { get; set; }
    public DateTime Timestamp { get; set; } = DateTime.Now;

    // Model A output
    public double ModelAScore { get; set; }
    public bool ModelAPredictedFraud { get; set; }
    public bool IsDemoMode { get; set; }
    public string PredictionSourceLabel { get; set; } = "DEMO MODE (No Trained Model)";

    // Model B output
    public double ModelBScore { get; set; }
    public List<string> BehaviourIndicators { get; set; } = new();

    // Model C output
    public double CombinedRiskScore { get; set; }
    public string RiskCategory { get; set; } = "LOW";
    public List<string> AssessmentReasons { get; set; } = new();
    public string RecommendedAction { get; set; } = string.Empty;
    public string Status { get; set; } = string.Empty;
    public string FormulaBreakdown { get; set; } = string.Empty;
}
