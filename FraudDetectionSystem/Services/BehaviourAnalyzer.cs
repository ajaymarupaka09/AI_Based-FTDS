using FraudDetectionSystem.Models;

namespace FraudDetectionSystem.Services;

public sealed class BehaviourAnalysisResult
{
    public double Score { get; set; }
    public List<string> Indicators { get; } = new();
}

/// <summary>
/// Model B: Rule-based behavioural risk analyzer.
/// Evaluates transaction amounts, invalid/negative values, repeated transactions,
/// and velocity/timing patterns from available history without making invalid assumptions
/// about anonymized PCA columns (V1-V28).
/// </summary>
public class BehaviourAnalyzer
{
    public BehaviourAnalysisResult Analyze(
        TransactionRecord current,
        IReadOnlyList<TransactionRecord> history,
        RiskConfiguration config)
    {
        var result = new BehaviourAnalysisResult();
        double score = 0.0;

        // 1. Invalid or negative/zero amount check
        if (float.IsNaN(current.Amount) || float.IsInfinity(current.Amount) || current.Amount <= 0f)
        {
            score += 0.55;
            result.Indicators.Add($"Invalid or non-positive transaction amount ({current.Amount:F2}).");
        }
        else
        {
            // 2. Unusual transaction amount checks
            if (current.Amount >= config.VeryHighAmountThreshold)
            {
                score += 0.45;
                result.Indicators.Add(
                    $"Very high transaction amount (${current.Amount:N2} >= ${config.VeryHighAmountThreshold:N2}).");
            }
            else if (current.Amount >= config.HighAmountThreshold)
            {
                score += 0.25;
                result.Indicators.Add(
                    $"Elevated transaction amount (${current.Amount:N2} >= ${config.HighAmountThreshold:N2}).");
            }
            else if (current.Amount <= config.MicroTransactionThreshold)
            {
                score += 0.20;
                result.Indicators.Add(
                    $"Micro-value probing amount (${current.Amount:N2} <= ${config.MicroTransactionThreshold:N2}).");
            }

            // Round-number large transfer heuristic (common in manual fraud / structuring tests)
            if (current.Amount >= 1000f && Math.Abs(current.Amount % 500f) < 0.001f)
            {
                score += 0.08;
                result.Indicators.Add($"Large exact round-multiple amount (${current.Amount:N2}).");
            }

            // Historical statistical outlier check when sufficient positive history exists
            var positiveAmounts = history
                .Where(h => h.Amount > 0f && !float.IsNaN(h.Amount) && !float.IsInfinity(h.Amount))
                .Select(h => (double)h.Amount)
                .ToList();

            if (positiveAmounts.Count >= 5)
            {
                double mean = positiveAmounts.Average();
                double variance = positiveAmounts.Sum(a => Math.Pow(a - mean, 2)) / positiveAmounts.Count;
                double stdDev = Math.Sqrt(variance);

                if (stdDev > 1.0)
                {
                    double zScore = (current.Amount - mean) / stdDev;
                    if (zScore >= 3.0)
                    {
                        score += 0.20;
                        result.Indicators.Add(
                            $"Unusual amount spike vs. historical baseline (Z-score {zScore:F2}, mean ${mean:N2}).");
                    }
                }
            }
        }

        // 3. Repeated transactions check (when history supports this check)
        if (history.Count > 0)
        {
            bool duplicateId = history.Any(h =>
                string.Equals(h.TransactionId, current.TransactionId, StringComparison.OrdinalIgnoreCase));
            if (duplicateId)
            {
                score += 0.25;
                result.Indicators.Add($"Duplicate Transaction ID '{current.TransactionId}' found in history.");
            }

            var recentSameAmount = history.Where(h =>
                !string.Equals(h.TransactionId, current.TransactionId, StringComparison.OrdinalIgnoreCase) &&
                Math.Abs(h.Amount - current.Amount) < 0.01f &&
                Math.Abs((current.Timestamp - h.Timestamp).TotalMinutes) <= config.RepeatedTransactionWindowMinutes)
                .ToList();

            if (recentSameAmount.Count >= 2)
            {
                score += 0.30;
                result.Indicators.Add(
                    $"Repeated identical amount (${current.Amount:N2}) seen {recentSameAmount.Count} times within {config.RepeatedTransactionWindowMinutes} min.");
            }
            else if (recentSameAmount.Count == 1)
            {
                score += 0.18;
                result.Indicators.Add(
                    $"Repeated transaction amount (${current.Amount:N2}) within {config.RepeatedTransactionWindowMinutes} min.");
            }

            // 4. Unusual transaction patterns (velocity burst and micro-then-large sequence)
            int burstCount = history.Count(h =>
                Math.Abs((current.Timestamp - h.Timestamp).TotalMinutes) <= config.BurstWindowMinutes);

            if (burstCount >= config.BurstCountThreshold)
            {
                score += 0.25;
                result.Indicators.Add(
                    $"Rapid transaction velocity burst ({burstCount} recent transactions within {config.BurstWindowMinutes} min).");
            }

            if (current.Amount >= config.HighAmountThreshold)
            {
                bool recentMicro = history.Any(h =>
                    h.Amount > 0f &&
                    h.Amount <= config.MicroTransactionThreshold &&
                    (current.Timestamp - h.Timestamp).TotalMinutes is >= 0 and <= 30);

                if (recentMicro)
                {
                    score += 0.25;
                    result.Indicators.Add(
                        "Suspicious sequence: micro-transaction probing followed by a high-value transaction.");
                }
            }
        }

        // 5. Off-hours activity pattern (00:00 to 05:00 based on elapsed seconds modulo 24h)
        double secondsOfDay = current.Time >= 0f ? current.Time % 86400f : 0f;
        int hourOfDay = current.Time > 0f ? (int)(secondsOfDay / 3600.0) : current.Timestamp.Hour;
        if (hourOfDay is >= 0 and < 5)
        {
            score += 0.10;
            result.Indicators.Add($"Off-hours transaction timing ({hourOfDay:D2}:00 window).");
        }

        if (result.Indicators.Count == 0)
        {
            result.Indicators.Add("No suspicious behavioural indicators detected.");
        }

        result.Score = Math.Clamp(score, 0.0, 1.0);
        return result;
    }
}
