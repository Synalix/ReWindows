using Avalonia.Interactivity;
using ReWindows.ViewModels;
using SukiUI.Controls;
using SukiUI.Enums;

namespace ReWindows.Views
{
    public partial class MainWindow : SukiWindow
    {
        private bool _loaded;

        public MainWindow()
        {
            InitializeComponent();
            DataContext = new MainWindowViewModel();
            Loaded += OnLoaded;
        }

        private async void OnLoaded(object? sender, RoutedEventArgs e)
        {
            if (_loaded) return;
            _loaded = true;

            var vm = (MainWindowViewModel)DataContext!;
            vm.Settings.BackgroundStyleChanged += style => BackgroundStyle = style;
            vm.Settings.PropertyChanged += (_, args) =>
            {
                if (args.PropertyName == nameof(SettingsViewModel.AnimatedBackground))
                    BackgroundAnimationEnabled = vm.Settings.AnimatedBackground;
            };

            BackgroundStyle = vm.Settings.BackgroundStyle;
            BackgroundShaderFile = vm.Settings.SoftGradient ? "gradientsoft" : null;
            BackgroundAnimationEnabled = vm.Settings.AnimatedBackground;

            // The window is already on screen here; the registry and AppX scans run off the UI thread.
            await vm.StartAsync();
        }

        // SukiWindow's background style can only be set from the window itself, hence the code-behind.
        private void Background_OnClick(object? sender, RoutedEventArgs e)
        {
            string? tag = (sender as Avalonia.Controls.Button)?.Tag?.ToString();
            if (tag == null) return;

            var vm = (MainWindowViewModel)DataContext!;
            var theme = SukiUI.SukiTheme.GetInstance();

            if (theme.ActiveBaseTheme != Avalonia.Styling.ThemeVariant.Dark)
            {
                theme.ChangeBaseTheme(Avalonia.Styling.ThemeVariant.Dark);
                vm.Settings.IsDarkMode = true;
            }

            if (System.Enum.TryParse<SukiBackgroundStyle>(tag, out var style))
            {
                BackgroundShaderFile = null;
                vm.Settings.SoftGradient = false;
                BackgroundStyle = style;
                vm.Settings.BackgroundStyle = style;
            }
            else if (tag == "GradientSoft")
            {
                BackgroundShaderFile = "gradientsoft";
                vm.Settings.SoftGradient = true;
                vm.Settings.BackgroundStyle = SukiBackgroundStyle.Gradient;
            }

            // The shader only repaints at full size after an off/on toggle. Do it always; if the user keeps
            // the animation off, switch it back off once the new style has rendered.
            BackgroundAnimationEnabled = false;
            BackgroundAnimationEnabled = true;

            if (!vm.Settings.AnimatedBackground)
            {
                Avalonia.Threading.DispatcherTimer.RunOnce(
                    () => BackgroundAnimationEnabled = vm.Settings.AnimatedBackground,
                    System.TimeSpan.FromMilliseconds(400));
            }
        }
    }
}
