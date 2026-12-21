using System;
using System.Diagnostics;
using System.Net.Http;
using System.Reflection;
using System.Text.Json;
using System.Threading.Tasks;

namespace ReWindows
{
    public sealed record UpdateInfo(Version Latest, string Tag, string PageUrl, string? DownloadUrl, string? Sha256, long Size);

    /// <summary>Asks the GitHub releases API whether a newer ReWindows release exists. Never throws.</summary>
    public static class UpdateChecker
    {
        private const string LatestUrl = "https://api.github.com/repos/Synalix/ReWindows/releases/latest";

        public static Version Current { get; } = ParseVersion(
            typeof(UpdateChecker).Assembly.GetCustomAttribute<AssemblyInformationalVersionAttribute>()?.InformationalVersion) ?? new Version(0, 0, 0);

        public static async Task<UpdateInfo?> CheckAsync()
        {
            try
            {
                using var http = new HttpClient { Timeout = TimeSpan.FromSeconds(8) };
                http.DefaultRequestHeaders.UserAgent.ParseAdd("ReWindows-UpdateCheck");
                http.DefaultRequestHeaders.Accept.ParseAdd("application/vnd.github+json");

                using var doc = JsonDocument.Parse(await http.GetStringAsync(LatestUrl));
                string tag = doc.RootElement.GetProperty("tag_name").GetString() ?? "";
                string url = doc.RootElement.GetProperty("html_url").GetString() ?? "";

                if (ParseVersion(tag) is not { } latest || latest <= Current) return null;

                string? download = null, sha = null;
                long size = 0;
                foreach (var asset in doc.RootElement.GetProperty("assets").EnumerateArray())
                {
                    string name = asset.GetProperty("name").GetString() ?? "";
                    if (!name.Equals("ReWindows.exe", StringComparison.OrdinalIgnoreCase)) continue;
                    download = asset.GetProperty("browser_download_url").GetString();
                    size = asset.TryGetProperty("size", out var sz) ? sz.GetInt64() : 0;
                    if (asset.TryGetProperty("digest", out var dg) && dg.GetString() is { } d && d.StartsWith("sha256:"))
                        sha = d["sha256:".Length..];
                    break;
                }
                return new UpdateInfo(latest, tag, url, download, sha, size);
            }
            catch { return null; } // offline, rate limited, no releases: just don't nag
        }

        public static void OpenReleasePage(string url)
        {
            if (!url.StartsWith("https://github.com/Synalix/ReWindows/", StringComparison.OrdinalIgnoreCase)) return;
            Process.Start(new ProcessStartInfo(url) { UseShellExecute = true });
        }

        private static Version? ParseVersion(string? text)
        {
            if (string.IsNullOrWhiteSpace(text)) return null;
            text = text.Trim().TrimStart('v', 'V');
            int cut = text.IndexOfAny(new[] { '+', '-' });
            if (cut >= 0) text = text[..cut];
            return Version.TryParse(text, out var v) ? v : null;
        }
    }
}
