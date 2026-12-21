using ReWindows.ViewModels;
using System.Collections.Generic;
using System.Linq;

namespace ReWindows.Models
{
    /// <summary>Every registry tweak the app offers. Data only: no UI or state.</summary>
    public static class TweakCatalog
    {
        // Every tweak now sits in one of four groups.
        private static readonly Dictionary<string, string> CategoryById = new()
        {
            ["consumerfeatures"] = "Debloat", ["widgets"] = "Debloat", ["windowstips"] = "Debloat", ["lockscreenads"] = "Debloat",
            ["fileexplorerads"] = "Debloat", ["searchboxsuggestions"] = "Debloat", ["bing"] = "Debloat", ["cortana"] = "Debloat",
            ["copilot"] = "Debloat", ["searchhighlights"] = "Debloat", ["onedrive"] = "Debloat",
            ["extensions"] = "Improve", ["hiddensysfiles"] = "Improve", ["stickykeys"] = "Improve", ["autoplay"] = "Improve",
            ["numlock"] = "Improve", ["noautoreboot"] = "Improve", ["autoexplore"] = "Improve", ["classiccontextmenu"] = "Improve",
            ["explorerhomegallery"] = "Improve", ["excludedriverupdates"] = "Improve",
            ["backgroundapps"] = "Performance",
        };

        // "Enable Fast Startup" is dropped: it fights the Hibernation tweak, which turns Fast Startup off.
        private static readonly HashSet<string> Dropped = new() { "fastboot" };

        public static List<Tweak> Create()
        {
            var all = Existing().Where(t => !Dropped.Contains(t.Id)).ToList();
            foreach (var t in all)
                if (CategoryById.TryGetValue(t.Id, out var category)) t.Category = category;
            all.AddRange(ModernTweaks.Create());
            return all;
        }

        private static List<Tweak> Existing() => new()
        {
                new Tweak { Id = "telemetry", Name = "Disable Telemetry", Description = "Prevents Windows from collecting usage data.", Category = "Privacy", Safety = TweakSafety.Safe,
                    RunAction    = () => RegistryHelper.SetDword(@"HKEY_LOCAL_MACHINE\SOFTWARE\Policies\Microsoft\Windows\DataCollection", "AllowTelemetry", 0),
                    RevertAction = () => RegistryHelper.DeleteValue(@"HKEY_LOCAL_MACHINE\SOFTWARE\Policies\Microsoft\Windows\DataCollection", "AllowTelemetry"),
                    CheckAction  = () => RegistryHelper.GetDword(@"HKEY_LOCAL_MACHINE\SOFTWARE\Policies\Microsoft\Windows\DataCollection", "AllowTelemetry", 1) == 0 },

                new Tweak { Id = "advertising", Name = "Disable Advertising ID", Description = "Prevents apps from using your ID for targeted ads.", Category = "Privacy", Safety = TweakSafety.Safe,
                    RunAction    = () => RegistryHelper.SetDword(@"HKEY_CURRENT_USER\Software\Microsoft\Windows\CurrentVersion\AdvertisingInfo", "Enabled", 0),
                    RevertAction = () => RegistryHelper.SetDword(@"HKEY_CURRENT_USER\Software\Microsoft\Windows\CurrentVersion\AdvertisingInfo", "Enabled", 1),
                    CheckAction  = () => RegistryHelper.GetDword(@"HKEY_CURRENT_USER\Software\Microsoft\Windows\CurrentVersion\AdvertisingInfo", "Enabled", 1) == 0 },

                new Tweak { Id = "transparency", Name = "Disable Transparency", Description = "Disables acrylic/glass effects to save GPU resources.", Category = "Performance", Safety = TweakSafety.Safe,
                    RunAction    = () => RegistryHelper.SetDword(@"HKEY_CURRENT_USER\Software\Microsoft\Windows\CurrentVersion\Themes\Personalize", "EnableTransparency", 0),
                    RevertAction = () => RegistryHelper.SetDword(@"HKEY_CURRENT_USER\Software\Microsoft\Windows\CurrentVersion\Themes\Personalize", "EnableTransparency", 1),
                    CheckAction  = () => RegistryHelper.GetDword(@"HKEY_CURRENT_USER\Software\Microsoft\Windows\CurrentVersion\Themes\Personalize", "EnableTransparency", 1) == 0 },

                new Tweak { Id = "gamebar", Name = "Disable Game Bar", Description = "Stops the Xbox Game Bar from running in the background.", Category = "Performance", Safety = TweakSafety.Safe,
                    RunAction    = () =>
                    {
                        RegistryHelper.SetDword(@"HKEY_CURRENT_USER\Software\Microsoft\Windows\CurrentVersion\GameDVR", "AppCaptureEnabled", 0);
                        RegistryHelper.SetDword(@"HKEY_CURRENT_USER\System\GameConfigStore", "GameDVR_Enabled", 0);
                        RegistryHelper.SetDword(@"HKEY_LOCAL_MACHINE\SOFTWARE\Policies\Microsoft\Windows\GameDVR", "AllowGameDVR", 0);
                    },
                    RevertAction = () =>
                    {
                        RegistryHelper.SetDword(@"HKEY_CURRENT_USER\Software\Microsoft\Windows\CurrentVersion\GameDVR", "AppCaptureEnabled", 1);
                        RegistryHelper.SetDword(@"HKEY_CURRENT_USER\System\GameConfigStore", "GameDVR_Enabled", 1);
                        RegistryHelper.DeleteValue(@"HKEY_LOCAL_MACHINE\SOFTWARE\Policies\Microsoft\Windows\GameDVR", "AllowGameDVR");
                    },
                    CheckAction  = () => RegistryHelper.GetDword(@"HKEY_CURRENT_USER\Software\Microsoft\Windows\CurrentVersion\GameDVR", "AppCaptureEnabled", 1) == 0 &&
                                       RegistryHelper.GetDword(@"HKEY_CURRENT_USER\System\GameConfigStore", "GameDVR_Enabled", 1) == 0 &&
                                       RegistryHelper.GetDword(@"HKEY_LOCAL_MACHINE\SOFTWARE\Policies\Microsoft\Windows\GameDVR", "AllowGameDVR", 1) == 0 },

                new Tweak { Id = "extensions", Name = "Show File Extensions", Description = "Forces File Explorer to show extensions like .exe or .txt.", Category = "System", Safety = TweakSafety.Safe,
                    RunAction    = () => RegistryHelper.SetDword(@"HKEY_CURRENT_USER\Software\Microsoft\Windows\CurrentVersion\Explorer\Advanced", "HideFileExt", 0),
                    RevertAction = () => RegistryHelper.SetDword(@"HKEY_CURRENT_USER\Software\Microsoft\Windows\CurrentVersion\Explorer\Advanced", "HideFileExt", 1),
                    CheckAction  = () => RegistryHelper.GetDword(@"HKEY_CURRENT_USER\Software\Microsoft\Windows\CurrentVersion\Explorer\Advanced", "HideFileExt", 1) == 0 },

                new Tweak { Id = "bing", Name = "Disable Bing in Start", Description = "Removes web search results from the Start menu.", Category = "System", Safety = TweakSafety.Moderate,
                    RunAction    = () =>
                    {
                        RegistryHelper.SetDword(@"HKEY_CURRENT_USER\Software\Policies\Microsoft\Windows\Explorer", "DisableSearchBoxSuggestions", 1);
                        RegistryHelper.SetDword(@"HKEY_CURRENT_USER\Software\Microsoft\Windows\CurrentVersion\Search", "BingSearchEnabled", 0);
                        RegistryHelper.SetDword(@"HKEY_CURRENT_USER\Software\Microsoft\Windows\CurrentVersion\Search", "CortanaConsent", 0);
                    },
                    RevertAction = () =>
                    {
                        RegistryHelper.DeleteValue(@"HKEY_CURRENT_USER\Software\Policies\Microsoft\Windows\Explorer", "DisableSearchBoxSuggestions");
                        RegistryHelper.SetDword(@"HKEY_CURRENT_USER\Software\Microsoft\Windows\CurrentVersion\Search", "BingSearchEnabled", 1);
                        RegistryHelper.DeleteValue(@"HKEY_CURRENT_USER\Software\Microsoft\Windows\CurrentVersion\Search", "CortanaConsent");
                    },
                    CheckAction  = () => RegistryHelper.GetDword(@"HKEY_CURRENT_USER\Software\Policies\Microsoft\Windows\Explorer", "DisableSearchBoxSuggestions", 0) == 1 &&
                                       RegistryHelper.GetDword(@"HKEY_CURRENT_USER\Software\Microsoft\Windows\CurrentVersion\Search", "BingSearchEnabled", 1) == 0 &&
                                       RegistryHelper.GetDword(@"HKEY_CURRENT_USER\Software\Microsoft\Windows\CurrentVersion\Search", "CortanaConsent", 1) == 0 },

                new Tweak { Id = "cortana", Name = "Disable Cortana", Description = "Prevents Cortana from running in the background.", Category = "Privacy", Safety = TweakSafety.Safe,
                    RunAction    = () => RegistryHelper.SetDword(@"HKEY_LOCAL_MACHINE\SOFTWARE\Policies\Microsoft\Windows\Windows Search", "AllowCortana", 0),
                    RevertAction = () => RegistryHelper.DeleteValue(@"HKEY_LOCAL_MACHINE\SOFTWARE\Policies\Microsoft\Windows\Windows Search", "AllowCortana"),
                    CheckAction  = () => RegistryHelper.GetDword(@"HKEY_LOCAL_MACHINE\SOFTWARE\Policies\Microsoft\Windows\Windows Search", "AllowCortana", 1) == 0 },

                new Tweak { Id = "activityhistory", Name = "Disable Activity History", Description = "Stops Windows from tracking apps and files you open.", Category = "Privacy", Safety = TweakSafety.Safe,
                    RunAction    = () =>
                    {
                        RegistryHelper.SetDword(@"HKEY_LOCAL_MACHINE\SOFTWARE\Policies\Microsoft\Windows\System", "PublishUserActivities", 0);
                        RegistryHelper.SetDword(@"HKEY_LOCAL_MACHINE\SOFTWARE\Policies\Microsoft\Windows\System", "UploadUserActivities", 0);
                        RegistryHelper.SetDword(@"HKEY_LOCAL_MACHINE\SOFTWARE\Policies\Microsoft\Windows\System", "EnableActivityFeed", 0);
                    },
                    RevertAction = () =>
                    {
                        RegistryHelper.DeleteValue(@"HKEY_LOCAL_MACHINE\SOFTWARE\Policies\Microsoft\Windows\System", "PublishUserActivities");
                        RegistryHelper.DeleteValue(@"HKEY_LOCAL_MACHINE\SOFTWARE\Policies\Microsoft\Windows\System", "UploadUserActivities");
                        RegistryHelper.DeleteValue(@"HKEY_LOCAL_MACHINE\SOFTWARE\Policies\Microsoft\Windows\System", "EnableActivityFeed");
                    },
                    CheckAction  = () => RegistryHelper.GetDword(@"HKEY_LOCAL_MACHINE\SOFTWARE\Policies\Microsoft\Windows\System", "PublishUserActivities", 1) == 0 &&
                                       RegistryHelper.GetDword(@"HKEY_LOCAL_MACHINE\SOFTWARE\Policies\Microsoft\Windows\System", "UploadUserActivities", 1) == 0 &&
                                       RegistryHelper.GetDword(@"HKEY_LOCAL_MACHINE\SOFTWARE\Policies\Microsoft\Windows\System", "EnableActivityFeed", 1) == 0 },

                new Tweak { Id = "locationtracking", Name = "Disable Location Tracking", Description = "Prevents Windows from tracking your device location.", Category = "Privacy", Safety = TweakSafety.Moderate,
                    RunAction    = () =>
                    {
                        RegistryHelper.SetString(@"HKEY_LOCAL_MACHINE\SOFTWARE\Microsoft\Windows\CurrentVersion\CapabilityAccessManager\ConsentStore\location", "Value", "Deny");
                        RegistryHelper.SetString(@"HKEY_CURRENT_USER\Software\Microsoft\Windows\CurrentVersion\CapabilityAccessManager\ConsentStore\location", "Value", "Deny");
                    },
                    RevertAction = () =>
                    {
                        RegistryHelper.SetString(@"HKEY_LOCAL_MACHINE\SOFTWARE\Microsoft\Windows\CurrentVersion\CapabilityAccessManager\ConsentStore\location", "Value", "Allow");
                        RegistryHelper.SetString(@"HKEY_CURRENT_USER\Software\Microsoft\Windows\CurrentVersion\CapabilityAccessManager\ConsentStore\location", "Value", "Allow");
                    },
                    CheckAction  = () => RegistryHelper.GetString(@"HKEY_LOCAL_MACHINE\SOFTWARE\Microsoft\Windows\CurrentVersion\CapabilityAccessManager\ConsentStore\location", "Value", "Allow") == "Deny" &&
                                       RegistryHelper.GetString(@"HKEY_CURRENT_USER\Software\Microsoft\Windows\CurrentVersion\CapabilityAccessManager\ConsentStore\location", "Value", "Allow") == "Deny" },

                new Tweak { Id = "feedbackfrequency", Name = "Disable Feedback Requests", Description = "Stops Windows from asking for diagnostic feedback.", Category = "Privacy", Safety = TweakSafety.Safe,
                    RunAction    = () =>
                    {
                        RegistryHelper.SetDword(@"HKEY_CURRENT_USER\Software\Microsoft\Siuf\Rules", "NumberOfSIUFInPeriod", 0);
                        RegistryHelper.SetDword(@"HKEY_CURRENT_USER\Software\Microsoft\Siuf\Rules", "PeriodInNanoSeconds", 0);
                    },
                    RevertAction = () =>
                    {
                        RegistryHelper.DeleteValue(@"HKEY_CURRENT_USER\Software\Microsoft\Siuf\Rules", "NumberOfSIUFInPeriod");
                        RegistryHelper.DeleteValue(@"HKEY_CURRENT_USER\Software\Microsoft\Siuf\Rules", "PeriodInNanoSeconds");
                    },
                    CheckAction  = () => RegistryHelper.GetDwordOrNull(@"HKEY_CURRENT_USER\Software\Microsoft\Siuf\Rules", "NumberOfSIUFInPeriod") == 0 &&
                                       RegistryHelper.GetDwordOrNull(@"HKEY_CURRENT_USER\Software\Microsoft\Siuf\Rules", "PeriodInNanoSeconds") == 0 },

                new Tweak { Id = "animationsoff", Name = "Disable Animations", Description = "Turns off window animations for a snappier feel.", Category = "Performance", Safety = TweakSafety.Safe,
                    RunAction    = () => RegistryHelper.SetString(@"HKEY_CURRENT_USER\Control Panel\Desktop\WindowMetrics", "MinAnimate", "0"),
                    RevertAction = () => RegistryHelper.SetString(@"HKEY_CURRENT_USER\Control Panel\Desktop\WindowMetrics", "MinAnimate", "1"),
                    CheckAction  = () => RegistryHelper.GetString(@"HKEY_CURRENT_USER\Control Panel\Desktop\WindowMetrics", "MinAnimate", "1") == "0" },

                new Tweak { Id = "startupdelay", Name = "Disable Startup Delay", Description = "Lets startup apps launch immediately instead of waiting for Windows to settle.", Category = "Performance", Safety = TweakSafety.Safe,
                    RunAction    = () => RegistryHelper.SetDword(@"HKEY_CURRENT_USER\Software\Microsoft\Windows\CurrentVersion\Explorer\Serialize", "StartupDelayInMSec", 0),
                    RevertAction = () => RegistryHelper.DeleteValue(@"HKEY_CURRENT_USER\Software\Microsoft\Windows\CurrentVersion\Explorer\Serialize", "StartupDelayInMSec"),
                    CheckAction  = () => RegistryHelper.GetDwordOrNull(@"HKEY_CURRENT_USER\Software\Microsoft\Windows\CurrentVersion\Explorer\Serialize", "StartupDelayInMSec") == 0 },

                new Tweak { Id = "vbs", Name = "Disable VBS", Description = "Turns off virtualization-based security for lower overhead on supported PCs.", Category = "Performance", Safety = TweakSafety.Dangerous,
                    RunAction    = () => RegistryHelper.SetDword(@"HKEY_LOCAL_MACHINE\SYSTEM\CurrentControlSet\Control\DeviceGuard", "EnableVirtualizationBasedSecurity", 0),
                    RevertAction = () => RegistryHelper.SetDword(@"HKEY_LOCAL_MACHINE\SYSTEM\CurrentControlSet\Control\DeviceGuard", "EnableVirtualizationBasedSecurity", 1),
                    CheckAction  = () => RegistryHelper.GetDword(@"HKEY_LOCAL_MACHINE\SYSTEM\CurrentControlSet\Control\DeviceGuard", "EnableVirtualizationBasedSecurity", 1) == 0 },

                new Tweak { Id = "hibernation", Name = "Disable Hibernation", Description = "Removes the hibernation file to free disk space. Also disables Fast Startup.", Category = "Performance", Safety = TweakSafety.Moderate,
                    RunAction    = () =>
                    {
                        PowerShellHelper.SetHibernation(false);
                        if (RegistryHelper.KeyExists(@"HKEY_LOCAL_MACHINE\SOFTWARE\Microsoft\Windows\CurrentVersion\Explorer\FlyoutMenuSettings"))
                            RegistryHelper.SetDword(@"HKEY_LOCAL_MACHINE\SOFTWARE\Microsoft\Windows\CurrentVersion\Explorer\FlyoutMenuSettings", "ShowHibernateOption", 0);
                    },
                    RevertAction = () =>
                    {
                        PowerShellHelper.SetHibernation(true);
                        if (RegistryHelper.KeyExists(@"HKEY_LOCAL_MACHINE\SOFTWARE\Microsoft\Windows\CurrentVersion\Explorer\FlyoutMenuSettings"))
                            RegistryHelper.SetDword(@"HKEY_LOCAL_MACHINE\SOFTWARE\Microsoft\Windows\CurrentVersion\Explorer\FlyoutMenuSettings", "ShowHibernateOption", 1);
                    },
                    CheckAction  = () => RegistryHelper.GetDword(@"HKEY_LOCAL_MACHINE\SYSTEM\CurrentControlSet\Control\Power", "HibernateEnabled", 1) == 0 &&
                                       (!RegistryHelper.KeyExists(@"HKEY_LOCAL_MACHINE\SOFTWARE\Microsoft\Windows\CurrentVersion\Explorer\FlyoutMenuSettings") ||
                                        RegistryHelper.GetDword(@"HKEY_LOCAL_MACHINE\SOFTWARE\Microsoft\Windows\CurrentVersion\Explorer\FlyoutMenuSettings", "ShowHibernateOption", 1) == 0) },

                new Tweak { Id = "fastboot", Name = "Enable Fast Startup", Description = "Speeds up boot time by saving system state on shutdown.", Category = "Performance", Safety = TweakSafety.Safe,
                    RunAction    = () => RegistryHelper.SetDword(@"HKEY_LOCAL_MACHINE\SYSTEM\CurrentControlSet\Control\Session Manager\Power", "HiberbootEnabled", 1),
                    RevertAction = () => RegistryHelper.SetDword(@"HKEY_LOCAL_MACHINE\SYSTEM\CurrentControlSet\Control\Session Manager\Power", "HiberbootEnabled", 0),
                    CheckAction  = () => RegistryHelper.GetDword(@"HKEY_LOCAL_MACHINE\SYSTEM\CurrentControlSet\Control\Session Manager\Power", "HiberbootEnabled", 0) == 1 },

                new Tweak { Id = "hiddensysfiles", Name = "Show Hidden Files", Description = "Makes hidden files and folders visible in File Explorer.", Category = "System", Safety = TweakSafety.Safe,
                    RunAction    = () => RegistryHelper.SetDword(@"HKEY_CURRENT_USER\Software\Microsoft\Windows\CurrentVersion\Explorer\Advanced", "Hidden", 1),
                    RevertAction = () => RegistryHelper.SetDword(@"HKEY_CURRENT_USER\Software\Microsoft\Windows\CurrentVersion\Explorer\Advanced", "Hidden", 2),
                    CheckAction  = () => RegistryHelper.GetDword(@"HKEY_CURRENT_USER\Software\Microsoft\Windows\CurrentVersion\Explorer\Advanced", "Hidden", 2) == 1 },

                new Tweak { Id = "tailoredexperiences", Name = "Disable Tailored Experiences", Description = "Stops Windows from using diagnostic data to show personalized tips and ads.", Category = "Privacy", Safety = TweakSafety.Safe,
                    RunAction    = () => RegistryHelper.SetDword(@"HKEY_CURRENT_USER\Software\Microsoft\Windows\CurrentVersion\Privacy", "TailoredExperiencesWithDiagnosticDataEnabled", 0),
                    RevertAction = () => RegistryHelper.SetDword(@"HKEY_CURRENT_USER\Software\Microsoft\Windows\CurrentVersion\Privacy", "TailoredExperiencesWithDiagnosticDataEnabled", 1),
                    CheckAction  = () => RegistryHelper.GetDword(@"HKEY_CURRENT_USER\Software\Microsoft\Windows\CurrentVersion\Privacy", "TailoredExperiencesWithDiagnosticDataEnabled", 1) == 0 },

                new Tweak { Id = "copilot", Name = "Disable Copilot + Recall", Description = "Turns off Copilot, hides the button, and blocks Recall-style AI data analysis.", Category = "Privacy", Safety = TweakSafety.Moderate,
                    RunAction    = () =>
                    {
                        RegistryHelper.SetDword(@"HKEY_CURRENT_USER\Software\Policies\Microsoft\Windows\WindowsAI", "DisableAIDataAnalysis", 1);
                        RegistryHelper.SetDword(@"HKEY_LOCAL_MACHINE\SOFTWARE\Policies\Microsoft\Windows\WindowsAI", "DisableAIDataAnalysis", 1);
                        RegistryHelper.SetDword(@"HKEY_CURRENT_USER\Software\Microsoft\Windows\CurrentVersion\Explorer\Advanced", "ShowCopilotButton", 0);
                        RegistryHelper.SetDword(@"HKEY_CURRENT_USER\Software\Policies\Microsoft\Windows\WindowsCopilot", "TurnOffWindowsCopilot", 1);
                        RegistryHelper.SetDword(@"HKEY_LOCAL_MACHINE\SOFTWARE\Policies\Microsoft\Windows\WindowsCopilot", "TurnOffWindowsCopilot", 1);
                    },
                    RevertAction = () =>
                    {
                        RegistryHelper.DeleteValue(@"HKEY_CURRENT_USER\Software\Policies\Microsoft\Windows\WindowsAI", "DisableAIDataAnalysis");
                        RegistryHelper.DeleteValue(@"HKEY_LOCAL_MACHINE\SOFTWARE\Policies\Microsoft\Windows\WindowsAI", "DisableAIDataAnalysis");
                        RegistryHelper.SetDword(@"HKEY_CURRENT_USER\Software\Microsoft\Windows\CurrentVersion\Explorer\Advanced", "ShowCopilotButton", 1);
                        RegistryHelper.DeleteValue(@"HKEY_CURRENT_USER\Software\Policies\Microsoft\Windows\WindowsCopilot", "TurnOffWindowsCopilot");
                        RegistryHelper.DeleteValue(@"HKEY_LOCAL_MACHINE\SOFTWARE\Policies\Microsoft\Windows\WindowsCopilot", "TurnOffWindowsCopilot");
                    },
                    CheckAction  = () => RegistryHelper.GetDword(@"HKEY_CURRENT_USER\Software\Policies\Microsoft\Windows\WindowsAI", "DisableAIDataAnalysis", 0) == 1 &&
                                       RegistryHelper.GetDword(@"HKEY_LOCAL_MACHINE\SOFTWARE\Policies\Microsoft\Windows\WindowsAI", "DisableAIDataAnalysis", 0) == 1 &&
                                       RegistryHelper.GetDword(@"HKEY_CURRENT_USER\Software\Microsoft\Windows\CurrentVersion\Explorer\Advanced", "ShowCopilotButton", 1) == 0 &&
                                       RegistryHelper.GetDword(@"HKEY_CURRENT_USER\Software\Policies\Microsoft\Windows\WindowsCopilot", "TurnOffWindowsCopilot", 0) == 1 &&
                                       RegistryHelper.GetDword(@"HKEY_LOCAL_MACHINE\SOFTWARE\Policies\Microsoft\Windows\WindowsCopilot", "TurnOffWindowsCopilot", 0) == 1 },

                new Tweak { Id = "speechrecognition", Name = "Disable Online Speech Recognition", Description = "Prevents Windows from sending your voice data to Microsoft servers.", Category = "Privacy", Safety = TweakSafety.Safe,
                    RunAction    = () => RegistryHelper.SetDword(@"HKEY_CURRENT_USER\Software\Microsoft\Speech_OneCore\Settings\OnlineSpeechPrivacy", "HasAccepted", 0),
                    RevertAction = () => RegistryHelper.SetDword(@"HKEY_CURRENT_USER\Software\Microsoft\Speech_OneCore\Settings\OnlineSpeechPrivacy", "HasAccepted", 1),
                    CheckAction  = () => RegistryHelper.GetDword(@"HKEY_CURRENT_USER\Software\Microsoft\Speech_OneCore\Settings\OnlineSpeechPrivacy", "HasAccepted", 1) == 0 },

                new Tweak { Id = "inkingtyping", Name = "Disable Inking & Typing Data", Description = "Stops Windows from collecting your typing and handwriting patterns.", Category = "Privacy", Safety = TweakSafety.Safe,
                    RunAction    = () => {
                        RegistryHelper.SetDword(@"HKEY_CURRENT_USER\Software\Microsoft\InputPersonalization", "RestrictImplicitInkCollection", 1);
                        RegistryHelper.SetDword(@"HKEY_CURRENT_USER\Software\Microsoft\InputPersonalization", "RestrictImplicitTextCollection", 1);
                    },
                    RevertAction = () =>
                    {
                        RegistryHelper.SetDword(@"HKEY_CURRENT_USER\Software\Microsoft\InputPersonalization", "RestrictImplicitInkCollection", 0);
                        RegistryHelper.SetDword(@"HKEY_CURRENT_USER\Software\Microsoft\InputPersonalization", "RestrictImplicitTextCollection", 0);
                    },
                    CheckAction  = () => RegistryHelper.GetDword(@"HKEY_CURRENT_USER\Software\Microsoft\InputPersonalization", "RestrictImplicitInkCollection", 0) == 1 &&
                                       RegistryHelper.GetDword(@"HKEY_CURRENT_USER\Software\Microsoft\InputPersonalization", "RestrictImplicitTextCollection", 0) == 1 },

                new Tweak { Id = "consumerfeatures", Name = "Disable Consumer Features", Description = "Prevents Windows from auto-installing sponsored or suggested apps.", Category = "Privacy", Safety = TweakSafety.Safe,
                    RunAction    = () => RegistryHelper.SetDword(@"HKEY_LOCAL_MACHINE\SOFTWARE\Policies\Microsoft\Windows\CloudContent", "DisableWindowsConsumerFeatures", 1),
                    RevertAction = () => RegistryHelper.DeleteValue(@"HKEY_LOCAL_MACHINE\SOFTWARE\Policies\Microsoft\Windows\CloudContent", "DisableWindowsConsumerFeatures"),
                    CheckAction  = () => RegistryHelper.GetDword(@"HKEY_LOCAL_MACHINE\SOFTWARE\Policies\Microsoft\Windows\CloudContent", "DisableWindowsConsumerFeatures", 0) == 1 },

                new Tweak { Id = "searchhighlights", Name = "Disable Search Highlights", Description = "Removes trending and curated web content from the search box.", Category = "Privacy", Safety = TweakSafety.Safe,
                    RunAction    = () => RegistryHelper.SetDword(@"HKEY_CURRENT_USER\Software\Microsoft\Windows\CurrentVersion\SearchSettings", "IsDynamicSearchBoxEnabled", 0),
                    RevertAction = () => RegistryHelper.SetDword(@"HKEY_CURRENT_USER\Software\Microsoft\Windows\CurrentVersion\SearchSettings", "IsDynamicSearchBoxEnabled", 1),
                    CheckAction  = () => RegistryHelper.GetDword(@"HKEY_CURRENT_USER\Software\Microsoft\Windows\CurrentVersion\SearchSettings", "IsDynamicSearchBoxEnabled", 1) == 0 },

                new Tweak { Id = "searchboxsuggestions", Name = "Disable Start Menu Suggestions", Description = "Removes app suggestions and recommendations from the Start menu.", Category = "System", Safety = TweakSafety.Safe,
                    RunAction    = () => RegistryHelper.SetDword(@"HKEY_CURRENT_USER\Software\Microsoft\Windows\CurrentVersion\Explorer\Advanced", "Start_IrisRecommendations", 0),
                    RevertAction = () => RegistryHelper.SetDword(@"HKEY_CURRENT_USER\Software\Microsoft\Windows\CurrentVersion\Explorer\Advanced", "Start_IrisRecommendations", 1),
                    CheckAction  = () => RegistryHelper.GetDword(@"HKEY_CURRENT_USER\Software\Microsoft\Windows\CurrentVersion\Explorer\Advanced", "Start_IrisRecommendations", 1) == 0 },

                new Tweak { Id = "widgets", Name = "Disable Widgets", Description = "Removes the Widgets button from the taskbar and stops its background feed.", Category = "System", Safety = TweakSafety.Safe,
                    RunAction    = () =>
                    {
                        RegistryHelper.SetDword(@"HKEY_LOCAL_MACHINE\SOFTWARE\Policies\Microsoft\Dsh", "AllowNewsAndInterests", 0);
                        // Newer builds protect this per-user toggle, so a refusal is fine: the policy above does the real work.
                        try { RegistryHelper.SetDword(@"HKEY_CURRENT_USER\Software\Microsoft\Windows\CurrentVersion\Explorer\Advanced", "TaskbarDa", 0); } catch { }
                    },
                    RevertAction = () =>
                    {
                        RegistryHelper.DeleteValue(@"HKEY_LOCAL_MACHINE\SOFTWARE\Policies\Microsoft\Dsh", "AllowNewsAndInterests");
                        try { RegistryHelper.SetDword(@"HKEY_CURRENT_USER\Software\Microsoft\Windows\CurrentVersion\Explorer\Advanced", "TaskbarDa", 1); } catch { }
                    },
                    CheckAction  = () => RegistryHelper.GetDword(@"HKEY_LOCAL_MACHINE\SOFTWARE\Policies\Microsoft\Dsh", "AllowNewsAndInterests", 1) == 0 },

                new Tweak { Id = "stickykeys", Name = "Disable Sticky Keys Prompt", Description = "Stops the Sticky Keys dialog from appearing when Shift is pressed 5 times.", Category = "System", Safety = TweakSafety.Safe,
                    RunAction    = () => RegistryHelper.SetString(@"HKEY_CURRENT_USER\Control Panel\Accessibility\StickyKeys", "Flags", "506"),
                    RevertAction = () => RegistryHelper.SetString(@"HKEY_CURRENT_USER\Control Panel\Accessibility\StickyKeys", "Flags", "510"),
                    CheckAction  = () => RegistryHelper.GetString(@"HKEY_CURRENT_USER\Control Panel\Accessibility\StickyKeys", "Flags", "510") == "506" },

                new Tweak { Id = "windowstips", Name = "Disable Windows Tips", Description = "Stops Windows from showing tips, ads, and recommendations across Start and the lock screen.", Category = "System", Safety = TweakSafety.Safe,
                    RunAction    = () =>
                    {
                        RegistryHelper.SetDword(@"HKEY_CURRENT_USER\Software\Microsoft\Windows\CurrentVersion\ContentDeliveryManager", "SoftLandingEnabled", 0);
                        RegistryHelper.SetDword(@"HKEY_CURRENT_USER\Software\Microsoft\Windows\CurrentVersion\ContentDeliveryManager", "SubscribedContentEnabled", 0);
                        RegistryHelper.SetDword(@"HKEY_CURRENT_USER\Software\Microsoft\Windows\CurrentVersion\ContentDeliveryManager", "FeatureManagementEnabled", 0);
                        RegistryHelper.SetDword(@"HKEY_CURRENT_USER\Software\Microsoft\Windows\CurrentVersion\ContentDeliveryManager", "SilentInstalledAppsEnabled", 0);
                        RegistryHelper.SetDword(@"HKEY_CURRENT_USER\Software\Microsoft\Windows\CurrentVersion\ContentDeliveryManager", "SystemPaneSuggestionsEnabled", 0);
                        RegistryHelper.SetDword(@"HKEY_CURRENT_USER\Software\Microsoft\Windows\CurrentVersion\ContentDeliveryManager", "SubscribedContent-314559Enabled", 0);
                        RegistryHelper.SetDword(@"HKEY_CURRENT_USER\Software\Microsoft\Windows\CurrentVersion\ContentDeliveryManager", "SubscribedContent-338387Enabled", 0);
                        RegistryHelper.SetDword(@"HKEY_CURRENT_USER\Software\Microsoft\Windows\CurrentVersion\ContentDeliveryManager", "SubscribedContent-338388Enabled", 0);
                        RegistryHelper.SetDword(@"HKEY_CURRENT_USER\Software\Microsoft\Windows\CurrentVersion\ContentDeliveryManager", "SubscribedContent-338389Enabled", 0);
                        RegistryHelper.SetDword(@"HKEY_CURRENT_USER\Software\Microsoft\Windows\CurrentVersion\ContentDeliveryManager", "SubscribedContent-338393Enabled", 0);
                        RegistryHelper.SetDword(@"HKEY_CURRENT_USER\Software\Microsoft\Windows\CurrentVersion\ContentDeliveryManager", "SubscribedContent-353694Enabled", 0);
                        RegistryHelper.SetDword(@"HKEY_CURRENT_USER\Software\Microsoft\Windows\CurrentVersion\ContentDeliveryManager", "SubscribedContent-353696Enabled", 0);
                        RegistryHelper.SetDword(@"HKEY_LOCAL_MACHINE\SOFTWARE\Microsoft\Windows\CurrentVersion\Policies\Explorer", "AllowOnlineTips", 0);
                    },
                    RevertAction = () =>
                    {
                        RegistryHelper.SetDword(@"HKEY_CURRENT_USER\Software\Microsoft\Windows\CurrentVersion\ContentDeliveryManager", "SoftLandingEnabled", 1);
                        RegistryHelper.SetDword(@"HKEY_CURRENT_USER\Software\Microsoft\Windows\CurrentVersion\ContentDeliveryManager", "SubscribedContentEnabled", 1);
                        RegistryHelper.SetDword(@"HKEY_CURRENT_USER\Software\Microsoft\Windows\CurrentVersion\ContentDeliveryManager", "FeatureManagementEnabled", 1);
                        RegistryHelper.SetDword(@"HKEY_CURRENT_USER\Software\Microsoft\Windows\CurrentVersion\ContentDeliveryManager", "SilentInstalledAppsEnabled", 1);
                        RegistryHelper.SetDword(@"HKEY_CURRENT_USER\Software\Microsoft\Windows\CurrentVersion\ContentDeliveryManager", "SystemPaneSuggestionsEnabled", 1);
                        RegistryHelper.SetDword(@"HKEY_CURRENT_USER\Software\Microsoft\Windows\CurrentVersion\ContentDeliveryManager", "SubscribedContent-314559Enabled", 1);
                        RegistryHelper.SetDword(@"HKEY_CURRENT_USER\Software\Microsoft\Windows\CurrentVersion\ContentDeliveryManager", "SubscribedContent-338387Enabled", 1);
                        RegistryHelper.SetDword(@"HKEY_CURRENT_USER\Software\Microsoft\Windows\CurrentVersion\ContentDeliveryManager", "SubscribedContent-338388Enabled", 1);
                        RegistryHelper.SetDword(@"HKEY_CURRENT_USER\Software\Microsoft\Windows\CurrentVersion\ContentDeliveryManager", "SubscribedContent-338389Enabled", 1);
                        RegistryHelper.SetDword(@"HKEY_CURRENT_USER\Software\Microsoft\Windows\CurrentVersion\ContentDeliveryManager", "SubscribedContent-338393Enabled", 1);
                        RegistryHelper.SetDword(@"HKEY_CURRENT_USER\Software\Microsoft\Windows\CurrentVersion\ContentDeliveryManager", "SubscribedContent-353694Enabled", 1);
                        RegistryHelper.SetDword(@"HKEY_CURRENT_USER\Software\Microsoft\Windows\CurrentVersion\ContentDeliveryManager", "SubscribedContent-353696Enabled", 1);
                        RegistryHelper.DeleteValue(@"HKEY_LOCAL_MACHINE\SOFTWARE\Microsoft\Windows\CurrentVersion\Policies\Explorer", "AllowOnlineTips");
                    },
                    CheckAction  = () => RegistryHelper.GetDword(@"HKEY_CURRENT_USER\Software\Microsoft\Windows\CurrentVersion\ContentDeliveryManager", "SoftLandingEnabled", 1) == 0 &&
                                       RegistryHelper.GetDword(@"HKEY_CURRENT_USER\Software\Microsoft\Windows\CurrentVersion\ContentDeliveryManager", "SubscribedContentEnabled", 1) == 0 &&
                                       RegistryHelper.GetDword(@"HKEY_CURRENT_USER\Software\Microsoft\Windows\CurrentVersion\ContentDeliveryManager", "FeatureManagementEnabled", 1) == 0 &&
                                       RegistryHelper.GetDword(@"HKEY_CURRENT_USER\Software\Microsoft\Windows\CurrentVersion\ContentDeliveryManager", "SilentInstalledAppsEnabled", 1) == 0 &&
                                       RegistryHelper.GetDword(@"HKEY_CURRENT_USER\Software\Microsoft\Windows\CurrentVersion\ContentDeliveryManager", "SystemPaneSuggestionsEnabled", 1) == 0 &&
                                       RegistryHelper.GetDword(@"HKEY_CURRENT_USER\Software\Microsoft\Windows\CurrentVersion\ContentDeliveryManager", "SubscribedContent-314559Enabled", 1) == 0 &&
                                       RegistryHelper.GetDword(@"HKEY_CURRENT_USER\Software\Microsoft\Windows\CurrentVersion\ContentDeliveryManager", "SubscribedContent-338387Enabled", 1) == 0 &&
                                       RegistryHelper.GetDword(@"HKEY_CURRENT_USER\Software\Microsoft\Windows\CurrentVersion\ContentDeliveryManager", "SubscribedContent-338388Enabled", 1) == 0 &&
                                       RegistryHelper.GetDword(@"HKEY_CURRENT_USER\Software\Microsoft\Windows\CurrentVersion\ContentDeliveryManager", "SubscribedContent-338389Enabled", 1) == 0 &&
                                       RegistryHelper.GetDword(@"HKEY_CURRENT_USER\Software\Microsoft\Windows\CurrentVersion\ContentDeliveryManager", "SubscribedContent-338393Enabled", 1) == 0 &&
                                       RegistryHelper.GetDword(@"HKEY_CURRENT_USER\Software\Microsoft\Windows\CurrentVersion\ContentDeliveryManager", "SubscribedContent-353694Enabled", 1) == 0 &&
                                       RegistryHelper.GetDword(@"HKEY_CURRENT_USER\Software\Microsoft\Windows\CurrentVersion\ContentDeliveryManager", "SubscribedContent-353696Enabled", 1) == 0 &&
                                       RegistryHelper.GetDword(@"HKEY_LOCAL_MACHINE\SOFTWARE\Microsoft\Windows\CurrentVersion\Policies\Explorer", "AllowOnlineTips", 1) == 0 },

                new Tweak { Id = "lockscreenads", Name = "Disable Lock Screen Ads", Description = "Prevents Windows Spotlight from showing ads and suggestions on the lock screen.", Category = "System", Safety = TweakSafety.Safe,
                    RunAction    = () => RegistryHelper.SetDword(@"HKEY_CURRENT_USER\Software\Microsoft\Windows\CurrentVersion\ContentDeliveryManager", "RotatingLockScreenOverlayEnabled", 0),
                    RevertAction = () => RegistryHelper.SetDword(@"HKEY_CURRENT_USER\Software\Microsoft\Windows\CurrentVersion\ContentDeliveryManager", "RotatingLockScreenOverlayEnabled", 1),
                    CheckAction  = () => RegistryHelper.GetDword(@"HKEY_CURRENT_USER\Software\Microsoft\Windows\CurrentVersion\ContentDeliveryManager", "RotatingLockScreenOverlayEnabled", 1) == 0 },

                new Tweak { Id = "autoplay", Name = "Disable AutoPlay", Description = "Stops Windows from automatically running programs when a USB drive or disc is inserted.", Category = "System", Safety = TweakSafety.Safe,
                    RunAction    = () => RegistryHelper.SetDword(@"HKEY_CURRENT_USER\Software\Microsoft\Windows\CurrentVersion\Policies\Explorer", "NoDriveTypeAutoRun", 255),
                    RevertAction = () => RegistryHelper.DeleteValue(@"HKEY_CURRENT_USER\Software\Microsoft\Windows\CurrentVersion\Policies\Explorer", "NoDriveTypeAutoRun"),
                    CheckAction  = () => RegistryHelper.GetDword(@"HKEY_CURRENT_USER\Software\Microsoft\Windows\CurrentVersion\Policies\Explorer", "NoDriveTypeAutoRun", 145) == 255 },

                new Tweak { Id = "numlock", Name = "NumLock on at Startup", Description = "Enables NumLock automatically at the login screen and after sign-in.", Category = "System", Safety = TweakSafety.Safe,
                    RunAction    = () =>
                    {
                        RegistryHelper.SetString(@"HKEY_CURRENT_USER\Control Panel\Keyboard", "InitialKeyboardIndicators", "2");
                        RegistryHelper.SetString(@"HKEY_USERS\.DEFAULT\Control Panel\Keyboard", "InitialKeyboardIndicators", "2147483650");
                    },
                    RevertAction = () =>
                    {
                        RegistryHelper.SetString(@"HKEY_CURRENT_USER\Control Panel\Keyboard", "InitialKeyboardIndicators", "0");
                        RegistryHelper.SetString(@"HKEY_USERS\.DEFAULT\Control Panel\Keyboard", "InitialKeyboardIndicators", "2147483648");
                    },
                    CheckAction  = () => RegistryHelper.GetString(@"HKEY_CURRENT_USER\Control Panel\Keyboard", "InitialKeyboardIndicators", "0") == "2" &&
                                       RegistryHelper.GetString(@"HKEY_USERS\.DEFAULT\Control Panel\Keyboard", "InitialKeyboardIndicators", "") == "2147483650" },

                new Tweak { Id = "noautoreboot", Name = "Prevent Update Auto-Reboot", Description = "Stops Windows from automatically restarting to apply updates while you are logged in.", Category = "System", Safety = TweakSafety.Safe,
                    RunAction    = () => RegistryHelper.SetDword(@"HKEY_LOCAL_MACHINE\SOFTWARE\Policies\Microsoft\Windows\WindowsUpdate\AU", "NoAutoRebootWithLoggedOnUsers", 1),
                    RevertAction = () => RegistryHelper.DeleteValue(@"HKEY_LOCAL_MACHINE\SOFTWARE\Policies\Microsoft\Windows\WindowsUpdate\AU", "NoAutoRebootWithLoggedOnUsers"),
                    CheckAction  = () => RegistryHelper.GetDword(@"HKEY_LOCAL_MACHINE\SOFTWARE\Policies\Microsoft\Windows\WindowsUpdate\AU", "NoAutoRebootWithLoggedOnUsers", 0) == 1 },

                new Tweak { Id = "backgroundapps", Name = "Disable Background Apps", Description = "Prevents UWP apps from running or updating in the background.", Category = "Privacy", Safety = TweakSafety.Moderate,
                    RunAction    = () =>
                    {
                        RegistryHelper.SetDword(@"HKEY_CURRENT_USER\Software\Microsoft\Windows\CurrentVersion\BackgroundAccessApplications", "GlobalUserDisabled", 1);
                        RegistryHelper.SetDword(@"HKEY_LOCAL_MACHINE\SOFTWARE\Policies\Microsoft\Windows\AppPrivacy", "LetAppsRunInBackground", 2);
                    },
                    RevertAction = () =>
                    {
                        RegistryHelper.SetDword(@"HKEY_CURRENT_USER\Software\Microsoft\Windows\CurrentVersion\BackgroundAccessApplications", "GlobalUserDisabled", 0);
                        RegistryHelper.DeleteValue(@"HKEY_LOCAL_MACHINE\SOFTWARE\Policies\Microsoft\Windows\AppPrivacy", "LetAppsRunInBackground");
                    },
                    CheckAction  = () => RegistryHelper.GetDword(@"HKEY_CURRENT_USER\Software\Microsoft\Windows\CurrentVersion\BackgroundAccessApplications", "GlobalUserDisabled", 0) == 1 &&
                                       RegistryHelper.GetDword(@"HKEY_LOCAL_MACHINE\SOFTWARE\Policies\Microsoft\Windows\AppPrivacy", "LetAppsRunInBackground", 0) == 2 },

                new Tweak { Id = "remoteassistance", Name = "Disable Remote Assistance", Description = "Prevents others from connecting to your PC via Windows Remote Assistance.", Category = "Privacy", Safety = TweakSafety.Safe,
                    RunAction    = () => RegistryHelper.SetDword(@"HKEY_LOCAL_MACHINE\SYSTEM\CurrentControlSet\Control\Remote Assistance", "fAllowToGetHelp", 0),
                    RevertAction = () => RegistryHelper.SetDword(@"HKEY_LOCAL_MACHINE\SYSTEM\CurrentControlSet\Control\Remote Assistance", "fAllowToGetHelp", 1),
                    CheckAction  = () => RegistryHelper.GetDword(@"HKEY_LOCAL_MACHINE\SYSTEM\CurrentControlSet\Control\Remote Assistance", "fAllowToGetHelp", 1) == 0 },

                new Tweak { Id = "cloudclipboard", Name = "Disable Cloud Clipboard Sync", Description = "Stops clipboard content from being synced to Microsoft's cloud across your devices.", Category = "Privacy", Safety = TweakSafety.Safe,
                    RunAction    = () => RegistryHelper.SetDword(@"HKEY_CURRENT_USER\Software\Microsoft\Clipboard", "EnableCloudClipboard", 0),
                    RevertAction = () => RegistryHelper.SetDword(@"HKEY_CURRENT_USER\Software\Microsoft\Clipboard", "EnableCloudClipboard", 1),
                    CheckAction  = () => RegistryHelper.GetDword(@"HKEY_CURRENT_USER\Software\Microsoft\Clipboard", "EnableCloudClipboard", 1) == 0 },

                new Tweak { Id = "sysmain", Name = "Disable SysMain", Description = "Stops the Superfetch service that preloads apps into RAM. Recommended on SSDs.", Category = "Performance", Safety = TweakSafety.Moderate,
                    RunAction    = () => RegistryHelper.SetDword(@"HKEY_LOCAL_MACHINE\SYSTEM\CurrentControlSet\Services\SysMain", "Start", 4),
                    RevertAction = () => RegistryHelper.SetDword(@"HKEY_LOCAL_MACHINE\SYSTEM\CurrentControlSet\Services\SysMain", "Start", 2),
                    CheckAction  = () => RegistryHelper.GetDword(@"HKEY_LOCAL_MACHINE\SYSTEM\CurrentControlSet\Services\SysMain", "Start", 2) == 4 },

                new Tweak { Id = "searchindex", Name = "Disable Search Indexing", Description = "Stops Windows from indexing files in the background. Reduces disk usage, especially on HDDs.", Category = "Performance", Safety = TweakSafety.Moderate,
                    RunAction    = () => RegistryHelper.SetDword(@"HKEY_LOCAL_MACHINE\SYSTEM\CurrentControlSet\Services\WSearch", "Start", 4),
                    RevertAction = () => RegistryHelper.SetDword(@"HKEY_LOCAL_MACHINE\SYSTEM\CurrentControlSet\Services\WSearch", "Start", 2),
                    CheckAction  = () => RegistryHelper.GetDword(@"HKEY_LOCAL_MACHINE\SYSTEM\CurrentControlSet\Services\WSearch", "Start", 2) == 4 },

                new Tweak { Id = "deliveryopt", Name = "Disable Delivery Optimization", Description = "Prevents Windows from using your bandwidth to upload updates to other PCs on the internet.", Category = "Performance", Safety = TweakSafety.Safe,
                    RunAction    = () => RegistryHelper.SetDword(@"HKEY_LOCAL_MACHINE\SOFTWARE\Policies\Microsoft\Windows\DeliveryOptimization", "DODownloadMode", 0),
                    RevertAction = () => RegistryHelper.DeleteValue(@"HKEY_LOCAL_MACHINE\SOFTWARE\Policies\Microsoft\Windows\DeliveryOptimization", "DODownloadMode"),
                    CheckAction  = () => RegistryHelper.GetDword(@"HKEY_LOCAL_MACHINE\SOFTWARE\Policies\Microsoft\Windows\DeliveryOptimization", "DODownloadMode", 1) == 0 },

                new Tweak { Id = "onedrive", Name = "Disable OneDrive", Description = "Stops OneDrive file sync and its background integration.", Category = "Performance", Safety = TweakSafety.Moderate,
                    RunAction    = () => RegistryHelper.SetDword(@"HKEY_LOCAL_MACHINE\SOFTWARE\Policies\Microsoft\Windows\OneDrive", "DisableFileSyncNGSC", 1),
                    RevertAction = () => RegistryHelper.DeleteValue(@"HKEY_LOCAL_MACHINE\SOFTWARE\Policies\Microsoft\Windows\OneDrive", "DisableFileSyncNGSC"),
                    CheckAction  = () => RegistryHelper.GetDword(@"HKEY_LOCAL_MACHINE\SOFTWARE\Policies\Microsoft\Windows\OneDrive", "DisableFileSyncNGSC", 0) == 1 },

                new Tweak { Id = "fileexplorerads", Name = "Disable File Explorer Ads", Description = "Turns off sync provider and cloud promo banners in File Explorer.", Category = "System", Safety = TweakSafety.Safe,
                    RunAction    = () => RegistryHelper.SetDword(@"HKEY_CURRENT_USER\Software\Microsoft\Windows\CurrentVersion\Explorer\Advanced", "ShowSyncProviderNotifications", 0),
                    RevertAction = () => RegistryHelper.SetDword(@"HKEY_CURRENT_USER\Software\Microsoft\Windows\CurrentVersion\Explorer\Advanced", "ShowSyncProviderNotifications", 1),
                    CheckAction  = () => RegistryHelper.GetDword(@"HKEY_CURRENT_USER\Software\Microsoft\Windows\CurrentVersion\Explorer\Advanced", "ShowSyncProviderNotifications", 1) == 0 },

                new Tweak { Id = "autoexplore", Name = "Disable Explorer Auto Discovery", Description = "Stops Explorer from guessing a folder's type (Pictures, Music, Videos) and changing its view. Resets your saved folder views once.", Category = "System", Safety = TweakSafety.Moderate,
                    RunAction    = () =>
                    {
                        RegistryHelper.DeleteKey(@"HKEY_CURRENT_USER\Software\Classes\Local Settings\Software\Microsoft\Windows\Shell\Bags");
                        RegistryHelper.DeleteKey(@"HKEY_CURRENT_USER\Software\Classes\Local Settings\Software\Microsoft\Windows\Shell\BagMRU");
                        RegistryHelper.SetString(@"HKEY_CURRENT_USER\Software\Classes\Local Settings\Software\Microsoft\Windows\Shell\Bags\AllFolders\Shell", "FolderType", "NotSpecified");
                    },
                    RevertAction = () =>
                    {
                        // Deleting both keys returns Explorer to its stock behaviour; it rebuilds them on demand.
                        RegistryHelper.DeleteKey(@"HKEY_CURRENT_USER\Software\Classes\Local Settings\Software\Microsoft\Windows\Shell\Bags");
                        RegistryHelper.DeleteKey(@"HKEY_CURRENT_USER\Software\Classes\Local Settings\Software\Microsoft\Windows\Shell\BagMRU");
                    },
                    CheckAction  = () => RegistryHelper.GetString(@"HKEY_CURRENT_USER\Software\Classes\Local Settings\Software\Microsoft\Windows\Shell\Bags\AllFolders\Shell", "FolderType", "") == "NotSpecified" },

                new Tweak { Id = "explorerhomegallery", Name = "Remove Explorer Home & Gallery", Description = "Removes Home and Gallery from the Explorer sidebar and opens This PC by default.", Category = "System", Safety = TweakSafety.Moderate,
                    RunAction    = () =>
                    {
                        RegistryHelper.DeleteKey(@"HKEY_LOCAL_MACHINE\SOFTWARE\Microsoft\Windows\CurrentVersion\Explorer\Desktop\NameSpace_36354489\{f874310e-b6b7-47dc-bc84-b9e6b38f5903}");
                        RegistryHelper.SetDword(@"HKEY_CURRENT_USER\Software\Classes\CLSID\{e88865ea-0e1c-4e20-9aa6-edcd0212c87c}", "System.IsPinnedToNameSpaceTree", 0);
                        RegistryHelper.SetDword(@"HKEY_CURRENT_USER\Software\Microsoft\Windows\CurrentVersion\Explorer\Advanced", "LaunchTo", 1);
                    },
                    RevertAction = () =>
                    {
                        // Put Home back exactly as Windows ships it, including its default value.
                        RegistryHelper.CreateKey(@"HKEY_LOCAL_MACHINE\SOFTWARE\Microsoft\Windows\CurrentVersion\Explorer\Desktop\NameSpace_36354489\{f874310e-b6b7-47dc-bc84-b9e6b38f5903}");
                        RegistryHelper.SetString(@"HKEY_LOCAL_MACHINE\SOFTWARE\Microsoft\Windows\CurrentVersion\Explorer\Desktop\NameSpace_36354489\{f874310e-b6b7-47dc-bc84-b9e6b38f5903}", "", "CLSID_MSGraphHomeFolder");
                        RegistryHelper.DeleteValue(@"HKEY_CURRENT_USER\Software\Classes\CLSID\{e88865ea-0e1c-4e20-9aa6-edcd0212c87c}", "System.IsPinnedToNameSpaceTree");
                        RegistryHelper.DeleteValue(@"HKEY_CURRENT_USER\Software\Microsoft\Windows\CurrentVersion\Explorer\Advanced", "LaunchTo");
                    },
                    CheckAction  = () => !RegistryHelper.KeyExists(@"HKEY_LOCAL_MACHINE\SOFTWARE\Microsoft\Windows\CurrentVersion\Explorer\Desktop\NameSpace_36354489\{f874310e-b6b7-47dc-bc84-b9e6b38f5903}") &&
                                       RegistryHelper.GetDwordOrNull(@"HKEY_CURRENT_USER\Software\Classes\CLSID\{e88865ea-0e1c-4e20-9aa6-edcd0212c87c}", "System.IsPinnedToNameSpaceTree") == 0 &&
                                       RegistryHelper.GetDword(@"HKEY_CURRENT_USER\Software\Microsoft\Windows\CurrentVersion\Explorer\Advanced", "LaunchTo", 2) == 1 },

                new Tweak { Id = "classiccontextmenu", Name = "Set Classic Right-Click Menu", Description = "Restores the classic Explorer context menu in Windows 11.", Category = "System", Safety = TweakSafety.Safe,
                    RunAction    = () =>
                    {
                        const string keyPath = @"HKEY_CURRENT_USER\Software\Classes\CLSID\{86ca1aa0-34aa-4e8b-a509-50c905bae2a2}\InprocServer32";
                        RegistryHelper.CreateKey(keyPath);
                        RegistryHelper.SetString(keyPath, "", "");
                    },
                    RevertAction = () => RegistryHelper.DeleteKey(@"HKEY_CURRENT_USER\Software\Classes\CLSID\{86ca1aa0-34aa-4e8b-a509-50c905bae2a2}"),
                    CheckAction  = () => RegistryHelper.KeyExists(@"HKEY_CURRENT_USER\Software\Classes\CLSID\{86ca1aa0-34aa-4e8b-a509-50c905bae2a2}\InprocServer32") &&
                                       string.IsNullOrEmpty(RegistryHelper.GetStringOrNull(@"HKEY_CURRENT_USER\Software\Classes\CLSID\{86ca1aa0-34aa-4e8b-a509-50c905bae2a2}\InprocServer32", "")) },

                new Tweak { Id = "excludedriverupdates", Name = "Exclude Driver Updates", Description = "Stops Windows Update from pushing driver updates automatically.", Category = "Performance", Safety = TweakSafety.Moderate,
                    RunAction    = () => RegistryHelper.SetDword(@"HKEY_LOCAL_MACHINE\SOFTWARE\Policies\Microsoft\Windows\WindowsUpdate", "ExcludeWUDriversInQualityUpdate", 1),
                    RevertAction = () => RegistryHelper.DeleteValue(@"HKEY_LOCAL_MACHINE\SOFTWARE\Policies\Microsoft\Windows\WindowsUpdate", "ExcludeWUDriversInQualityUpdate"),
                    CheckAction  = () => RegistryHelper.GetDword(@"HKEY_LOCAL_MACHINE\SOFTWARE\Policies\Microsoft\Windows\WindowsUpdate", "ExcludeWUDriversInQualityUpdate", 0) == 1 },
        };
    }
}
