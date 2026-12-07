namespace FraudDetectionSystem.Data;

/// <summary>
/// Resolves project-relative directories (Data, Dataset, TrainedModels) consistently
/// whether launched via 'dotnet run', Visual Studio / IDE, or standalone executable.
/// </summary>
public static class AppPaths
{
    private static readonly Lazy<string> _baseRoot = new(ResolveRootDirectory);

    public static string RootDirectory => _baseRoot.Value;
    public static string DataDirectory => EnsureDirectory(Path.Combine(RootDirectory, "Data"));
    public static string DatasetDirectory => EnsureDirectory(Path.Combine(RootDirectory, "Dataset"));
    public static string TrainedModelsDirectory => EnsureDirectory(Path.Combine(RootDirectory, "TrainedModels"));

    public static string TransactionHistoryFile => Path.Combine(DataDirectory, "transaction_history.json");
    public static string SettingsFile => Path.Combine(DataDirectory, "settings.json");
    public static string DefaultModelFile => Path.Combine(TrainedModelsDirectory, "fraud_model.zip");
    public static string DefaultModelMetadataFile => Path.Combine(TrainedModelsDirectory, "fraud_model.meta.json");

    public static string ResolvePath(string path)
    {
        if (string.IsNullOrWhiteSpace(path))
        {
            return DefaultModelFile;
        }

        return Path.IsPathRooted(path)
            ? path
            : Path.GetFullPath(Path.Combine(RootDirectory, path));
    }

    private static string ResolveRootDirectory()
    {
        var current = new DirectoryInfo(AppContext.BaseDirectory);
        while (current != null)
        {
            if (File.Exists(Path.Combine(current.FullName, "FraudDetectionSystem.csproj")))
            {
                return current.FullName;
            }
            current = current.Parent;
        }

        string cwd = Directory.GetCurrentDirectory();
        if (File.Exists(Path.Combine(cwd, "FraudDetectionSystem.csproj")))
        {
            return cwd;
        }

        string nested = Path.Combine(cwd, "FraudDetectionSystem");
        if (File.Exists(Path.Combine(nested, "FraudDetectionSystem.csproj")))
        {
            return nested;
        }

        return AppContext.BaseDirectory;
    }

    private static string EnsureDirectory(string path)
    {
        Directory.CreateDirectory(path);
        return path;
    }
}
