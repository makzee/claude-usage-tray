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

    public override void Initialize()
    {
        AvaloniaXamlLoader.Load(this);
    }

    public override void OnFrameworkInitializationCompleted()
    {
        if (ApplicationLifetime is IClassicDesktopStyleApplicationLifetime desktop)
        {
            desktop.ShutdownMode = ShutdownMode.OnExplicitShutdown;

            var credentialService = new PlatformCredentialService();
            _httpClient = new HttpClient();
            var usageService = new UsageService(_httpClient, credentialService);
            var viewModel = new UsageViewModel(usageService);

            var popup = new UsagePopup { DataContext = viewModel };

            var trayIcon = new TrayIcon
            {
                Icon = new WindowIcon(AssetLoader.Open(new Uri("avares://ClaudeUsageTray/Assets/icon.ico"))),
                ToolTipText = "Claude Usage",
                Menu = new NativeMenu()
            };

            var showItem = new NativeMenuItem("Show Usage");
            showItem.Click += async (_, _) =>
            {
                viewModel.UpdateStatusText();
                popup.ShowAtTray();
                await viewModel.RefreshAsync();
            };

            var quitItem = new NativeMenuItem("Quit");
            quitItem.Click += (_, _) =>
            {
                trayIcon.Dispose();
                desktop.Shutdown();
            };

            trayIcon.Menu.Items.Add(showItem);
            trayIcon.Menu.Items.Add(new NativeMenuItemSeparator());
            trayIcon.Menu.Items.Add(quitItem);

            trayIcon.Clicked += async (_, _) =>
            {
                if (popup.IsVisible)
                {
                    popup.Hide();
                }
                else
                {
                    viewModel.UpdateStatusText();
                    popup.ShowAtTray();
                    await viewModel.RefreshAsync();
                }
            };

            trayIcon.IsVisible = true;
        }

        base.OnFrameworkInitializationCompleted();
    }
}
