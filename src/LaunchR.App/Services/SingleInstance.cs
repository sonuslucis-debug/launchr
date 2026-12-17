using System.Runtime.InteropServices;
using System.Security.Cryptography;
using System.Text;

namespace LaunchR.Services;

/// <summary>
/// Ensures one LaunchR instance per data directory. A second launch asks the running
/// instance to show the Manager window instead of starting another copy.
/// </summary>
public sealed class SingleInstance : IDisposable
{
    private const int HwndBroadcast = 0xFFFF;

    [DllImport("user32.dll", CharSet = CharSet.Unicode)]
    private static extern int RegisterWindowMessage(string lpString);

    [DllImport("user32.dll")]
    private static extern bool PostMessage(IntPtr hWnd, int msg, IntPtr wParam, IntPtr lParam);

    private Mutex? _mutex;
    private bool _ownsMutex;

    public static int ShowManagerMessage { get; } = RegisterWindowMessage("SonusLucis.LaunchR.ShowManager");

    private SingleInstance()
    {
    }

    public bool IsOwner { get; private set; }

    public static SingleInstance Acquire(string dataDirectory)
    {
        var hash = Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(dataDirectory.ToLowerInvariant())))[..16];
        var name = $"Local\\SonusLucis.LaunchR.{hash}";
        var instance = new SingleInstance();
        try
        {
            instance._mutex = new Mutex(initiallyOwned: true, name: name, createdNew: out var createdNew);
            instance.IsOwner = createdNew;
            instance._ownsMutex = createdNew;
        }
        catch (AbandonedMutexException)
        {
            instance.IsOwner = true;
            instance._ownsMutex = true;
        }
        catch
        {
            // If a mutex cannot be created, start normally rather than refusing to run.
            instance.IsOwner = true;
        }
        return instance;
    }

    public void SignalExistingInstance()
    {
        if (ShowManagerMessage != 0)
            PostMessage(new IntPtr(HwndBroadcast), ShowManagerMessage, IntPtr.Zero, IntPtr.Zero);
    }

    public void Dispose()
    {
        if (_mutex is null)
            return;
        if (_ownsMutex)
        {
            try
            {
                _mutex.ReleaseMutex();
            }
            catch
            {
                // Already released or abandoned.
            }
        }
        _mutex.Dispose();
        _mutex = null;
        _ownsMutex = false;
    }
}
