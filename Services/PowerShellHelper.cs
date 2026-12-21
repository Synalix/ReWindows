using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;

namespace ReWindows
{
    public sealed record CommandResult(bool Success, int ExitCode, string StandardOutput, string StandardError)
    {
        public string CombinedOutput => string.Join(
            Environment.NewLine,
            new[] { StandardOutput, StandardError }.Where(text => !string.IsNullOrWhiteSpace(text)));
    }

    public static class PowerShellHelper
    {
        public static bool IsAppInstalled(string packageName)
        {
            var result = RunPowerShell($"Get-AppxPackage -Name '{EscapePowerShellLiteral(packageName)}' | Select-Object -ExpandProperty Name");
            return result.Success && !string.IsNullOrWhiteSpace(result.StandardOutput);
        }

        public static HashSet<string> GetInstalledAppNames()
        {
            var result = RunPowerShell("Get-AppxPackage | Select-Object -ExpandProperty Name", timeoutMs: 60000);
            var names = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            if (!result.Success) return names;

            foreach (var line in result.StandardOutput.Split('\n', StringSplitOptions.RemoveEmptyEntries))
            {
                var trimmed = line.Trim();
                if (trimmed.Length > 0) names.Add(trimmed);
            }
            return names;
        }

        public static CommandResult RemoveApp(string packageName)
        {
            return RunPowerShell($"Get-AppxPackage -Name '{EscapePowerShellLiteral(packageName)}' | Remove-AppxPackage");
        }

        public static CommandResult ReinstallApp(string winGetId, string wingetSource)
        {
            if (string.IsNullOrWhiteSpace(winGetId))
                return new CommandResult(false, -1, string.Empty, "Missing winget package ID.");

            if (string.IsNullOrWhiteSpace(wingetSource))
                return new CommandResult(false, -1, string.Empty, $"Missing winget source for {winGetId}.");

            return RunProcess(WingetExe(), $"install --id \"{EscapeProcessArgument(winGetId)}\" --source \"{EscapeProcessArgument(wingetSource)}\" --exact --silent --accept-source-agreements --accept-package-agreements");
        }

        // The winget alias lives in the user's WindowsApps folder, which a freshly installed winget adds to PATH only for new processes.
        private static string WingetExe()
        {
            string alias = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                "Microsoft", "WindowsApps", "winget.exe");
            return File.Exists(alias) ? alias : "winget";
        }

        public static bool IsWingetAvailable() => RunProcess(WingetExe(), "--version", 15000).Success;

        /// <summary>
        /// Installs winget from Microsoft: first by registering the App Installer package Windows already carries, and if
        /// that is not enough through the official Microsoft.WinGet.Client module. Success means winget now runs.
        /// </summary>
        public static CommandResult InstallWinget()
        {
            const string script =
                "$ErrorActionPreference='Stop'; $exe=Join-Path $env:LOCALAPPDATA 'Microsoft\\WindowsApps\\winget.exe'; " +
                "try { Add-AppxPackage -RegisterByFamilyName -MainPackage Microsoft.DesktopAppInstaller_8wekyb3d8bbwe } catch { }; " +
                "if (-not (Test-Path $exe)) { " +
                "[Net.ServicePointManager]::SecurityProtocol=[Net.SecurityProtocolType]::Tls12; " +
                "Install-PackageProvider -Name NuGet -Force -Scope CurrentUser | Out-Null; " +
                "Install-Module Microsoft.WinGet.Client -Force -Scope CurrentUser -Repository PSGallery | Out-Null; " +
                "Import-Module Microsoft.WinGet.Client; Repair-WinGetPackageManager -Latest -Force }";
            var result = RunPowerShell(script, 300000);
            if (!result.Success) return result;
            return IsWingetAvailable()
                ? result
                : new CommandResult(false, result.ExitCode, result.StandardOutput, "winget was installed but could not be started. Sign out and in again, then retry.");
        }

        public static CommandResult SetHibernation(bool enabled)
        {
            var result = RunProcess("powercfg.exe", enabled ? "/hibernate on" : "/hibernate off");
            if (!result.Success)
                throw new InvalidOperationException(result.CombinedOutput.Trim() is { Length: > 0 } msg ? msg : "powercfg failed.");
            return result;
        }

        private const string UltimatePlanGuid = "e9a42b02-d5df-448d-aa00-03f14749eb61";
        private const string BalancedPlanGuid = "381b4222-f694-41f0-9685-ff5bb260df2e";

        public static bool IsUltimatePlanActive() =>
            RunProcess("powercfg.exe", "/getactivescheme", 10000).StandardOutput.Contains(UltimatePlanGuid, StringComparison.OrdinalIgnoreCase);

        /// <summary>Switches between the hidden Ultimate Performance plan and Balanced. Throws on failure.</summary>
        public static void SetUltimatePlan(bool ultimate)
        {
            if (ultimate)
            {
                // Creating a scheme with its own GUID is a no-op error if it already exists, so ignore that result.
                RunProcess("powercfg.exe", $"-duplicatescheme {UltimatePlanGuid} {UltimatePlanGuid}", 10000);
            }
            var result = RunProcess("powercfg.exe", $"/setactive {(ultimate ? UltimatePlanGuid : BalancedPlanGuid)}", 10000);
            if (!result.Success)
                throw new InvalidOperationException(result.CombinedOutput.Trim() is { Length: > 0 } msg ? msg : "powercfg failed.");
        }

        /// <summary>
        /// Creates a System Restore point and checks that a new one really exists afterwards (Windows can report success
        /// without creating one). The once-per-24-hours limit is lifted for the call and restored. Needs administrator rights.
        /// Success means a new restore point was confirmed.
        /// </summary>
        public static CommandResult CreateRestorePoint(string description)
        {
            const string key = @"HKEY_LOCAL_MACHINE\SOFTWARE\Microsoft\Windows NT\CurrentVersion\SystemRestore";
            const string name = "SystemRestorePointCreationFrequency";
            string script =
                "$before=(Get-ComputerRestorePoint -ErrorAction SilentlyContinue | Measure-Object SequenceNumber -Maximum).Maximum; " +
                "Enable-ComputerRestore -Drive ($env:SystemDrive + '\\') -ErrorAction Stop; " +
                $"Checkpoint-Computer -Description '{EscapePowerShellLiteral(description)}' -RestorePointType MODIFY_SETTINGS -ErrorAction Stop; " +
                "$after=(Get-ComputerRestorePoint -ErrorAction Stop | Measure-Object SequenceNumber -Maximum).Maximum; " +
                "if ($after -gt $before) { 'CREATED' } else { throw 'Windows reported success but no new restore point exists.' }";

            // The 24-hour limit is lifted from C# rather than inside the script, so it is put back even when the script times out and is killed.
            int? previous = RegistryHelper.GetDwordOrNull(key, name);
            CommandResult result;
            try
            {
                RegistryHelper.SetDword(key, name, 0);
                result = RunPowerShell(script, 120000);
            }
            catch (Exception ex)
            {
                return new CommandResult(false, -1, string.Empty, ex.Message);
            }
            finally
            {
                try
                {
                    if (previous is { } old) RegistryHelper.SetDword(key, name, old);
                    else RegistryHelper.DeleteValue(key, name);
                }
                catch { }
            }
            return result.Success && !result.StandardOutput.Contains("CREATED")
                ? new CommandResult(false, result.ExitCode, result.StandardOutput, "Restore point could not be confirmed.")
                : result;
        }

        private static CommandResult RunPowerShell(string command, int timeoutMs = 30000)
        {
            // -EncodedCommand takes the script as base64 UTF-16, so quotes in it can never break the command line.
            string encoded = Convert.ToBase64String(System.Text.Encoding.Unicode.GetBytes("$ProgressPreference='SilentlyContinue'; " + command));
            var result = RunProcess("powershell.exe", $"-NoLogo -NoProfile -NonInteractive -ExecutionPolicy Bypass -OutputFormat Text -EncodedCommand {encoded}", timeoutMs);
            return new CommandResult(result.Success, result.ExitCode, result.StandardOutput, CleanErrorText(result.StandardError));
        }

        // With -EncodedCommand PowerShell writes errors to stderr as CLIXML. Turn that back into the plain message.
        private static string CleanErrorText(string text)
        {
            if (!text.StartsWith("#< CLIXML", StringComparison.Ordinal)) return text;
            var lines = System.Text.RegularExpressions.Regex.Matches(text, "<S S=\"Error\">(.*?)</S>", System.Text.RegularExpressions.RegexOptions.Singleline)
                .Select(m => System.Net.WebUtility.HtmlDecode(m.Groups[1].Value).Replace("_x000D__x000A_", "\n").Replace("_x000D_", "").Replace("_x000A_", "\n"));
            return string.Join("\n", lines).Trim();
        }

        private static CommandResult RunProcess(string fileName, string arguments, int timeoutMs = 30000)
        {
            try
            {
                var startInfo = new ProcessStartInfo
                {
                    FileName = fileName,
                    Arguments = arguments,
                    RedirectStandardOutput = true,
                    RedirectStandardError = true,
                    UseShellExecute = false,
                    CreateNoWindow = true
                };

                using var process = Process.Start(startInfo);
                if (process is null)
                    return new CommandResult(false, -1, string.Empty, $"Failed to start {fileName}.");

                // Read both streams concurrently: reading them one after the other can deadlock
                // when the child fills the stderr pipe, and ReadToEnd would also ignore the timeout.
                var outputTask = process.StandardOutput.ReadToEndAsync();
                var errorTask = process.StandardError.ReadToEndAsync();

                if (!process.WaitForExit(timeoutMs))
                {
                    try { process.Kill(entireProcessTree: true); } catch { }
                    return new CommandResult(false, -1, string.Empty, $"Process timed out after {timeoutMs / 1000} seconds.");
                }

                process.WaitForExit(); // flush the async readers
                return new CommandResult(process.ExitCode == 0, process.ExitCode, outputTask.Result, errorTask.Result);
            }
            catch (Exception ex)
            {
                return new CommandResult(false, -1, string.Empty, ex.Message);
            }
        }

        private static string EscapePowerShellLiteral(string value)
        {
            return value.Replace("'", "''");
        }

        private static string EscapeProcessArgument(string value)
        {
            return value.Replace("\"", "\\\"");
        }
    }
}
