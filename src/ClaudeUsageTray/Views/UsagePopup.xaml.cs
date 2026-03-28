using System.Windows;
using System.Windows.Input;

namespace ClaudeUsageTray.Views;

public partial class UsagePopup : Window
{
    public UsagePopup()
    {
        InitializeComponent();
        KeyDown += (_, e) =>
        {
            if (e.Key == Key.Escape)
                Hide();
        };

        Deactivated += (_, _) => Hide();
    }

    public void ShowAtTray()
    {
        // Position above the taskbar, near the tray icon area
        var workArea = SystemParameters.WorkArea;
        Left = workArea.Right - ActualWidth - 8;
        Top = workArea.Bottom - ActualHeight - 8;
        Show();
        Activate();
    }

    protected override void OnSourceInitialized(EventArgs e)
    {
        base.OnSourceInitialized(e);
        // After first layout, reposition correctly
        SizeChanged += (_, _) =>
        {
            var workArea = SystemParameters.WorkArea;
            Left = workArea.Right - Width - 8;
            Top = workArea.Bottom - Height - 8;
        };
    }
}
