using Avalonia.Controls.Notifications;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using ReWindows.Models;
using SukiUI.Dialogs;
using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Linq;
using System.Threading.Tasks;

namespace ReWindows.ViewModels
{
    public partial class MainWindowViewModel : ViewModelBase
    {
        public ISukiDialogManager DialogManager { get; } = new SukiDialogManager();
        public SettingsViewModel Settings { get; } = new();
        public UpdateViewModel Updates { get; } = new();
        public bool IsAdmin { get; } = AdminHelper.IsRunningAsAdmin();

        private readonly List<Tweak> _tweaks = TweakCatalog.Create().OrderBy(t => t.Name).ToList();
        private readonly List<BloatApp> _apps = AppCatalog.Create();

        public IReadOnlyList<Tweak> AllTweaks => _tweaks;
        public IReadOnlyList<BloatApp> AllApps => _apps;
        public IReadOnlyList<TweakGroup> TweakGroups { get; }
        public IReadOnlyList<AppGroup> AppGroups { get; }

        [ObservableProperty] private string _searchText = "";
        [ObservableProperty] private string _categoryFilter = "All";

        [NotifyPropertyChangedFor(nameof(CanRun))]
        [NotifyCanExecuteChangedFor(nameof(ApplyWithConfirmationCommand))]
        [NotifyCanExecuteChangedFor(nameof(RevertWithConfirmationCommand))]
        [NotifyCanExecuteChangedFor(nameof(RemoveAppsWithConfirmationCommand))]
        [NotifyCanExecuteChangedFor(nameof(ReinstallAppsWithConfirmationCommand))]
        [ObservableProperty] private bool _isBusy;

        [ObservableProperty] private string _statusText = "";
        [ObservableProperty] private bool _hasNoTweakResults;
        [ObservableProperty] private bool _hasNoAppResults;
        [ObservableProperty] private bool _isScanningApps = true;

        [ObservableProperty] private int _selectedTweakCount;
        [ObservableProperty] private int _appliedTweakCount;
        [ObservableProperty] private int _selectedAppCount;
        [ObservableProperty] private int _installedAppCount;

        public bool CanRun => !IsBusy;
        public int TotalTweakCount => _tweaks.Count;
        public int TotalAppCount => _apps.Count;

        private bool _started;

        public MainWindowViewModel()
        {
            TweakGroups = new[] { "Debloat", "Privacy", "Performance", "Improve" }
                .Select(c => new TweakGroup(c, _tweaks.Where(t => t.Category == c).ToList()))
                .ToList();

            AppGroups = new[]
            {
                new AppGroup("Microsoft apps", _apps.Where(a => a.Category == AppCategory.Microsoft).ToList()),
                new AppGroup("AI features",    _apps.Where(a => a.Category == AppCategory.AI).ToList()),
                new AppGroup("Games",          _apps.Where(a => a.Category == AppCategory.Games).ToList()),
                new AppGroup("Third party",    _apps.Where(a => a.Category == AppCategory.ThirdParty).ToList()),
            };

            foreach (var t in _tweaks) t.PropertyChanged += OnItemChanged;
            foreach (var a in _apps) a.PropertyChanged += OnItemChanged;
        }

        /// <summary>
        /// Reads the current state of every tweak and app off the UI thread. Called once after the
        /// window is shown, so startup and the XAML designer never touch the registry or PowerShell.
        /// </summary>
        public async Task StartAsync()
        {
            if (_started) return;
            _started = true;

            await RefreshTweakStatesAsync();
            await RefreshAppStatesAsync();
            if (Settings.CheckForUpdates) await Updates.CheckAsync();
        }

        private async Task RefreshTweakStatesAsync()
        {
            var states = await Task.Run(() => _tweaks.Select(t => t.CheckAction?.Invoke() ?? false).ToArray());
            for (int i = 0; i < _tweaks.Count; i++)
                _tweaks[i].IsApplied = states[i];
        }

        private async Task RefreshAppStatesAsync()
        {
            IsScanningApps = true;
            var installed = await Task.Run(PowerShellHelper.GetInstalledAppNames);
            foreach (var app in _apps)
                app.IsInstalled = installed.Contains(app.PackageName);
            IsScanningApps = false;
        }

        // ---- filtering and selection ------------------------------------------------------

        private void OnItemChanged(object? sender, PropertyChangedEventArgs e)
        {
            if (e.PropertyName is nameof(Tweak.IsChecked) or nameof(Tweak.IsApplied) or nameof(BloatApp.IsInstalled))
                RecountItems();
        }

        private void RecountItems()
        {
            SelectedTweakCount = _tweaks.Count(t => t.IsChecked);
            AppliedTweakCount = _tweaks.Count(t => t.IsApplied);
            SelectedAppCount = _apps.Count(a => a.IsChecked);
            InstalledAppCount = _apps.Count(a => a.IsInstalled);
        }

        partial void OnSearchTextChanged(string value) => ApplyFilter();
        partial void OnCategoryFilterChanged(string value) => ApplyFilter();

        [RelayCommand]
        private void SetCategory(string category) => CategoryFilter = category;

        private void ApplyFilter()
        {
            string q = SearchText.Trim();
            bool Match(string name, string description) =>
                q.Length == 0 ||
                name.Contains(q, StringComparison.OrdinalIgnoreCase) ||
                description.Contains(q, StringComparison.OrdinalIgnoreCase);

            foreach (var t in _tweaks) t.IsVisible = Match(t.Name, t.Description);
            foreach (var a in _apps) a.IsVisible = Match(a.Name, a.Description);

            foreach (var g in TweakGroups)
                g.IsVisible = (CategoryFilter == "All" || CategoryFilter == g.Title) && g.Items.Any(t => t.IsVisible);
            foreach (var g in AppGroups)
                g.IsVisible = g.Items.Any(a => a.IsVisible);

            HasNoTweakResults = !TweakGroups.Any(g => g.IsVisible);
            HasNoAppResults = !AppGroups.Any(g => g.IsVisible);
        }

        [RelayCommand]
        private void SelectTweaks(string mode)
        {
            // "Clear" empties everything, including items hidden by the filter.
            foreach (var t in _tweaks)
            {
                if (mode == "None") { t.IsChecked = false; continue; }
                bool inView = t.IsVisible && (CategoryFilter == "All" || t.Category == CategoryFilter);
                if (!inView) continue;
                t.IsChecked = mode == "All" || t.Safety == TweakSafety.Safe;
            }
        }

        [RelayCommand]
        private void SelectApps(string mode)
        {
            foreach (var a in _apps)
            {
                if (mode == "None") a.IsChecked = false;
                else if (a.IsVisible) a.IsChecked = true;
            }
        }

        // ---- tweaks ----------------------------------------------------------------------

        [RelayCommand]
        private void RestartAsAdmin() => AdminHelper.RestartAsAdmin();

        private bool EnsureAdmin()
        {
            if (IsAdmin) return true;

            DialogManager.CreateDialog()
                .WithTitle("Administrator Required")
                .WithContent("Most tweaks write to protected parts of the registry. ReWindows will restart with elevated permissions. Continue?")
                .OfType(NotificationType.Warning)
                .WithActionButton("Cancel", _ => { }, true)
                .WithActionButton("Restart as Admin", _ => AdminHelper.RestartAsAdmin(), true, "Flat")
                .TryShow();
            return false;
        }

        [RelayCommand(CanExecute = nameof(CanRun))]
        private void ApplyWithConfirmation()
        {
            if (!EnsureAdmin()) return;

            var selected = _tweaks.Where(t => t.IsChecked).ToList();
            if (selected.Count == 0)
            {
                StatusText = "Select at least one tweak first.";
                return;
            }

            var applied = selected.Where(t => t.IsApplied).ToList();
            var notApplied = selected.Where(t => !t.IsApplied).ToList();
            bool hasDangerous = selected.Any(t => t.Safety == TweakSafety.Dangerous);

            if (applied.Count > 0 && notApplied.Count > 0)
            {
                DialogManager.CreateDialog()
                    .WithTitle("Some Tweaks Already Applied")
                    .WithContent($"{applied.Count} of your selected tweaks are already applied. What would you like to do?")
                    .WithActionButton("Cancel", _ => { }, true)
                    .WithActionButton("Apply New Only", dlg => _ = RunTweaksAsync(notApplied, revert: false), true, "Flat")
                    .WithActionButton("Reapply All", dlg => _ = RunTweaksAsync(selected, revert: false), true, "Flat")
                    .TryShow();
            }
            else if (applied.Count > 0)
            {
                DialogManager.CreateDialog()
                    .WithTitle("Already Applied")
                    .WithContent("All selected tweaks are already applied. Do you want to reapply them anyway?")
                    .WithActionButton("Cancel", _ => { }, true)
                    .WithActionButton("Reapply", dlg => _ = RunTweaksAsync(selected, revert: false), true, "Flat")
                    .TryShow();
            }
            else
            {
                DialogManager.CreateDialog()
                    .WithTitle("Confirm Actions")
                    .WithContent(hasDangerous
                        ? "Warning: Some selected tweaks may affect system stability. Proceed?"
                        : $"Apply {selected.Count} selected tweak(s)?")
                    .OfType(hasDangerous ? NotificationType.Warning : NotificationType.Information)
                    .WithActionButton("Cancel", _ => { }, true)
                    .WithActionButton("Apply", dlg => _ = RunTweaksAsync(selected, revert: false), true, "Flat")
                    .TryShow();
            }
        }

        [RelayCommand(CanExecute = nameof(CanRun))]
        private void RevertWithConfirmation()
        {
            if (!EnsureAdmin()) return;

            // Revert the ticked tweaks that are applied; with nothing ticked, revert everything applied.
            var targets = _tweaks.Where(t => t.IsChecked && t.IsApplied).ToList();
            bool all = targets.Count == 0;
            if (all) targets = _tweaks.Where(t => t.IsApplied).ToList();

            if (targets.Count == 0)
            {
                StatusText = "No applied tweaks to revert.";
                return;
            }

            DialogManager.CreateDialog()
                .WithTitle("Undo Tweaks")
                .WithContent(all
                    ? $"This will revert all {targets.Count} applied tweaks back to Windows defaults. Continue?"
                    : $"This will revert {targets.Count} selected tweak(s) back to Windows defaults. Continue?")
                .WithActionButton("Cancel", _ => { }, true)
                .WithActionButton("Revert", dlg => _ = RunTweaksAsync(targets, revert: true), true, "Flat")
                .TryShow();
        }

        private enum RestoreChoice { Retry, ApplyAnyway, Cancel }

        /// <summary>
        /// Creates and verifies a restore point. If that fails, asks whether to retry, carry on without one, or cancel.
        /// Returns false when the user cancels.
        /// </summary>
        private async Task<bool> EnsureRestorePointAsync()
        {
            while (true)
            {
                StatusText = "Creating a restore point...";
                var result = await Task.Run(() => PowerShellHelper.CreateRestorePoint("ReWindows - before changing tweaks"));
                if (result.Success) return true;

                string reason = result.CombinedOutput.Trim() is { Length: > 0 } text ? text : "unknown error";
                var choice = new TaskCompletionSource<RestoreChoice>();
                DialogManager.CreateDialog()
                    .WithTitle("Restore point not created")
                    .WithContent("ReWindows could not confirm a restore point, so there is no easy way back if something goes wrong.\n\n" + reason)
                    .OfType(NotificationType.Warning)
                    .WithActionButton("Retry", _ => choice.TrySetResult(RestoreChoice.Retry), true, "Flat")
                    .WithActionButton("Apply anyway", _ => choice.TrySetResult(RestoreChoice.ApplyAnyway), true, "Basic")
                    .WithActionButton("Cancel", _ => choice.TrySetResult(RestoreChoice.Cancel), true, "Basic")
                    .OnDismissed(_ => choice.TrySetResult(RestoreChoice.Cancel)) // Esc or a click outside counts as Cancel
                    .TryShow();

                switch (await choice.Task)
                {
                    case RestoreChoice.Retry: continue;
                    case RestoreChoice.ApplyAnyway: return true;
                    default: return false;
                }
            }
        }

        private async Task RunTweaksAsync(List<Tweak> tweaks, bool revert)
        {
            IsBusy = true;
            StatusText = revert ? "Reverting tweaks..." : "Applying tweaks...";
            var failed = new List<string>();

            try
            {
                if (Settings.CreateRestorePoint && IsAdmin && !await EnsureRestorePointAsync())
                {
                    StatusText = "Cancelled. Nothing was changed.";
                    return;
                }
                StatusText = revert ? "Reverting tweaks..." : "Applying tweaks...";

                await Task.Run(() =>
                {
                    foreach (var tweak in tweaks)
                    {
                        try { (revert ? tweak.RevertAction : tweak.RunAction)?.Invoke(); }
                        catch (Exception ex) { failed.Add($"{tweak.Name} ({ex.Message})"); }
                    }
                });
                await RefreshTweakStatesAsync();
            }
            finally
            {
                IsBusy = false;
            }

            string verb = revert ? "reverted" : "applied";
            StatusText = $"{tweaks.Count - failed.Count} tweak(s) {verb}" + (failed.Count > 0 ? $", {failed.Count} failed." : ".");

            if (failed.Count > 0)
            {
                DialogManager.CreateDialog()
                    .WithTitle("Some Tweaks Failed")
                    .WithContent($"Failed to {(revert ? "revert" : "apply")}:\n- {string.Join("\n- ", failed)}")
                    .OfType(NotificationType.Warning)
                    .WithActionButton("OK", _ => { }, true)
                    .TryShow();
            }
        }

        // ---- debloat ---------------------------------------------------------------------

        [RelayCommand(CanExecute = nameof(CanRun))]
        private void RemoveAppsWithConfirmation()
        {
            var selected = _apps.Where(a => a.IsChecked && a.IsInstalled).ToList();
            if (selected.Count == 0)
            {
                StatusText = "Select at least one installed app first.";
                return;
            }

            DialogManager.CreateDialog()
                .WithTitle("Remove Apps")
                .WithContent($"This will uninstall {selected.Count} app(s) from your system. Continue?")
                .WithActionButton("Cancel", _ => { }, true)
                .WithActionButton("Remove", dlg => _ = RunAppsAsync(selected, restore: false), true, "Flat")
                .TryShow();
        }

        [RelayCommand(CanExecute = nameof(CanRun))]
        private void ReinstallAppsWithConfirmation()
        {
            var selected = _apps.Where(a => a.IsChecked && !a.IsInstalled).ToList();
            if (selected.Count == 0)
            {
                StatusText = "Select at least one app that is not installed.";
                return;
            }

            DialogManager.CreateDialog()
                .WithTitle("Restore Apps")
                .WithContent($"This will attempt to reinstall {selected.Count} app(s). Continue?")
                .WithActionButton("Cancel", _ => { }, true)
                .WithActionButton("Restore", dlg => _ = RestoreAppsAsync(selected), true, "Flat")
                .TryShow();
        }

        private async Task RestoreAppsAsync(List<BloatApp> apps)
        {
            IsBusy = true; // the winget check can take a few seconds: keep the buttons locked meanwhile
            bool ready;
            try { ready = await EnsureWingetAsync(); }
            finally { IsBusy = false; }
            if (ready) await RunAppsAsync(apps, restore: true);
        }

        /// <summary>Restoring apps needs winget. If it is missing, offers to install it. False means do not continue.</summary>
        private async Task<bool> EnsureWingetAsync()
        {
            if (await Task.Run(PowerShellHelper.IsWingetAvailable)) return true;

            var choice = new TaskCompletionSource<bool>();
            DialogManager.CreateDialog()
                .WithTitle("winget not found")
                .WithContent("Restoring apps uses winget (Windows Package Manager), which is not installed on this PC.\n\nReWindows can download and install it from Microsoft now. This needs an internet connection and can take a minute or two.")
                .OfType(NotificationType.Warning)
                .WithActionButton("Install winget", _ => choice.TrySetResult(true), true, "Flat")
                .WithActionButton("Cancel", _ => choice.TrySetResult(false), true, "Basic")
                .OnDismissed(_ => choice.TrySetResult(false))
                .TryShow();
            if (!await choice.Task) return false;

            StatusText = "Installing winget...";
            CommandResult result = await Task.Run(PowerShellHelper.InstallWinget);

            if (result.Success)
            {
                StatusText = "winget installed.";
                return true;
            }

            StatusText = "Could not install winget.";
            DialogManager.CreateDialog()
                .WithTitle("winget could not be installed")
                .WithContent($"{GetSummaryMessage(result)}\n\nYou can install \"App Installer\" from the Microsoft Store and try again.")
                .OfType(NotificationType.Error)
                .WithActionButton("OK", _ => { }, true)
                .TryShow();
            return false;
        }

        private async Task RunAppsAsync(List<BloatApp> apps, bool restore)
        {
            IsBusy = true;
            StatusText = restore ? "Restoring apps..." : "Removing apps...";
            int successCount = 0;
            var failures = new List<string>();

            try
            {
                await Task.Run(() =>
                {
                    foreach (var app in apps)
                    {
                        var result = restore
                            ? PowerShellHelper.ReinstallApp(app.WinGetId, app.WingetSource)
                            : PowerShellHelper.RemoveApp(app.PackageName);

                        if (result.Success) successCount++;
                        else failures.Add($"{app.Name}: {GetSummaryMessage(result)}");
                    }
                });
                await RefreshAppStatesAsync();
            }
            finally
            {
                IsBusy = false;
            }

            string verb = restore ? "restored" : "removed";
            StatusText = $"{successCount} app(s) {verb}" + (failures.Count > 0 ? $", {failures.Count} failed." : ".");
            ShowAppActionSummary(restore ? "Restore Apps" : "Remove Apps", verb, successCount, failures);
        }

        private void ShowAppActionSummary(string title, string actionVerb, int successCount, List<string> failures)
        {
            string content = successCount > 0
                ? $"{successCount} app(s) {actionVerb}."
                : $"No apps {actionVerb}.";

            if (failures.Count > 0)
                content += $"\n\nFailed:\n- {string.Join("\n- ", failures)}";

            DialogManager.CreateDialog()
                .WithTitle(title)
                .WithContent(content)
                .OfType(failures.Count > 0 ? NotificationType.Warning : NotificationType.Information)
                .WithActionButton("OK", _ => { }, true)
                .TryShow();
        }

        private static string GetSummaryMessage(CommandResult result)
        {
            string message = result.CombinedOutput.Trim();
            if (string.IsNullOrWhiteSpace(message))
                message = result.StandardError.Trim();

            if (string.IsNullOrWhiteSpace(message))
                message = $"Exit code {result.ExitCode}.";

            int newlineIndex = message.IndexOf('\n');
            if (newlineIndex >= 0)
                message = message[..newlineIndex].Trim();

            return message;
        }
    }
}
