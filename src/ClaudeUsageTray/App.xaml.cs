using System.Net.Http;
using System.Windows;
using ClaudeUsageTray.Core.Services;
using ClaudeUsageTray.Services;
using ClaudeUsageTray.ViewModels;
using ClaudeUsageTray.Views;

namespace ClaudeUsageTray;

public partial class App : Application
{
    private TrayHostWindow? _hostWindow;

    protected override void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);

        try
        {
            var credentialService = new WindowsCredentialService();
            var httpClient = new HttpClient();
            var usageService = new UsageService(httpClient, credentialService);

            var viewModel = new UsageViewModel(usageService);
            _hostWindow = new TrayHostWindow(viewModel);
            _hostWindow.Show();
            _hostWindow.Hide();
        }
        catch (Exception ex)
        {
            MessageBox.Show($"Failed to start: {ex}", "Claude Usage Tray",
                MessageBoxButton.OK, MessageBoxImage.Error);
            Shutdown(1);
        }
    }
}
