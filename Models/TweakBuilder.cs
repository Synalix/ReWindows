using ReWindows.ViewModels;
using System;
using System.Linq;

namespace ReWindows.Models
{
    /// <summary>
    /// One registry value a tweak owns. <see cref="Revert"/> null means "delete the value" (the Windows default is
    /// that it does not exist). <see cref="OnlyIfKeyExists"/> is for services, so a tweak never creates a bogus service key.
    /// </summary>
    public sealed record RegValue(string Path, string Name, object Apply, object? Revert, bool OnlyIfKeyExists = false)
    {
        public bool IsString => Apply is string;
    }

    /// <summary>Builds Run/Revert/Check for registry-only tweaks from a list of values, so they cannot drift apart.</summary>
    public static class TweakBuilder
    {
        private const string Hklm = "HKEY_LOCAL_MACHINE";
        private const string Hkcu = "HKEY_CURRENT_USER";

        public static RegValue Machine(string subKey, string name, int apply, int? revert) => new($@"{Hklm}\{subKey}", name, apply, revert);
        public static RegValue User(string subKey, string name, int apply, int? revert) => new($@"{Hkcu}\{subKey}", name, apply, revert);
        public static RegValue MachineText(string subKey, string name, string apply, string? revert) => new($@"{Hklm}\{subKey}", name, apply, revert);
        public static RegValue UserText(string subKey, string name, string apply, string? revert) => new($@"{Hkcu}\{subKey}", name, apply, revert);

        /// <summary>Start type of a service (2 auto, 3 manual, 4 disabled). Takes effect after a reboot.</summary>
        public static RegValue Service(string service, int apply, int original) =>
            new($@"{Hklm}\SYSTEM\CurrentControlSet\Services\{service}", "Start", apply, original, OnlyIfKeyExists: true);

        public static Tweak Make(string id, string name, string description, string category, TweakSafety safety, params RegValue[] values) => new()
        {
            Id = id, Name = name, Description = description, Category = category, Safety = safety,
            RunAction = () => { foreach (var v in values) Write(v, v.Apply); },
            RevertAction = () => { foreach (var v in values) { if (v.Revert is null) Delete(v); else Write(v, v.Revert); } },
            CheckAction = () =>
            {
                var present = values.Where(v => !v.OnlyIfKeyExists || RegistryHelper.KeyExists(v.Path)).ToList();
                return present.Count > 0 && present.All(Matches);
            },
        };

        private static void Write(RegValue v, object value)
        {
            if (v.OnlyIfKeyExists && !RegistryHelper.KeyExists(v.Path)) return;
            if (value is string text) RegistryHelper.SetString(v.Path, v.Name, text);
            else RegistryHelper.SetDword(v.Path, v.Name, Convert.ToInt32(value));
        }

        private static void Delete(RegValue v)
        {
            if (v.OnlyIfKeyExists && !RegistryHelper.KeyExists(v.Path)) return;
            RegistryHelper.DeleteValue(v.Path, v.Name);
        }

        private static bool Matches(RegValue v) => v.Apply is string text
            ? RegistryHelper.GetStringOrNull(v.Path, v.Name) == text
            : RegistryHelper.GetDwordOrNull(v.Path, v.Name) == Convert.ToInt32(v.Apply);
    }
}
