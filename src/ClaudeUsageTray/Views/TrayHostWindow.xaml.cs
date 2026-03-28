using System.Windows;
using ClaudeUsageTray.ViewModels;

namespace ClaudeUsageTray.Views;

public partial class TrayHostWindow : Window
{
    private readonly UsageViewModel _viewModel;
    private readonly UsagePopup _popup;

    public TrayHostWindow(UsageViewModel viewModel)
    {
        InitializeComponent();

        _viewModel = viewModel;
        _popup = new UsagePopup { DataContext = _viewModel };
    }

    private async void TrayIcon_TrayLeftMouseDown(object sender, RoutedEventArgs e)
    {
        await TogglePopup();
    }

    private async void ShowUsage_Click(object sender, RoutedEventArgs e)
    {
        await ShowPopup();
    }

    private void Quit_Click(object sender, RoutedEventArgs e)
    {
        TrayIcon.Dispose();
        Application.Current.Shutdown();
    }

    private async Task ShowPopup()
    {
        _viewModel.UpdateStatusText();
        _popup.ShowAtTray();
        await _viewModel.RefreshAsync();
    }

    private async Task TogglePopup()
    {
        if (_popup.IsVisible)
        {
            _popup.Hide();
        }
        else
        {
            await ShowPopup();
        }
    }
}
