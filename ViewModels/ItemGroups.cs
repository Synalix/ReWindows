using CommunityToolkit.Mvvm.ComponentModel;
using System.Collections.Generic;

namespace ReWindows.ViewModels
{
    /// <summary>A titled section of tweaks. Hidden when the category filter or search leaves it empty.</summary>
    public partial class TweakGroup : ObservableObject
    {
        public TweakGroup(string title, IReadOnlyList<Tweak> items) { Title = title; Items = items; }

        public string Title { get; }
        public IReadOnlyList<Tweak> Items { get; }

        [ObservableProperty] private bool _isVisible = true;
    }

    /// <summary>A titled section of removable apps.</summary>
    public partial class AppGroup : ObservableObject
    {
        public AppGroup(string title, IReadOnlyList<BloatApp> items) { Title = title; Items = items; }

        public string Title { get; }
        public IReadOnlyList<BloatApp> Items { get; }

        [ObservableProperty] private bool _isVisible = true;
    }
}
