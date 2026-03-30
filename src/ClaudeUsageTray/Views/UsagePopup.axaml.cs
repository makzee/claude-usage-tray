using System.Runtime.InteropServices;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;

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
        PositionAtTray();
        Activate();
    }

    private void PositionAtTray()
    {
        var screen = Screens.Primary;
        if (screen is null) return;

        var workArea = screen.WorkingArea;
        var scaling = screen.Scaling;

        var areaWidth = workArea.Width / scaling;
        var areaHeight = workArea.Height / scaling;
        var areaX = workArea.X / scaling;
        var areaY = workArea.Y / scaling;

        if (RuntimeInformation.IsOSPlatform(OSPlatform.OSX))
        {
            // macOS: top-right (menu bar is at top)
            Position = new PixelPoint(
                (int)((areaX + areaWidth - Width - 8) * scaling),
                (int)((areaY + 8) * scaling));
        }
        else
        {
            // Windows/Linux: bottom-right (taskbar is at bottom)
            Position = new PixelPoint(
                (int)((areaX + areaWidth - Width - 8) * scaling),
                (int)((areaY + areaHeight - Height - 8) * scaling));
        }
    }
}
