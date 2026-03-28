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
    private HttpClient? _httpClient;

    protected override void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);

        try
        {
            var credentialService = new WindowsCredentialService();
            _httpClient = new HttpClient();
            var usageService = new UsageService(_httpClient, credentialService);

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

    protected override void OnExit(ExitEventArgs e)
    {
        _httpClient?.Dispose();
        base.OnExit(e);
    }
}
