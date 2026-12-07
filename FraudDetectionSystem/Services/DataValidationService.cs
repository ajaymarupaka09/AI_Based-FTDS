using System.Globalization;
using System.Text.RegularExpressions;
using FraudDetectionSystem.Models;

namespace FraudDetectionSystem.Services;

public sealed class ValidationResult
{
    public bool IsValid => Errors.Count == 0;
    public List<string> Errors { get; } = new();
    public List<string> Warnings { get; } = new();
}

/// <summary>
/// Validates transaction inputs, PCA feature vectors, and risk configuration parameters
/// before analysis, persistence, or training.
/// </summary>
public class DataValidationService
{
    private static readonly Regex TransactionIdRegex = new(@"^[A-Za-z0-9_\-\.]{2,64}$", RegexOptions.Compiled);

    public ValidationResult ValidateManualInput(
        string transactionId,
        string amountText,
        string timeText,
        bool allowNonPositiveAmountForRuleTesting,
        out float parsedAmount,
        out float parsedTime,
        string? pcaVectorText = null,
        float[]? parsedPca = null)
    {
        var result = new ValidationResult();
        parsedAmount = 0f;
        parsedTime = 0f;

        string trimmedId = (transactionId ?? string.Empty).Trim();
        if (string.IsNullOrWhiteSpace(trimmedId))
        {
            result.Errors.Add("Transaction ID is required.");
        }
        else if (!TransactionIdRegex.IsMatch(trimmedId))
        {
            result.Errors.Add("Transaction ID must be 2–64 characters and contain only letters, digits, '-', '_', or '.'.");
        }

        if (string.IsNullOrWhiteSpace(amountText))
        {
            result.Errors.Add("Transaction amount is required.");
        }
        else if (!TryParseFiniteFloat(amountText.Trim(), out parsedAmount))
        {
            result.Errors.Add("Transaction amount must be a valid finite number (e.g., 245.50).");
        }
        else if (parsedAmount <= 0f)
        {
            if (allowNonPositiveAmountForRuleTesting)
            {
                result.Warnings.Add("Non-positive amount accepted only to demonstrate Model B's invalid-amount anomaly detection.");
            }
            else
            {
                result.Errors.Add("Transaction amount must be greater than 0 (or enable 'Allow invalid/negative amount test' to test Model B's rule).");
            }
        }
        else if (parsedAmount > 10_000_000f)
        {
            result.Errors.Add("Transaction amount exceeds the maximum supported prototype limit of 10,000,000.");
        }

        if (string.IsNullOrWhiteSpace(timeText))
        {
            result.Errors.Add("Transaction time (seconds elapsed) is required.");
        }
        else if (!TryParseFiniteFloat(timeText.Trim(), out parsedTime))
        {
            result.Errors.Add("Transaction time must be a valid finite number (seconds elapsed, e.g., 43200).");
        }
        else if (parsedTime < 0f)
        {
            result.Errors.Add("Transaction time (seconds elapsed) cannot be negative.");
        }

        if (!string.IsNullOrWhiteSpace(pcaVectorText))
        {
            string[] parts = pcaVectorText.Split(new[] { ',', ';', ' ', '\t', '\r', '\n' },
                StringSplitOptions.RemoveEmptyEntries);
            if (parts.Length != 28)
            {
                result.Errors.Add($"Optional V1–V28 vector must contain exactly 28 comma-separated numbers (found {parts.Length}).");
            }
            else
            {
                var values = new float[28];
                for (int i = 0; i < 28; i++)
                {
                    if (!TryParseFiniteFloat(parts[i], out float val))
                    {
                        result.Errors.Add($"V{i + 1} value '{parts[i]}' is not a valid finite number.");
                        break;
                    }
                    values[i] = val;
                }

                if (parsedPca != null && result.IsValid && parsedPca.Length == 28)
                {
                    Array.Copy(values, parsedPca, 28);
                }
            }
        }

        return result;
    }

    public ValidationResult ValidateTransactionRecord(TransactionRecord? record, bool allowNonPositiveAmount = true)
    {
        var result = new ValidationResult();
        if (record == null)
        {
            result.Errors.Add("Transaction record cannot be null.");
            return result;
        }

        if (string.IsNullOrWhiteSpace(record.TransactionId))
        {
            result.Errors.Add("Transaction ID is missing.");
        }

        if (float.IsNaN(record.Amount) || float.IsInfinity(record.Amount))
        {
            result.Errors.Add("Transaction amount is not a finite number.");
        }
        else if (!allowNonPositiveAmount && record.Amount <= 0f)
        {
            result.Errors.Add("Transaction amount must be greater than zero.");
        }

        if (float.IsNaN(record.Time) || float.IsInfinity(record.Time) || record.Time < 0f)
        {
            result.Errors.Add("Transaction time must be a non-negative finite number.");
        }

        float[] pca = record.GetPcaFeatures();
        for (int i = 0; i < pca.Length; i++)
        {
            if (float.IsNaN(pca[i]) || float.IsInfinity(pca[i]))
            {
                result.Errors.Add($"PCA feature V{i + 1} contains an invalid non-finite value.");
                break;
            }
        }

        return result;
    }

    public ValidationResult ValidateConfiguration(RiskConfiguration config)
    {
        var result = new ValidationResult();

        if (config.ModelAWeight < 0 || config.ModelBWeight < 0)
        {
            result.Errors.Add("Model weights cannot be negative.");
        }

        double weightSum = config.ModelAWeight + config.ModelBWeight;
        if (Math.Abs(weightSum - 1.0) > 0.001)
        {
            result.Errors.Add($"Model A weight ({config.ModelAWeight:F2}) + Model B weight ({config.ModelBWeight:F2}) must equal 1.00.");
        }

        if (config.LowThreshold <= 0.0 || config.LowThreshold >= 1.0)
        {
            result.Errors.Add("LOW risk threshold must be strictly between 0.00 and 1.00.");
        }

        if (config.HighThreshold <= 0.0 || config.HighThreshold >= 1.0)
        {
            result.Errors.Add("HIGH risk threshold must be strictly between 0.00 and 1.00.");
        }

        if (config.LowThreshold >= config.HighThreshold)
        {
            result.Errors.Add("LOW threshold must be strictly less than HIGH threshold.");
        }

        if (config.HighAmountThreshold <= 0 || config.VeryHighAmountThreshold <= config.HighAmountThreshold)
        {
            result.Errors.Add("Very High Amount threshold must be greater than High Amount threshold (both > 0).");
        }

        if (config.MicroTransactionThreshold < 0)
        {
            result.Errors.Add("Micro-transaction threshold cannot be negative.");
        }

        if (config.RepeatedTransactionWindowMinutes <= 0 || config.BurstWindowMinutes <= 0 || config.BurstCountThreshold < 2)
        {
            result.Errors.Add("Time windows must be positive and burst count threshold must be at least 2.");
        }

        return result;
    }

    public static bool TryParseFiniteFloat(string raw, out float value)
    {
        if (float.TryParse(raw, NumberStyles.Float | NumberStyles.AllowThousands, CultureInfo.InvariantCulture, out value) ||
            float.TryParse(raw, NumberStyles.Float | NumberStyles.AllowThousands, CultureInfo.CurrentCulture, out value))
        {
            return !float.IsNaN(value) && !float.IsInfinity(value);
        }

        value = 0f;
        return false;
    }
}
