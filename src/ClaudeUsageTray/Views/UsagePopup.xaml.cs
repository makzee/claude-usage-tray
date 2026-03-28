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
        Show();
        UpdateLayout();
        PositionAtTray();
        Activate();
    }

    private void PositionAtTray()
    {
        var workArea = SystemParameters.WorkArea;
        Left = workArea.Right - ActualWidth - 8;
        Top = workArea.Bottom - ActualHeight - 8;
    }

    protected override void OnSourceInitialized(EventArgs e)
    {
        base.OnSourceInitialized(e);
        SizeChanged += (_, _) => PositionAtTray();
    }
}
