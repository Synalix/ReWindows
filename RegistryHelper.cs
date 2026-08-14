using Microsoft.Win32;

namespace ReWindows
{
    public static class RegistryHelper
    {
        private static (RegistryKey Base, string SubKey)? Resolve(string path)
        {
            int sep = path.IndexOf('\\');
            if (sep <= 0) return null;

            string root = path[..sep];
            string subKey = path[(sep + 1)..];

            RegistryKey? baseKey = root switch
            {
                "HKEY_LOCAL_MACHINE" => Registry.LocalMachine,
                "HKEY_CURRENT_USER"  => Registry.CurrentUser,
                "HKEY_USERS"         => Registry.Users,
                "HKEY_CLASSES_ROOT"  => Registry.ClassesRoot,
                _                    => null,
            };
            return baseKey is null ? null : (baseKey, subKey);
        }

        public static void SetDword(string path, string keyName, int value)
        {
            try
            {
                if (Resolve(path) is not { } r) return;
                using var key = r.Base.CreateSubKey(r.SubKey, true);
                key?.SetValue(keyName, value, RegistryValueKind.DWord);
            }
            catch { }
        }

        public static int GetDword(string path, string keyName, int defaultValue = 0)
        {
            try
            {
                if (Resolve(path) is not { } r) return defaultValue;
                using var key = r.Base.OpenSubKey(r.SubKey);
                return key?.GetValue(keyName) is int i ? i : defaultValue;
            }
            catch { return defaultValue; }
        }

        public static int? GetDwordOrNull(string path, string keyName)
        {
            try
            {
                if (Resolve(path) is not { } r) return null;
                using var key = r.Base.OpenSubKey(r.SubKey);
                return key?.GetValue(keyName) is int i ? i : null;
            }
            catch { return null; }
        }

        public static void SetString(string path, string keyName, string value)
        {
            try
            {
                if (Resolve(path) is not { } r) return;
                using var key = r.Base.CreateSubKey(r.SubKey, true);
                key?.SetValue(keyName, value, RegistryValueKind.String);
            }
            catch { }
        }

        public static string GetString(string path, string keyName, string defaultValue = "")
        {
            try
            {
                if (Resolve(path) is not { } r) return defaultValue;
                using var key = r.Base.OpenSubKey(r.SubKey);
                return key?.GetValue(keyName) is string s ? s : defaultValue;
            }
            catch { return defaultValue; }
        }

        public static string? GetStringOrNull(string path, string keyName)
        {
            try
            {
                if (Resolve(path) is not { } r) return null;
                using var key = r.Base.OpenSubKey(r.SubKey);
                return key?.GetValue(keyName) is string s ? s : null;
            }
            catch { return null; }
        }

        public static bool KeyExists(string path)
        {
            try
            {
                if (Resolve(path) is not { } r) return false;
                using var key = r.Base.OpenSubKey(r.SubKey);
                return key is not null;
            }
            catch { return false; }
        }

        public static void CreateKey(string path)
        {
            try
            {
                if (Resolve(path) is not { } r) return;
                using var key = r.Base.CreateSubKey(r.SubKey, true);
            }
            catch { }
        }

        public static void DeleteKey(string path)
        {
            try
            {
                if (Resolve(path) is not { } r) return;
                r.Base.DeleteSubKeyTree(r.SubKey, false);
            }
            catch { }
        }

        public static void DeleteValue(string path, string keyName)
        {
            try
            {
                if (Resolve(path) is not { } r) return;
                using var key = r.Base.OpenSubKey(r.SubKey, true);
                key?.DeleteValue(keyName, false);
            }
            catch { }
        }
    }
}
