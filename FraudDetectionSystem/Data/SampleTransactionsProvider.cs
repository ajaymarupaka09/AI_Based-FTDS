using FraudDetectionSystem.Models;
using FraudDetectionSystem.Services;

namespace FraudDetectionSystem.Data;

/// <summary>
/// Generates clearly-labelled sample demonstration transactions so the dashboard, history,
/// and reports can be demonstrated immediately without an external Kaggle dataset.
/// </summary>
public static class SampleTransactionsProvider
{
    public static List<TransactionRecord> CreateSampleDemonstrationRecords(
        RiskEngine riskEngine,
        RiskConfiguration config)
    {
        DateTime anchor = DateTime.Now.AddMinutes(-90);
        var templates = new List<TransactionRecord>
        {
            new()
            {
                TransactionId = "DEMO-TXN-1001",
                Timestamp = anchor.AddMinutes(5),
                Time = 36900f,
                Amount = 142.50f,
                Details = "Sample retail purchase (Demo Record)",
                Source = "Demo Sample"
            },
            new()
            {
                TransactionId = "DEMO-TXN-1002",
                Timestamp = anchor.AddMinutes(18),
                Time = 41200f,
                Amount = 89.20f,
                Details = "Sample grocery checkout (Demo Record)",
                Source = "Demo Sample"
            },
            new()
            {
                TransactionId = "DEMO-TXN-1003",
                Timestamp = anchor.AddMinutes(30),
                Time = 45000f,
                Amount = 5400.00f,
                Details = "Sample elevated electronics purchase (Demo Record)",
                Source = "Demo Sample"
            },
            new()
            {
                TransactionId = "DEMO-TXN-1004",
                Timestamp = anchor.AddMinutes(42),
                Time = 8200f, // 02:16 AM window
                Amount = 1.50f,
                Details = "Sample off-hours micro-value probe (Demo Record)",
                Source = "Demo Sample"
            },
            new()
            {
                TransactionId = "DEMO-TXN-1005",
                Timestamp = anchor.AddMinutes(46),
                Time = 8440f, // 4 min after micro-probe
                Amount = 16500.00f,
                Details = "Sample high-value transfer after micro-probe (Demo Record)",
                Source = "Demo Sample",
                V1 = -4.2f, V2 = 3.8f, V3 = -5.1f, V4 = 4.4f, V10 = -4.8f, V12 = -5.2f, V14 = -6.1f, V17 = -5.9f
            },
            new()
            {
                TransactionId = "DEMO-TXN-1006",
                Timestamp = anchor.AddMinutes(60),
                Time = 52400f,
                Amount = 320.00f,
                Details = "Sample utility payment (Demo Record)",
                Source = "Demo Sample"
            },
            new()
            {
                TransactionId = "DEMO-TXN-1007",
                Timestamp = anchor.AddMinutes(64),
                Time = 52640f,
                Amount = 320.00f,
                Details = "Sample repeated identical amount (Demo Record)",
                Source = "Demo Sample"
            },
            new()
            {
                TransactionId = "DEMO-TXN-1008",
                Timestamp = anchor.AddMinutes(75),
                Time = 9100f,
                Amount = 18250.00f,
                Details = "Sample high-risk anomaly vector (Demo Record)",
                Source = "Demo Sample",
                V1 = -6.5f, V2 = 4.9f, V3 = -7.2f, V4 = 5.1f, V10 = -6.3f, V12 = -7.1f, V14 = -8.4f, V17 = -7.8f
            }
        };

        var processed = new List<TransactionRecord>();
        foreach (TransactionRecord tx in templates)
        {
            PredictionResult result = riskEngine.Evaluate(tx, processed, config);
            RiskEngine.ApplyResultToRecord(tx, result);
            processed.Add(tx);
        }

        return processed.OrderByDescending(r => r.Timestamp).ToList();
    }

    public static TransactionRecord CreateGenuinePreset() => new()
    {
        TransactionId = $"TXN-{DateTime.Now:HHmmss}",
        Timestamp = DateTime.Now,
        Time = 46800f, // 13:00
        Amount = 128.75f,
        Details = "Standard card-present retail transaction (Preset)",
        Source = "Manual Entry",
        V1 = 1.19f, V2 = 0.26f, V3 = 0.16f, V4 = 0.44f, V5 = 0.06f,
        V10 = -0.16f, V12 = 0.11f, V14 = -0.14f, V17 = -0.11f
    };

    public static TransactionRecord CreateHighRiskPreset() => new()
    {
        TransactionId = $"TXN-{DateTime.Now:HHmmss}",
        Timestamp = DateTime.Now,
        Time = 7800f, // 02:10
        Amount = 18500.00f,
        Details = "High-value off-hours anomaly test vector (Preset)",
        Source = "Manual Entry",
        V1 = -5.4f, V2 = 4.1f, V3 = -6.8f, V4 = 4.9f, V5 = -3.9f,
        V10 = -6.2f, V12 = -7.1f, V14 = -8.3f, V17 = -7.5f
    };
}
