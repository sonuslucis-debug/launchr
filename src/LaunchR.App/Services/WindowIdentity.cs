using System.Runtime.InteropServices;

namespace LaunchR.Services;

/// <summary>Gives each collection window its own AppUserModelID so Windows 11 shows separate taskbar buttons.</summary>
public static class WindowIdentity
{
    public const string ManagerAppId = "SonusLucis.LaunchR.Manager";

    private const string AppUserModelIdKey = "9F4C2855-9F79-4B39-A8D0-E1D42DE1D5F3";

    public static string CollectionAppId(string collectionId) => $"SonusLucis.LaunchR.Collection.{collectionId}";

    public static void SetAppUserModelId(IntPtr hwnd, string appId, string? displayName = null)
    {
        if (hwnd == IntPtr.Zero || string.IsNullOrWhiteSpace(appId))
            return;

        try
        {
            var iid = new Guid("886D8EEB-8CF2-4446-8D02-CDBA1DBDCF99");
            var hr = SHGetPropertyStoreForWindow(hwnd, ref iid, out var store);
            if (hr != 0 || store is null)
                return;

            try
            {
                var idKey = new PropertyKey { FormatId = new Guid(AppUserModelIdKey), PropertyId = 5 };
                SetString(store, idKey, appId);

                if (!string.IsNullOrWhiteSpace(displayName))
                {
                    // PKEY_AppUserModel_RelaunchDisplayNameResource: gives the taskbar group a friendly name.
                    var nameKey = new PropertyKey { FormatId = new Guid(AppUserModelIdKey), PropertyId = 4 };
                    SetString(store, nameKey, displayName);
                }

                store.Commit();
            }
            finally
            {
                Marshal.ReleaseComObject(store);
            }
        }
        catch
        {
            // Taskbar identity is best effort; the window still works without it.
        }
    }

    private static void SetString(IPropertyStore store, PropertyKey key, string value)
    {
        var prop = new PropVariant { VariantType = 31, Pointer = Marshal.StringToCoTaskMemUni(value) };
        try
        {
            store.SetValue(ref key, ref prop);
        }
        finally
        {
            Marshal.FreeCoTaskMem(prop.Pointer);
        }
    }

    [DllImport("shell32.dll")]
    private static extern int SHGetPropertyStoreForWindow(IntPtr hwnd, ref Guid iid, out IPropertyStore? propertyStore);

    [ComImport]
    [Guid("886D8EEB-8CF2-4446-8D02-CDBA1DBDCF99")]
    [InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    private interface IPropertyStore
    {
        void GetCount(out uint cProps);
        void GetAt(uint iProp, out PropertyKey pkey);
        void GetValue(ref PropertyKey key, out PropVariant pv);
        void SetValue(ref PropertyKey key, ref PropVariant pv);
        void Commit();
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct PropertyKey
    {
        public Guid FormatId;
        public uint PropertyId;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct PropVariant
    {
        public ushort VariantType;
        public ushort Reserved1;
        public ushort Reserved2;
        public ushort Reserved3;
        public IntPtr Pointer;
        public IntPtr Pointer2;
    }
}
