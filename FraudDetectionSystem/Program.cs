using FraudDetectionSystem.UI;

namespace FraudDetectionSystem;

internal static class Program
{
    [STAThread]
    private static void Main()
    {
        ApplicationConfiguration.Initialize();

        Application.ThreadException += (_, args) =>
        {
            MessageBox.Show(
                $"An unexpected UI error occurred:\n{args.Exception.Message}",
                "Application Error",
                MessageBoxButtons.OK,
                MessageBoxIcon.Error);
        };

        Application.Run(new DashboardForm());
    }
}
