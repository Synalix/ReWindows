using Avalonia;
using Avalonia.Controls.ApplicationLifetimes;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using System;
using System.Threading.Tasks;

namespace ReWindows.ViewModels
{
    public enum UpdateState { None, Available, Downloading, Ready, Failed }

    /// <summary>State of the "new version" banner: available, downloading, ready to restart, or failed.</summary>
    public partial class UpdateViewModel : ObservableObject
    {
        private UpdateInfo? _update;

        [ObservableProperty]
        [NotifyPropertyChangedFor(nameof(IsVisible), nameof(IsAvailable), nameof(IsDownloading), nameof(IsReady), nameof(IsFailed))]
        private UpdateState _state;

        [ObservableProperty] private string _message = "";
        [ObservableProperty] private double _progress;

        public bool IsVisible => State != UpdateState.None;
        public bool IsAvailable => State == UpdateState.Available;
        public bool IsDownloading => State == UpdateState.Downloading;
        public bool IsReady => State == UpdateState.Ready;
        public bool IsFailed => State == UpdateState.Failed;

        public async Task CheckAsync()
        {
            await Task.Run(UpdateInstaller.CleanUp);
            if (await UpdateChecker.CheckAsync() is not { } update) return;

            _update = update;
            Message = $"ReWindows {update.Tag} is available (you have {UpdateChecker.Current.ToString(3)}).";
            State = UpdateState.Available;
        }

        [RelayCommand]
        private async Task DownloadAsync()
        {
            if (_update is null) return;

            if (!UpdateInstaller.CanSelfUpdate || _update.DownloadUrl is null)
            {
                UpdateChecker.OpenReleasePage(_update.PageUrl); // dev build or no exe asset: let the user grab it
                return;
            }

            State = UpdateState.Downloading;
            Progress = 0;
            Message = $"Downloading ReWindows {_update.Tag}...";
            try
            {
                var progress = new Progress<double>(p => Progress = p);
                await UpdateInstaller.DownloadAndStageAsync(_update, progress);
                Message = $"ReWindows {_update.Tag} is ready. Restart now, or it will start the next time you open the app.";
                State = UpdateState.Ready;
            }
            catch (Exception ex)
            {
                Message = "Update failed: " + ex.Message;
                State = UpdateState.Failed;
            }
        }

        [RelayCommand]
        private void RestartNow()
        {
            try
            {
                UpdateInstaller.LaunchInstalledVersion();
                if (Application.Current?.ApplicationLifetime is IClassicDesktopStyleApplicationLifetime desktop)
                    desktop.Shutdown();
            }
            catch (Exception ex)
            {
                Message = "Could not restart: " + ex.Message;
                State = UpdateState.Failed;
            }
        }

        [RelayCommand]
        private void Dismiss() => State = UpdateState.None;
    }
}
