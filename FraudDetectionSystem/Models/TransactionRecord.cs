using System.Text.Json.Serialization;

namespace FraudDetectionSystem.Models;

/// <summary>
/// Represents a financial transaction record, supporting both Kaggle Credit Card Fraud Detection
/// dataset features (Time, V1-V28, Amount, optional Class label) and system assessment metadata.
/// </summary>
public class TransactionRecord
{
    public string TransactionId { get; set; } = string.Empty;
    public DateTime Timestamp { get; set; } = DateTime.Now;
    public string Details { get; set; } = string.Empty;
    public string Source { get; set; } = "Manual Entry";

    // Kaggle dataset features (Class is strictly a training label, never a prediction input).
    public float Time { get; set; }
    public float Amount { get; set; }
    public int? Class { get; set; }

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

    // Assessment results stored in Transaction History JSON.
    public double FraudProbability { get; set; }
    public double BehaviouralScore { get; set; }
    public double CombinedRiskScore { get; set; }
    public string RiskLevel { get; set; } = "LOW";
    public string PredictionMode { get; set; } = "Demo";
    public string Status { get; set; } = "Approved";
    public string RecommendedAction { get; set; } = string.Empty;
    public List<string> DetectedIndicators { get; set; } = new();
    public List<string> AssessmentReasons { get; set; } = new();
    public string AnalystNotes { get; set; } = string.Empty;

    [JsonIgnore]
    public bool HasPcaFeatures =>
        V1 != 0f || V2 != 0f || V3 != 0f || V4 != 0f || V5 != 0f ||
        V10 != 0f || V12 != 0f || V14 != 0f || V17 != 0f;

    public float[] GetPcaFeatures() =>
    [
        V1, V2, V3, V4, V5, V6, V7, V8, V9, V10,
        V11, V12, V13, V14, V15, V16, V17, V18, V19, V20,
        V21, V22, V23, V24, V25, V26, V27, V28
    ];

    public void SetPcaFeatures(IReadOnlyList<float> values)
    {
        if (values.Count < 28)
        {
            throw new ArgumentException("Expected 28 PCA feature values (V1-V28).", nameof(values));
        }

        V1 = values[0]; V2 = values[1]; V3 = values[2]; V4 = values[3];
        V5 = values[4]; V6 = values[5]; V7 = values[6]; V8 = values[7];
        V9 = values[8]; V10 = values[9]; V11 = values[10]; V12 = values[11];
        V13 = values[12]; V14 = values[13]; V15 = values[14]; V16 = values[15];
        V17 = values[16]; V18 = values[17]; V19 = values[18]; V20 = values[19];
        V21 = values[20]; V22 = values[21]; V23 = values[22]; V24 = values[23];
        V25 = values[24]; V26 = values[25]; V27 = values[26]; V28 = values[27];
    }
}
