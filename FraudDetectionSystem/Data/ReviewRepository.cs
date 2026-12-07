using System.Text.Json;
using FraudDetectionSystem.Models;

namespace FraudDetectionSystem.Data;

/// <summary>
/// Persists analyzed transactions and human review statuses in a local JSON repository.
/// </summary>
public class ReviewRepository
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        WriteIndented = true,
        PropertyNameCaseInsensitive = true
    };

    private readonly string _filePath;
    private readonly object _syncLock = new();

    public ReviewRepository(string? filePath = null)
    {
        _filePath = string.IsNullOrWhiteSpace(filePath)
            ? AppPaths.TransactionHistoryFile
            : filePath;
    }

    public string FilePath => _filePath;

    public string? LastError { get; private set; }

    public List<TransactionRecord> LoadAll()
    {
        lock (_syncLock)
        {
            LastError = null;
            try
            {
                if (!File.Exists(_filePath))
                {
                    return new List<TransactionRecord>();
                }

                string json = File.ReadAllText(_filePath);
                if (string.IsNullOrWhiteSpace(json))
                {
                    return new List<TransactionRecord>();
                }

                List<TransactionRecord>? records = JsonSerializer.Deserialize<List<TransactionRecord>>(json, JsonOptions);
                return records ?? new List<TransactionRecord>();
            }
            catch (Exception ex)
            {
                LastError = $"Failed to load transaction history JSON: {ex.Message}";
                TryBackupCorruptFile();
                return new List<TransactionRecord>();
            }
        }
    }

    public bool SaveAll(IEnumerable<TransactionRecord> records)
    {
        lock (_syncLock)
        {
            LastError = null;
            try
            {
                string? dir = Path.GetDirectoryName(_filePath);
                if (!string.IsNullOrEmpty(dir))
                {
                    Directory.CreateDirectory(dir);
                }

                List<TransactionRecord> ordered = records
                    .OrderByDescending(r => r.Timestamp)
                    .ToList();

                string json = JsonSerializer.Serialize(ordered, JsonOptions);
                File.WriteAllText(_filePath, json);
                return true;
            }
            catch (Exception ex)
            {
                LastError = $"Failed to save transaction history JSON: {ex.Message}";
                return false;
            }
        }
    }

    public bool AddTransaction(TransactionRecord record)
    {
        lock (_syncLock)
        {
            List<TransactionRecord> all = LoadAll();
            all.Insert(0, record);
            return SaveAll(all);
        }
    }

    public bool UpdateReviewStatus(string transactionId, string newStatus, string? analystNotes = null)
    {
        if (string.IsNullOrWhiteSpace(transactionId))
        {
            return false;
        }

        lock (_syncLock)
        {
            List<TransactionRecord> all = LoadAll();
            TransactionRecord? match = all.FirstOrDefault(r =>
                string.Equals(r.TransactionId, transactionId, StringComparison.OrdinalIgnoreCase));

            if (match == null)
            {
                return false;
            }

            match.Status = newStatus;
            if (analystNotes != null)
            {
                match.AnalystNotes = analystNotes;
            }

            return SaveAll(all);
        }
    }

    public bool ClearAll()
    {
        lock (_syncLock)
        {
            return SaveAll(Array.Empty<TransactionRecord>());
        }
    }

    private void TryBackupCorruptFile()
    {
        try
        {
            if (File.Exists(_filePath))
            {
                string backup = $"{_filePath}.corrupt_{DateTime.Now:yyyyMMddHHmmss}.bak";
                File.Copy(_filePath, backup, overwrite: true);
            }
        }
        catch
        {
            // Best-effort backup only.
        }
    }
}
