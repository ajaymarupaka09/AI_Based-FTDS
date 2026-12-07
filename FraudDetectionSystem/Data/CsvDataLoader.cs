using System.Globalization;
using System.Text;
using FraudDetectionSystem.Models;

namespace FraudDetectionSystem.Data;

public sealed class CsvLoadResult
{
    public bool Success => string.IsNullOrEmpty(ErrorMessage);
    public string? ErrorMessage { get; set; }
    public List<TransactionRecord> Records { get; } = new();
    public int TotalDataRows { get; set; }
    public int SkippedMalformedRows { get; set; }
    public int GenuineCount { get; set; }
    public int FraudCount { get; set; }
    public bool HasClassColumn { get; set; }
    public List<string> Warnings { get; } = new();
}

/// <summary>
/// Loads Kaggle Credit Card Fraud Detection CSV datasets (Time, V1-V28, Amount, Class)
/// with strict schema validation and malformed-row resilience, and exports history to CSV.
/// </summary>
public class CsvDataLoader
{
    private static readonly string[] RequiredFeatureColumns =
    [
        "Time",
        "V1", "V2", "V3", "V4", "V5", "V6", "V7", "V8", "V9", "V10",
        "V11", "V12", "V13", "V14", "V15", "V16", "V17", "V18", "V19", "V20",
        "V21", "V22", "V23", "V24", "V25", "V26", "V27", "V28",
        "Amount"
    ];

    public CsvLoadResult LoadKaggleCsv(
        string filePath,
        bool requireClassLabel = true,
        int? maxRows = null,
        IProgress<int>? progress = null,
        CancellationToken cancellationToken = default)
    {
        var result = new CsvLoadResult();

        if (string.IsNullOrWhiteSpace(filePath))
        {
            result.ErrorMessage = "Dataset file path is empty.";
            return result;
        }

        if (!File.Exists(filePath))
        {
            result.ErrorMessage = $"CSV file not found: {filePath}";
            return result;
        }

        try
        {
            using var stream = new FileStream(filePath, FileMode.Open, FileAccess.Read, FileShare.ReadWrite);
            using var reader = new StreamReader(stream, Encoding.UTF8, detectEncodingFromByteOrderMarks: true);

            string? headerLine = reader.ReadLine();
            if (string.IsNullOrWhiteSpace(headerLine))
            {
                result.ErrorMessage = "The CSV file is empty or missing a header row.";
                return result;
            }

            List<string> headers = ParseCsvLine(headerLine);
            var columnIndex = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
            for (int i = 0; i < headers.Count; i++)
            {
                string col = headers[i].Trim();
                if (!string.IsNullOrEmpty(col) && !columnIndex.ContainsKey(col))
                {
                    columnIndex[col] = i;
                }
            }

            var missingColumns = RequiredFeatureColumns
                .Where(c => !columnIndex.ContainsKey(c))
                .ToList();

            if (missingColumns.Count > 0)
            {
                result.ErrorMessage =
                    $"Invalid CSV schema. Missing required columns: {string.Join(", ", missingColumns)}. " +
                    "Expected Kaggle Credit Card Fraud Detection format (Time, V1–V28, Amount, Class).";
                return result;
            }

            bool hasClass = columnIndex.TryGetValue("Class", out int classIdx);
            result.HasClassColumn = hasClass;
            if (requireClassLabel && !hasClass)
            {
                result.ErrorMessage = "Training dataset must contain a 'Class' column (0 = genuine, 1 = fraud).";
                return result;
            }

            bool hasTxId = columnIndex.TryGetValue("TransactionId", out int txIdIdx);

            int timeIdx = columnIndex["Time"];
            int amountIdx = columnIndex["Amount"];
            int[] vIndices = new int[28];
            for (int i = 0; i < 28; i++)
            {
                vIndices[i] = columnIndex[$"V{i + 1}"];
            }

            int rowNumber = 0;
            while (!reader.EndOfStream)
            {
                cancellationToken.ThrowIfCancellationRequested();

                string? line = reader.ReadLine();
                if (string.IsNullOrWhiteSpace(line))
                {
                    continue;
                }

                rowNumber++;
                result.TotalDataRows++;

                if (maxRows.HasValue && result.Records.Count >= maxRows.Value)
                {
                    result.Warnings.Add($"Loading stopped at configured row limit ({maxRows.Value:N0} rows).");
                    break;
                }

                List<string> fields = ParseCsvLine(line);
                if (fields.Count < RequiredFeatureColumns.Length)
                {
                    result.SkippedMalformedRows++;
                    continue;
                }

                if (!TryParseFloat(fields, timeIdx, out float time) || time < 0f ||
                    !TryParseFloat(fields, amountIdx, out float amount))
                {
                    result.SkippedMalformedRows++;
                    continue;
                }

                float[] pca = new float[28];
                bool pcaValid = true;
                for (int i = 0; i < 28; i++)
                {
                    if (!TryParseFloat(fields, vIndices[i], out float v))
                    {
                        pcaValid = false;
                        break;
                    }
                    pca[i] = v;
                }

                if (!pcaValid)
                {
                    result.SkippedMalformedRows++;
                    continue;
                }

                int? label = null;
                if (hasClass)
                {
                    if (classIdx >= fields.Count || !TryParseBinaryClass(fields[classIdx], out int parsedClass))
                    {
                        if (requireClassLabel)
                        {
                            result.SkippedMalformedRows++;
                            continue;
                        }
                    }
                    else
                    {
                        label = parsedClass;
                        if (parsedClass == 1) result.FraudCount++;
                        else result.GenuineCount++;
                    }
                }

                string txId = hasTxId && txIdIdx < fields.Count && !string.IsNullOrWhiteSpace(fields[txIdIdx])
                    ? fields[txIdIdx].Trim()
                    : $"CSV-{rowNumber:D6}";

                var record = new TransactionRecord
                {
                    TransactionId = txId,
                    Time = time,
                    Amount = amount,
                    Class = label,
                    Source = "CSV Import",
                    Timestamp = DateTime.Now
                };
                record.SetPcaFeatures(pca);
                result.Records.Add(record);

                if (progress != null && rowNumber % 5000 == 0)
                {
                    progress.Report(rowNumber);
                }
            }

            if (result.Records.Count == 0)
            {
                result.ErrorMessage = "No valid transaction rows could be parsed from the CSV file.";
            }
            else if (result.SkippedMalformedRows > 0)
            {
                result.Warnings.Add($"Skipped {result.SkippedMalformedRows:N0} malformed row(s) during CSV import.");
            }
        }
        catch (OperationCanceledException)
        {
            result.ErrorMessage = "CSV loading was cancelled.";
        }
        catch (IOException ex)
        {
            result.ErrorMessage = $"Unable to read CSV file: {ex.Message}";
        }
        catch (Exception ex)
        {
            result.ErrorMessage = $"Unexpected error while parsing CSV: {ex.Message}";
        }

        return result;
    }

    public void ExportHistoryToCsv(string outputPath, IEnumerable<TransactionRecord> records)
    {
        if (string.IsNullOrWhiteSpace(outputPath))
        {
            throw new ArgumentException("Export file path cannot be empty.", nameof(outputPath));
        }

        string? dir = Path.GetDirectoryName(outputPath);
        if (!string.IsNullOrEmpty(dir))
        {
            Directory.CreateDirectory(dir);
        }

        using var writer = new StreamWriter(outputPath, append: false, new UTF8Encoding(encoderShouldEmitUTF8Identifier: true));
        writer.WriteLine(
            "TransactionId,Timestamp,Amount,TimeSeconds,FraudProbability,BehaviouralScore,CombinedRiskScore,RiskLevel,PredictionMode,Status,Source,RecommendedAction,DetectedIndicators,Details");

        foreach (TransactionRecord r in records)
        {
            string indicators = r.DetectedIndicators.Count > 0
                ? string.Join(" | ", r.DetectedIndicators)
                : "None";

            string row = string.Join(",",
                EscapeCsv(r.TransactionId),
                EscapeCsv(r.Timestamp.ToString("yyyy-MM-dd HH:mm:ss", CultureInfo.InvariantCulture)),
                r.Amount.ToString("F2", CultureInfo.InvariantCulture),
                r.Time.ToString("F0", CultureInfo.InvariantCulture),
                r.FraudProbability.ToString("F4", CultureInfo.InvariantCulture),
                r.BehaviouralScore.ToString("F4", CultureInfo.InvariantCulture),
                r.CombinedRiskScore.ToString("F4", CultureInfo.InvariantCulture),
                EscapeCsv(r.RiskLevel),
                EscapeCsv(r.PredictionMode),
                EscapeCsv(r.Status),
                EscapeCsv(r.Source),
                EscapeCsv(r.RecommendedAction),
                EscapeCsv(indicators),
                EscapeCsv(r.Details));

            writer.WriteLine(row);
        }
    }

    private static bool TryParseFloat(List<string> fields, int idx, out float value)
    {
        value = 0f;
        if (idx < 0 || idx >= fields.Count)
        {
            return false;
        }

        string raw = fields[idx].Trim();
        if (float.TryParse(raw, NumberStyles.Float, CultureInfo.InvariantCulture, out value))
        {
            return !float.IsNaN(value) && !float.IsInfinity(value);
        }

        return false;
    }

    private static bool TryParseBinaryClass(string raw, out int label)
    {
        string trimmed = raw.Trim().Trim('"');
        if (trimmed == "0")
        {
            label = 0;
            return true;
        }

        if (trimmed == "1")
        {
            label = 1;
            return true;
        }

        label = 0;
        return false;
    }

    internal static List<string> ParseCsvLine(string line)
    {
        var fields = new List<string>();
        var sb = new StringBuilder();
        bool inQuotes = false;

        for (int i = 0; i < line.Length; i++)
        {
            char c = line[i];
            if (c == '"')
            {
                if (inQuotes && i + 1 < line.Length && line[i + 1] == '"')
                {
                    sb.Append('"');
                    i++;
                }
                else
                {
                    inQuotes = !inQuotes;
                }
            }
            else if (c == ',' && !inQuotes)
            {
                fields.Add(sb.ToString());
                sb.Clear();
            }
            else
            {
                sb.Append(c);
            }
        }

        fields.Add(sb.ToString());
        return fields;
    }

    private static string EscapeCsv(string? value)
    {
        if (string.IsNullOrEmpty(value))
        {
            return "\"\"";
        }

        string escaped = value.Replace("\"", "\"\"");
        return $"\"{escaped}\"";
    }
}
