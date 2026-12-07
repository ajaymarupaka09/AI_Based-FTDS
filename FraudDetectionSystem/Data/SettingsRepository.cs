using System.Text.Json;
using FraudDetectionSystem.Models;

namespace FraudDetectionSystem.Data;

/// <summary>
/// Persists configurable risk engine and behavioural analysis settings to JSON.
/// </summary>
public class SettingsRepository
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        WriteIndented = true,
        PropertyNameCaseInsensitive = true
    };

    private readonly string _filePath;

    public SettingsRepository(string? filePath = null)
    {
        _filePath = string.IsNullOrWhiteSpace(filePath)
            ? AppPaths.SettingsFile
            : filePath;
    }

    public RiskConfiguration Load()
    {
        try
        {
            if (!File.Exists(_filePath))
            {
                var defaults = RiskConfiguration.CreateDefault();
                Save(defaults);
                return defaults;
            }

            string json = File.ReadAllText(_filePath);
            if (string.IsNullOrWhiteSpace(json))
            {
                return RiskConfiguration.CreateDefault();
            }

            return JsonSerializer.Deserialize<RiskConfiguration>(json, JsonOptions)
                ?? RiskConfiguration.CreateDefault();
        }
        catch
        {
            return RiskConfiguration.CreateDefault();
        }
    }

    public bool Save(RiskConfiguration config)
    {
        try
        {
            string? dir = Path.GetDirectoryName(_filePath);
            if (!string.IsNullOrEmpty(dir))
            {
                Directory.CreateDirectory(dir);
            }

            string json = JsonSerializer.Serialize(config, JsonOptions);
            File.WriteAllText(_filePath, json);
            return true;
        }
        catch
        {
            return false;
        }
    }
}
