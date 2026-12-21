using System;
using System.Diagnostics;
using System.IO;
using System.Net.Http;
using System.Security.Cryptography;
using System.Threading;
using System.Threading.Tasks;

namespace ReWindows
{
    /// <summary>
    /// Downloads a release exe next to the running one and swaps it in. Windows lets a running exe be renamed but not
    /// overwritten, so the running file becomes ReWindows.exe.old and the new one takes its name. The next launch is
    /// the new version; "Restart now" simply launches it right away.
    /// </summary>
    public static class UpdateInstaller
    {
        private static string ExePath => Environment.ProcessPath ?? throw new InvalidOperationException("Cannot locate the running exe.");
        private static string NewPath => ExePath + ".new";
        private static string OldPath => ExePath + ".old";

        public static bool CanSelfUpdate =>
            Environment.ProcessPath is { } p && string.Equals(Path.GetFileName(p), "ReWindows.exe", StringComparison.OrdinalIgnoreCase);

        /// <summary>Removes files left over from a previous update. Safe to call on every start.</summary>
        public static void CleanUp()
        {
            foreach (var path in new[] { NewPath, OldPath })
                try { if (File.Exists(path)) File.Delete(path); } catch { /* still in use: next time */ }
        }

        public static async Task DownloadAndStageAsync(UpdateInfo update, IProgress<double> progress, CancellationToken ct = default)
        {
            if (!CanSelfUpdate) throw new InvalidOperationException("Updates can only be installed from the published ReWindows.exe.");
            if (update.DownloadUrl is not { } url || !Uri.TryCreate(url, UriKind.Absolute, out var uri) || uri.Scheme != Uri.UriSchemeHttps)
                throw new InvalidOperationException("This release has no downloadable exe.");
            // Only GitHub serves release files. Refuse anything else, and refuse a release GitHub gave no checksum for.
            if (uri.Host != "github.com" && !uri.Host.EndsWith(".githubusercontent.com", StringComparison.OrdinalIgnoreCase))
                throw new InvalidOperationException("The download is not hosted by GitHub, so it was refused.");
            if (string.IsNullOrWhiteSpace(update.Sha256))
                throw new InvalidOperationException("GitHub did not provide a checksum for this release, so it was not installed.");

            try
            {
                using var http = new HttpClient { Timeout = Timeout.InfiniteTimeSpan };
                http.DefaultRequestHeaders.UserAgent.ParseAdd("ReWindows-Updater");
                using var response = await http.GetAsync(uri, HttpCompletionOption.ResponseHeadersRead, ct);
                response.EnsureSuccessStatusCode();

                long total = response.Content.Headers.ContentLength ?? update.Size;
                using var hash = SHA256.Create();
                long done = 0;
                await using (var source = await response.Content.ReadAsStreamAsync(ct))
                await using (var target = new FileStream(NewPath, FileMode.Create, FileAccess.Write, FileShare.None, 81920, true))
                {
                    var buffer = new byte[81920];
                    int read;
                    while ((read = await source.ReadAsync(buffer, ct)) > 0)
                    {
                        await target.WriteAsync(buffer.AsMemory(0, read), ct);
                        hash.TransformBlock(buffer, 0, read, null, 0);
                        done += read;
                        if (total > 0) progress.Report(done * 100.0 / total);
                    }
                    hash.TransformFinalBlock(Array.Empty<byte>(), 0, 0);
                }

                if (response.Content.Headers.ContentLength is { } expectedLength && done != expectedLength)
                    throw new InvalidOperationException("The download was incomplete, so it was discarded.");

                if (!string.Equals(Convert.ToHexString(hash.Hash!), update.Sha256, StringComparison.OrdinalIgnoreCase))
                    throw new InvalidOperationException("The downloaded file did not match GitHub's checksum, so it was discarded.");

                Swap();
            }
            catch
            {
                try { if (File.Exists(NewPath)) File.Delete(NewPath); } catch { }
                throw;
            }
        }

        private static void Swap()
        {
            if (File.Exists(OldPath)) File.Delete(OldPath);
            File.Move(ExePath, OldPath);
            try { File.Move(NewPath, ExePath); }
            catch { File.Move(OldPath, ExePath); throw; } // put the working version back
        }

        public static void LaunchInstalledVersion() =>
            Process.Start(new ProcessStartInfo(ExePath) { UseShellExecute = true, WorkingDirectory = Path.GetDirectoryName(ExePath)! });
    }
}
