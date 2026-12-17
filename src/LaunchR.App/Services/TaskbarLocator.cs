using System.Windows;
using System.Windows.Automation;

namespace LaunchR.Services;

/// <summary>Finds a collection's taskbar button rectangle through Windows UI Automation.</summary>
public static class TaskbarLocator
{
    public static PixelRect? FindButton(string appUserModelId)
    {
        if (string.IsNullOrWhiteSpace(appUserModelId))
            return null;

        try
        {
            var root = AutomationElement.RootElement;
            if (root is null)
                return null;

            var condition = new AndCondition(
                new PropertyCondition(AutomationElement.AutomationIdProperty, "Appid: " + appUserModelId),
                new PropertyCondition(AutomationElement.ClassNameProperty, "Taskbar.TaskListButtonAutomationPeer"));

            foreach (var trayClass in new[] { "Shell_TrayWnd", "Shell_SecondaryTrayWnd" })
            {
                var tray = root.FindFirst(
                    TreeScope.Children,
                    new PropertyCondition(AutomationElement.ClassNameProperty, trayClass));
                if (tray is null)
                    continue;

                var button = tray.FindFirst(TreeScope.Descendants, condition);
                if (button is null)
                    continue;

                var rect = button.Current.BoundingRectangle;
                if (!rect.IsEmpty && rect.Width > 0 && rect.Height > 0)
                {
                    return new PixelRect(
                        (int)Math.Round(rect.Left),
                        (int)Math.Round(rect.Top),
                        (int)Math.Round(rect.Right),
                        (int)Math.Round(rect.Bottom));
                }
            }
        }
        catch
        {
            // If UI Automation is unavailable, the popup falls back to bottom-centre placement.
        }

        return null;
    }
}
