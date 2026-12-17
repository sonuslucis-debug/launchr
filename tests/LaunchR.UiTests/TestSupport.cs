using System.Diagnostics;
using System.Drawing;
using System.Runtime.InteropServices;
using FlaUI.Core;
using FlaUI.Core.AutomationElements;
using FlaUI.Core.Conditions;
using FlaUI.Core.Definitions;
using FlaUI.Core.Input;
using FlaUI.Core.WindowsAPI;
using FlaUI.UIA3;
using LaunchR.Core;
using Microsoft.Win32;

[assembly: CollectionBehavior(DisableTestParallelization = true)]

namespace LaunchR.UiTests;

/// <summary>Launches the real LaunchR.exe with an isolated data directory for one UI test.</summary>
public sealed class TestApp : IDisposable
{
    private static readonly object Gate = new();

    public TestApp(LaunchRConfig? seed = null, string[]? extraArgs = null, bool start = true, string? autoStartKeyPath = null)
    {
        DataDir = Path.Combine(Path.GetTempPath(), "launchr-uitests", Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(DataDir);
        AutoStartKeyPath = autoStartKeyPath;
        _autoStartCleanupRoot = autoStartKeyPath is not null && autoStartKeyPath.EndsWith(@"\Run", StringComparison.OrdinalIgnoreCase)
            ? autoStartKeyPath[..^4]
            : null;

        if (seed is not null)
        {
            var store = new ConfigStore(DataDir);
            store.Save(seed);
            SeedConfig = store.Load().Config;
        }

        if (start)
            Start(extraArgs ?? Array.Empty<string>());
    }

    private readonly string? _autoStartCleanupRoot;

    public string? AutoStartKeyPath { get; }

    /// <summary>A temporary HKCU key path (ending in \Run) so tests never touch the real Run key.</summary>
    public static string NewAutoStartKeyPath() => $@"Software\LaunchR.UiTests.{Guid.NewGuid():N}\Run";

    public string? ReadTestAutoStartCommand()
    {
        if (AutoStartKeyPath is null)
            return null;
        try
        {
            using var key = Registry.CurrentUser.OpenSubKey(AutoStartKeyPath, writable: false);
            return key?.GetValue("LaunchR") as string;
        }
        catch
        {
            return null;
        }
    }

    public void WriteTestAutoStartCommand(string command)
    {
        if (AutoStartKeyPath is null)
            throw new InvalidOperationException("No test autostart key configured.");
        using var key = Registry.CurrentUser.CreateSubKey(AutoStartKeyPath, writable: true);
        key!.SetValue("LaunchR", command, RegistryValueKind.String);
    }

    public string DataDir { get; }

    public LaunchRConfig? SeedConfig { get; }

    public Process Process { get; private set; } = null!;

    public Application App { get; private set; } = null!;

    public UIA3Automation Automation { get; } = new();

    public static string RepoRoot { get; } = FindRepoRoot();

    public static string BuildConfiguration { get; } =
        AppContext.BaseDirectory.Contains($"{Path.DirectorySeparatorChar}Release{Path.DirectorySeparatorChar}", StringComparison.OrdinalIgnoreCase)
            ? "Release"
            : "Debug";

    public static string AppExe { get; } = Path.Combine(
        RepoRoot, "src", "LaunchR.App", "bin", BuildConfiguration, "net10.0-windows", "LaunchR.exe");

    public string ConfigPath => Path.Combine(DataDir, "collections.json");

    public void Start(params string[] extraArgs)
    {
        var args = new List<string> { "--data-dir", DataDir };
        args.AddRange(extraArgs);
        var startInfo = new ProcessStartInfo
        {
            FileName = AppExe,
            UseShellExecute = false,
            WorkingDirectory = Path.GetDirectoryName(AppExe)!,
        };
        foreach (var arg in args)
            startInfo.ArgumentList.Add(arg);
        if (AutoStartKeyPath is not null)
            startInfo.Environment["LAUNCHR_AUTOSTART_KEY"] = AutoStartKeyPath;

        Process = Process.Start(startInfo) ?? throw new InvalidOperationException("Could not start LaunchR.exe.");
        App = Application.Attach(Process.Id);
    }

    public LaunchRConfig ReadConfig() => new ConfigStore(DataDir).Load().Config;

    public static Process StartSecondInstance(string dataDir, params string[] extraArgs)
    {
        var args = new List<string> { "--data-dir", dataDir };
        args.AddRange(extraArgs);
        var startInfo = new ProcessStartInfo
        {
            FileName = AppExe,
            UseShellExecute = false,
            WorkingDirectory = Path.GetDirectoryName(AppExe)!,
        };
        foreach (var arg in args)
            startInfo.ArgumentList.Add(arg);
        return Process.Start(startInfo) ?? throw new InvalidOperationException("Could not start LaunchR.exe.");
    }

    // ------------------------------------------------------------------
    // Waiting / probing helpers
    // ------------------------------------------------------------------

    public static T WaitFor<T>(Func<T?> probe, Func<T?, bool> isReady, int timeoutMs = 10000, string? what = null)
        where T : class
    {
        var stopwatch = Stopwatch.StartNew();
        T? last = null;
        Exception? lastError = null;
        while (stopwatch.ElapsedMilliseconds < timeoutMs)
        {
            try
            {
                last = probe();
                lastError = null;
                if (isReady(last))
                    return last!;
            }
            catch (Exception ex)
            {
                lastError = ex;
            }
            Thread.Sleep(110);
        }

        throw new TimeoutException(
            $"Timed out waiting for {what ?? typeof(T).Name}. Last={(last is null ? "null" : "not ready")}" +
            (lastError is null ? "" : $" Error={lastError.Message}"));
    }

    public void WaitForConfig(Func<LaunchRConfig, bool> predicate, int timeoutMs = 8000, string? what = null)
    {
        WaitFor(() => ReadConfig(), cfg => cfg is not null && predicate(cfg), timeoutMs, what ?? "configuration change");
    }

    public static void WaitUntil(Func<bool> probe, int timeoutMs = 8000, string? what = null)
    {
        var stopwatch = Stopwatch.StartNew();
        while (stopwatch.ElapsedMilliseconds < timeoutMs)
        {
            try
            {
                if (probe())
                    return;
            }
            catch
            {
                // Keep polling.
            }
            Thread.Sleep(80);
        }
        throw new TimeoutException($"Timed out waiting for {what ?? "condition"}");
    }

    // ------------------------------------------------------------------
    // UIA lookups
    // ------------------------------------------------------------------

    public ConditionFactory Cf => Automation.ConditionFactory;

    public AutomationElement? TryFindTopLevel(string automationId, bool onScreenOnly = false)
    {
        try
        {
            var desktop = Automation.GetDesktop();
            foreach (var element in desktop.FindAllChildren(Cf.ByAutomationId(automationId)))
            {
                if (!onScreenOnly || IsPopupOnScreen(element))
                    return element;
            }
        }
        catch
        {
            // Element disappeared mid-query.
        }
        return null;
    }

    public AutomationElement Manager(bool mustBeVisible = true) =>
        WaitFor(
            () => TryFindTopLevel("ManagerWindow", onScreenOnly: mustBeVisible),
            el => el is not null,
            10000,
            mustBeVisible ? "Manager window" : "Manager window handle");

    public AutomationElement FindChild(AutomationElement root, string automationId) =>
        WaitFor(
            () => TryFindChild(root, automationId),
            el => el is not null,
            6000,
            $"element '{automationId}'");

    public AutomationElement? TryFindChild(AutomationElement root, string automationId)
    {
        try
        {
            return root.FindFirstDescendant(Cf.ByAutomationId(automationId));
        }
        catch
        {
            return null;
        }
    }

    /// <summary>The Manager preview's ItemStatus: "Custom icon" when a custom icon decoded, otherwise "Rocket icon".</summary>
    public string IconPreviewStatus(AutomationElement manager)
    {
        try
        {
            return TryFindChild(manager, "IconPreview")?.Properties.ItemStatus.ValueOrDefault ?? "";
        }
        catch
        {
            return "";
        }
    }

    public void WaitForIconPreviewStatus(AutomationElement manager, string expected, string what)
    {
        WaitUntil(() => IconPreviewStatus(manager) == expected, 5000, what);
    }

    public AutomationElement? TryFindCollectionWindow(string collectionName)
    {
        try
        {
            var desktop = Automation.GetDesktop();
            foreach (var element in desktop.FindAllChildren(Cf.ByAutomationId("CollectionWindow")))
            {
                string name;
                try
                {
                    name = element.Name ?? "";
                }
                catch
                {
                    continue;
                }

                // Window title is "<collection name> — LaunchR" (em dash / hyphen / en dash).
                if (name.Length > collectionName.Length &&
                    name.StartsWith(collectionName, StringComparison.Ordinal) &&
                    name[collectionName.Length] == ' ' &&
                    name[collectionName.Length + 1] is '-' or '–' or '—')
                    return element;
            }
        }
        catch
        {
            // Ignore.
        }
        return null;
    }

    public static Rectangle RectOf(AutomationElement element)
    {
        var r = element.BoundingRectangle;
        return new Rectangle(r.Left, r.Top, r.Width, r.Height);
    }

    /// <summary>A minimized popup sits at -32000 or shrinks to a tiny rect; an open popup is a normal window.</summary>
    public static bool IsPopupOnScreen(AutomationElement? element)
    {
        if (element is null)
            return false;
        try
        {
            var rect = RectOf(element);
            // A single-app popup is only ~102 DIP wide; a minimized window sits at x = -32000.
            return rect.Left > -1000 && rect.Width > 60 && rect.Height > 80;
        }
        catch
        {
            return false;
        }
    }

    public AutomationElement WaitForPopupOpen(string collectionName, int timeoutMs = 8000) =>
        WaitFor(() => TryFindCollectionWindow(collectionName), IsPopupOnScreen, timeoutMs, $"popup '{collectionName}' to open");

    public void WaitForPopupClosed(string collectionName, int timeoutMs = 8000) =>
        WaitUntil(() => !IsPopupOnScreen(TryFindCollectionWindow(collectionName)), timeoutMs, $"popup '{collectionName}' to close");

    public AutomationElement? TryFindTaskbarButton(string appUserModelId)
    {
        try
        {
            var desktop = Automation.GetDesktop();
            var tray = desktop.FindFirstChild(Cf.ByClassName("Shell_TrayWnd"));
            return tray?.FindFirstDescendant(Cf.ByAutomationId("Appid: " + appUserModelId));
        }
        catch
        {
            return null;
        }
    }

    public AutomationElement TaskbarButton(string appUserModelId) =>
        WaitFor(() => TryFindTaskbarButton(appUserModelId), el => el is not null, 8000, $"taskbar button '{appUserModelId}'");

    public void ClickTaskbarButton(string appUserModelId)
    {
        var button = TaskbarButton(appUserModelId);
        var rect = RectOf(button);
        Native.Click(rect.Left + rect.Width / 2, rect.Top + rect.Height / 2);
    }

    public AutomationElement? TryFindDialog(string title)
    {
        // Owned modal dialogs appear in UI Automation as child windows of their owner (Manager).
        try
        {
            var manager = TryFindTopLevel("ManagerWindow");
            if (manager is not null)
            {
                foreach (var window in manager.FindAllDescendants(Cf.ByControlType(ControlType.Window)))
                {
                    try
                    {
                        if (string.Equals(window.Name, title, StringComparison.OrdinalIgnoreCase))
                            return window;
                    }
                    catch
                    {
                        // Ignore windows that disappear mid-query.
                    }
                }
            }
        }
        catch
        {
            // Fall through to a desktop search.
        }

        try
        {
            var desktop = Automation.GetDesktop();
            foreach (var window in desktop.FindAllChildren(Cf.ByClassName("#32770")))
            {
                try
                {
                    if (string.Equals(window.Name, title, StringComparison.OrdinalIgnoreCase))
                        return window;
                }
                catch
                {
                    // Ignore windows that disappear.
                }
            }
        }
        catch
        {
            // Ignore.
        }
        return null;
    }

    public AutomationElement FindDialog(string title, int timeoutMs = 8000) =>
        WaitFor(() => TryFindDialog(title), el => el is not null, timeoutMs, $"file dialog '{title}'");

    /// <summary>
    /// Fills the file name box of a standard Open dialog and confirms it. The dialog's Win32 controls
    /// do not expose UIA patterns here, so WM_SETTEXT and BM_CLICK are sent to their window handles.
    /// </summary>
    public void ChooseFile(string dialogTitle, string filePath)
    {
        var dialog = FindDialog(dialogTitle);
        IntPtr editHwnd = IntPtr.Zero;
        IntPtr openHwnd = IntPtr.Zero;
        IntPtr dialogHwnd = IntPtr.Zero;

        WaitUntil(() =>
        {
            try
            {
                dialogHwnd = new IntPtr(dialog.Properties.NativeWindowHandle.Value);
                foreach (var child in dialog.FindAllDescendants())
                {
                    var id = SafeAutomationId(child) ?? "";
                    var className = SafeClassName(child) ?? "";
                    if (id == "1148" && className == "Edit")
                        editHwnd = new IntPtr(child.Properties.NativeWindowHandle.Value);
                    else if (id == "1" && className == "Button")
                        openHwnd = new IntPtr(child.Properties.NativeWindowHandle.Value);
                }
                return editHwnd != IntPtr.Zero && openHwnd != IntPtr.Zero;
            }
            catch
            {
                return false;
            }
        }, 6000, $"controls of file dialog '{dialogTitle}'");

        Native.SetWindowText(editHwnd, filePath);
        Thread.Sleep(180);
        Native.PostMessageRaw(openHwnd, Native.BmClick, IntPtr.Zero, IntPtr.Zero);
        Thread.Sleep(250);

        if (AppDialogStillExists(dialogTitle))
            Native.SendMessageRaw(dialogHwnd, Native.WmCommand, new IntPtr(1), IntPtr.Zero);

        WaitUntil(() => !AppDialogStillExists(dialogTitle), 6000, $"file dialog '{dialogTitle}' to close");
    }

    private bool AppDialogStillExists(string title)
    {
        try
        {
            var dialog = TryFindDialog(title);
            return dialog is not null;
        }
        catch
        {
            return false;
        }
    }

    private static string? SafeAutomationId(AutomationElement element)
    {
        try
        {
            return element.Properties.AutomationId.ValueOrDefault;
        }
        catch
        {
            return null;
        }
    }

    private static string? SafeClassName(AutomationElement element)
    {
        try
        {
            return element.Properties.ClassName.ValueOrDefault;
        }
        catch
        {
            return null;
        }
    }

    public void Dispose()
    {
        try
        {
            Automation.Dispose();
        }
        catch
        {
            // Ignore.
        }

        try
        {
            if (!Process.HasExited)
            {
                Process.Kill(entireProcessTree: true);
                Process.WaitForExit(4000);
            }
        }
        catch
        {
            // Ignore.
        }

        try
        {
            if (Directory.Exists(DataDir))
                Directory.Delete(DataDir, recursive: true);
        }
        catch
        {
            // Best-effort cleanup.
        }

        try
        {
            if (_autoStartCleanupRoot is not null)
                Registry.CurrentUser.DeleteSubKeyTree(_autoStartCleanupRoot, throwOnMissingSubKey: false);
        }
        catch
        {
            // Best-effort cleanup of the isolated startup registry key.
        }
    }

    private static string FindRepoRoot()
    {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir is not null)
        {
            if (File.Exists(Path.Combine(dir.FullName, "LaunchR.slnx")) ||
                File.Exists(Path.Combine(dir.FullName, "LaunchR.sln")))
                return dir.FullName;
            dir = dir.Parent;
        }
        throw new InvalidOperationException("Could not find the repository root (LaunchR.slnx).");
    }
}

/// <summary>Physical mouse clicks for taskbar buttons and popup tiles.</summary>
public static class Native
{
    private const uint LeftDown = 0x0002;
    private const uint LeftUp = 0x0004;

    public const uint BmClick = 0x00F5;
    public const uint WmCommand = 0x0111;
    private const uint WmSetText = 0x000C;

    [DllImport("user32.dll")]
    private static extern bool SetCursorPos(int x, int y);

    [DllImport("user32.dll")]
    private static extern void mouse_event(uint flags, uint dx, uint dy, uint data, UIntPtr extraInfo);

    [DllImport("user32.dll", EntryPoint = "SendMessageW", CharSet = CharSet.Unicode)]
    private static extern IntPtr SendMessageTextNative(IntPtr hWnd, uint msg, IntPtr wParam, string lParam);

    [DllImport("user32.dll", EntryPoint = "SendMessageW")]
    private static extern IntPtr SendMessageRawNative(IntPtr hWnd, uint msg, IntPtr wParam, IntPtr lParam);

    [DllImport("user32.dll", EntryPoint = "PostMessageW")]
    private static extern bool PostMessageRawNative(IntPtr hWnd, uint msg, IntPtr wParam, IntPtr lParam);

    public static void SetWindowText(IntPtr hWnd, string text) =>
        SendMessageTextNative(hWnd, WmSetText, IntPtr.Zero, text);

    public static IntPtr SendMessageRaw(IntPtr hWnd, uint msg, IntPtr wParam, IntPtr lParam) =>
        SendMessageRawNative(hWnd, msg, wParam, lParam);

    public static bool PostMessageRaw(IntPtr hWnd, uint msg, IntPtr wParam, IntPtr lParam) =>
        PostMessageRawNative(hWnd, msg, wParam, lParam);

    public static void Click(int x, int y)
    {
        SetCursorPos(x, y);
        Thread.Sleep(90);
        mouse_event(LeftDown, 0, 0, 0, UIntPtr.Zero);
        Thread.Sleep(55);
        mouse_event(LeftUp, 0, 0, 0, UIntPtr.Zero);
        Thread.Sleep(60);
    }

    public static void ClickCenter(Rectangle rect) => Click(rect.Left + rect.Width / 2, rect.Top + rect.Height / 2);
}

/// <summary>Small builders for test data.</summary>
public static class TestData
{
    public static LaunchRConfig ConfigWithCollections(params string[] names)
    {
        var config = new LaunchRConfig();
        foreach (var name in names)
            config.Collections.Add(new CollectionConfig { Name = name });
        return config;
    }

    public static CollectionConfig AddApp(this CollectionConfig collection, string name, string target, string args = "", string? id = null)
    {
        collection.Apps.Add(new AppEntry
        {
            Id = id ?? Guid.NewGuid().ToString("N"),
            Name = name,
            Target = target,
            Arguments = args,
        });
        return collection;
    }

    public static string CreateMarkerLauncher(string directory, string markerName = "marker.txt")
    {
        var marker = Path.Combine(directory, markerName);
        var script = Path.Combine(directory, "launch-test.cmd");
        File.WriteAllText(script, $"@echo launched> \"{marker}\"\r\n@exit /b 0\r\n");
        return script;
    }
}
