using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Markup.Xaml;
using Avalonia.Platform;
using ClaudeUsageTray.Core.Services;
using ClaudeUsageTray.Core.ViewModels;
using ClaudeUsageTray.Services;
using ClaudeUsageTray.Views;

namespace ClaudeUsageTray;

public partial class App : Application
{
    private HttpClient? _httpClient;
    private TrayIcon? _trayIcon;

    public override void Initialize()
    {
        AvaloniaXamlLoader.Load(this);
    }

    public override void OnFrameworkInitializationCompleted()
    {
        if (ApplicationLifetime is IClassicDesktopStyleApplicationLifetime desktop)
        {
            try
            {
                InitializeApp(desktop);
            }
            catch (Exception ex)
            {
                Console.Error.WriteLine($"Failed to start: {ex}");
                desktop.Shutdown(1);
            }
        }

        base.OnFrameworkInitializationCompleted();
    }

    private void InitializeApp(IClassicDesktopStyleApplicationLifetime desktop)
    {
            desktop.ShutdownMode = ShutdownMode.OnExplicitShutdown;

            var credentialService = new PlatformCredentialService();
            _httpClient = new HttpClient();
            var usageService = new UsageService(_httpClient, credentialService);
            var viewModel = new UsageViewModel(usageService);

            var popup = new UsagePopup { DataContext = viewModel };
            var isRefreshing = false;

            async Task ShowAndRefresh()
            {
                if (isRefreshing) return;
                isRefreshing = true;
                try
                {
                    viewModel.UpdateStatusText();
                    popup.ShowAtTray();
                    await viewModel.RefreshAsync();
                }
                finally
                {
                    isRefreshing = false;
                }
            }

            _trayIcon = new TrayIcon
            {
                Icon = new WindowIcon(AssetLoader.Open(new Uri("avares://ClaudeUsageTray/Assets/icon.ico"))),
                ToolTipText = "Claude Usage",
                Menu = new NativeMenu()
            };

            var showItem = new NativeMenuItem("Show Usage");
            showItem.Click += async (_, _) => await ShowAndRefresh();

            var quitItem = new NativeMenuItem("Quit");
            quitItem.Click += (_, _) =>
            {
                desktop.Shutdown();
            };

            _trayIcon.Menu.Items.Add(showItem);
            _trayIcon.Menu.Items.Add(new NativeMenuItemSeparator());
            _trayIcon.Menu.Items.Add(quitItem);

            _trayIcon.Clicked += async (_, _) =>
            {
                if (popup.IsVisible)
                {
                    popup.Hide();
                }
                else
                {
                    await ShowAndRefresh();
                }
            };

            _trayIcon.IsVisible = true;

            desktop.ShutdownRequested += (_, _) =>
            {
                _trayIcon?.Dispose();
                _httpClient?.Dispose();
            };
    }
}
