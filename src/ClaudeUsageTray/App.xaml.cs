using System.Net.Http;
using System.Windows;
using ClaudeUsageTray.Services;
using ClaudeUsageTray.ViewModels;
using ClaudeUsageTray.Views;
using H.NotifyIcon;

namespace ClaudeUsageTray;

public partial class App : Application
{
    private TaskbarIcon? _trayIcon;
    private UsagePopup? _popup;
    private UsageViewModel? _viewModel;

    protected override void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);

        var credentialService = new CredentialService();
        var token = credentialService.GetAccessToken();

        var httpClient = new HttpClient();
        IUsageService usageService;

        if (token is not null)
        {
            usageService = new UsageService(httpClient, token);
        }
        else
        {
            // Will show auth error in the popup
            usageService = new UsageService(httpClient, "");
        }

        _viewModel = new UsageViewModel(usageService);
        _popup = new UsagePopup { DataContext = _viewModel };

        _trayIcon = new TaskbarIcon
        {
            IconSource = new System.Windows.Media.Imaging.BitmapImage(
                new Uri("pack://application:,,,/Assets/icon.ico")),
            ContextMenu = CreateContextMenu()
        };

        _trayIcon.TrayLeftMouseDown += async (_, _) => await TogglePopup();
    }

    private System.Windows.Controls.ContextMenu CreateContextMenu()
    {
        var menu = new System.Windows.Controls.ContextMenu();

        var showItem = new System.Windows.Controls.MenuItem { Header = "Show Usage" };
        showItem.Click += async (_, _) => await ShowPopup();
        menu.Items.Add(showItem);

        menu.Items.Add(new System.Windows.Controls.Separator());

        var quitItem = new System.Windows.Controls.MenuItem { Header = "Quit" };
        quitItem.Click += (_, _) =>
        {
            _trayIcon?.Dispose();
            Shutdown();
        };
        menu.Items.Add(quitItem);

        return menu;
    }

    private async Task ShowPopup()
    {
        if (_popup is null || _viewModel is null) return;

        _viewModel.UpdateStatusText();
        _popup.ShowAtTray();
        await _viewModel.RefreshAsync();
    }

    private async Task TogglePopup()
    {
        if (_popup is null || _viewModel is null) return;

        if (_popup.IsVisible)
        {
            _popup.Hide();
        }
        else
        {
            await ShowPopup();
        }
    }

    protected override void OnExit(ExitEventArgs e)
    {
        _trayIcon?.Dispose();
        base.OnExit(e);
    }
}
