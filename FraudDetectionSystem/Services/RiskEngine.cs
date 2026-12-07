using FraudDetectionSystem.Models;

namespace FraudDetectionSystem.Services;

/// <summary>
/// Model C: Combines Model A (ML.NET / Demo prediction) and Model B (Behavioural Analysis)
/// using configurable weights and thresholds, flagging high-risk transactions for human review
/// rather than automatically blocking them.
/// </summary>
public class RiskEngine
{
    private readonly FraudPredictionService _predictionService;
    private readonly BehaviourAnalyzer _behaviourAnalyzer;

    public RiskEngine(FraudPredictionService predictionService, BehaviourAnalyzer behaviourAnalyzer)
    {
        _predictionService = predictionService;
        _behaviourAnalyzer = behaviourAnalyzer;
    }

    public PredictionResult Evaluate(
        TransactionRecord transaction,
        IReadOnlyList<TransactionRecord> history,
        RiskConfiguration config)
    {
        ModelAPrediction modelA = _predictionService.Predict(transaction);
        BehaviourAnalysisResult modelB = _behaviourAnalyzer.Analyze(transaction, history, config);

        double combined = (config.ModelAWeight * modelA.FraudProbability) + (config.ModelBWeight * modelB.Score);
        combined = Math.Clamp(combined, 0.0, 1.0);

        string riskCategory;
        string recommendedAction;
        string status;

        if (combined < config.LowThreshold)
        {
            riskCategory = "LOW";
            recommendedAction = "Approve / Standard Processing";
            status = "Approved";
        }
        else if (combined < config.HighThreshold)
        {
            riskCategory = "MEDIUM";
            recommendedAction = "Request Additional Verification (Step-Up Auth)";
            status = "Pending Verification";
        }
        else
        {
            riskCategory = "HIGH";
            recommendedAction = "Flag for Human Review (Do Not Auto-Block)";
            status = "Flagged for Human Review";
        }

        var reasons = new List<string>
        {
            modelA.IsDemoMode
                ? $"Model A (DEMO MODE Heuristic): {modelA.FraudProbability:P2} fraud probability (no trained ML.NET model loaded)."
                : $"Model A (ML.NET Prediction): {modelA.FraudProbability:P2} fraud probability.",
            $"Model B (Behavioural Rules): {modelB.Score:P2} behavioural risk score."
        };

        foreach (string indicator in modelB.Indicators)
        {
            if (!indicator.StartsWith("No suspicious", StringComparison.OrdinalIgnoreCase))
            {
                reasons.Add($"Indicator: {indicator}");
            }
        }

        reasons.Add(
            $"Model C Formula: ({config.ModelAWeight:F2} × {modelA.FraudProbability:F4}) + ({config.ModelBWeight:F2} × {modelB.Score:F4}) = {combined:F4} → {riskCategory} risk.");

        if (riskCategory == "HIGH")
        {
            reasons.Add("Policy: High-risk transactions are flagged for human analyst review and are NOT automatically blocked.");
        }

        return new PredictionResult
        {
            TransactionId = transaction.TransactionId,
            Amount = transaction.Amount,
            Time = transaction.Time,
            Timestamp = transaction.Timestamp,
            ModelAScore = modelA.FraudProbability,
            ModelAPredictedFraud = modelA.PredictedFraud,
            IsDemoMode = modelA.IsDemoMode,
            PredictionSourceLabel = modelA.SourceLabel,
            ModelBScore = modelB.Score,
            BehaviourIndicators = modelB.Indicators,
            CombinedRiskScore = combined,
            RiskCategory = riskCategory,
            AssessmentReasons = reasons,
            RecommendedAction = recommendedAction,
            Status = status,
            FormulaBreakdown =
                $"({config.ModelAWeight:F2} × {modelA.FraudProbability:F4}) + ({config.ModelBWeight:F2} × {modelB.Score:F4}) = {combined:F4}"
        };
    }

    public static TransactionRecord ApplyResultToRecord(TransactionRecord source, PredictionResult result)
    {
        source.FraudProbability = result.ModelAScore;
        source.BehaviouralScore = result.ModelBScore;
        source.CombinedRiskScore = result.CombinedRiskScore;
        source.RiskLevel = result.RiskCategory;
        source.PredictionMode = result.IsDemoMode ? "Demo" : "ML.NET";
        source.Status = result.Status;
        source.RecommendedAction = result.RecommendedAction;
        source.DetectedIndicators = new List<string>(result.BehaviourIndicators);
        source.AssessmentReasons = new List<string>(result.AssessmentReasons);
        return source;
    }
}
