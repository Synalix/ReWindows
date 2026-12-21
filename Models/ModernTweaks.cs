using ReWindows.ViewModels;
using System.Collections.Generic;
using static ReWindows.Models.TweakBuilder;

namespace ReWindows.Models
{
    /// <summary>
    /// Registry-only tweaks, defined as data. Revert null = delete the value (Windows default is "not set").
    /// </summary>
    public static class ModernTweaks
    {
        private const string Cdm = @"Software\Microsoft\Windows\CurrentVersion\ContentDeliveryManager";
        private const string Explorer = @"Software\Microsoft\Windows\CurrentVersion\Explorer";
        private const string Advanced = Explorer + @"\Advanced";
        private const string Edge = @"SOFTWARE\Policies\Microsoft\Edge";
        private const string MmcssProfile = @"SOFTWARE\Microsoft\Windows NT\CurrentVersion\Multimedia\SystemProfile";
        private const string Desktop = @"Control Panel\Desktop";

        public static IEnumerable<Tweak> Create()
        {
            // ------------------------------------------------------------------ DEBLOAT
            yield return Make("silentinstalls", "Stop Silent App Installs", "Stops Windows from quietly installing sponsored apps (Candy Crush and friends) after updates and on new accounts.", "Debloat", TweakSafety.Safe,
                User(Cdm, "PreInstalledAppsEnabled", 0, 1), User(Cdm, "PreInstalledAppsEverEnabled", 0, 1),
                User(Cdm, "OEMPreInstalledAppsEnabled", 0, 1), User(Cdm, "ContentDeliveryAllowed", 0, 1));

            yield return Make("settingsads", "Remove Microsoft 365 Ads From Settings", "Hides the Microsoft 365 and account promotions on the Settings home page.", "Debloat", TweakSafety.Safe,
                Machine(@"SOFTWARE\Policies\Microsoft\Windows\CloudContent", "DisableConsumerAccountStateContent", 1, null));

            yield return Make("welcomeexperience", "Skip \"Welcome Experience\" Pages", "Stops the full-screen \"Let's finish setting up your device\" and \"What's new\" pages after updates.", "Debloat", TweakSafety.Safe,
                User(Cdm, "SubscribedContent-310093Enabled", 0, 1));

            yield return Make("startrecommended", "Hide Start Menu Recommended Section", "Removes the \"Recommended\" files and apps block from Start. Takes full effect on Pro, Enterprise and Education.", "Debloat", TweakSafety.Moderate,
                Machine(@"SOFTWARE\Policies\Microsoft\Windows\Explorer", "HideRecommendedSection", 1, null));

            yield return Make("phonelinkstart", "Hide Phone Link In Start", "Removes the \"mobile device\" panel from the Start menu.", "Debloat", TweakSafety.Safe,
                User(@"Software\Microsoft\Windows\CurrentVersion\Start\Companions\Microsoft.YourPhone_8wekyb3d8bbwe", "IsEnabled", 0, 1));

            yield return Make("taskbarclutter", "Clean Up The Taskbar", "Hides the Task View button and the search box. Search stays one click away on the Windows key.", "Debloat", TweakSafety.Safe,
                User(Advanced, "ShowTaskViewButton", 0, 1), User(@"Software\Microsoft\Windows\CurrentVersion\Search", "SearchboxTaskbarMode", 0, null));

            yield return Make("edgeads", "Quiet Microsoft Edge", "Turns off Edge's shopping assistant, MSN news feed, sponsored top sites, recommendations, follow prompts and first-run pages. Edge will say it is managed by your organization.", "Debloat", TweakSafety.Safe,
                Machine(Edge, "NewTabPageContentEnabled", 0, null), Machine(Edge, "NewTabPageHideDefaultTopSites", 1, null),
                Machine(Edge, "EdgeShoppingAssistantEnabled", 0, null), Machine(Edge, "ShowRecommendationsEnabled", 0, null),
                Machine(Edge, "EdgeFollowEnabled", 0, null), Machine(Edge, "HideFirstRunExperience", 1, null),
                Machine(Edge, "PersonalizationReportingEnabled", 0, null), Machine(Edge, "UserFeedbackAllowed", 0, null));

            yield return Make("edgeai", "Remove Copilot From Edge", "Disables the Copilot sidebar, page-context sharing and the Microsoft 365 Copilot icon in Edge.", "Debloat", TweakSafety.Safe,
                Machine(Edge, "HubsSidebarEnabled", 0, null), Machine(Edge, "CopilotPageContext", 0, null),
                Machine(Edge, "CopilotCDPPageContext", 0, null), Machine(Edge, "Microsoft365CopilotChatIconEnabled", 0, null));

            yield return Make("notepadai", "Disable AI In Notepad And Paint", "Turns off Rewrite/Summarize in Notepad and Cocreator, Generative Fill and Image Creator in Paint.", "Debloat", TweakSafety.Safe,
                Machine(@"SOFTWARE\Policies\WindowsNotepad", "DisableAIFeatures", 1, null),
                Machine(@"SOFTWARE\Microsoft\Windows\CurrentVersion\Policies\Paint", "DisableCocreator", 1, null),
                Machine(@"SOFTWARE\Microsoft\Windows\CurrentVersion\Policies\Paint", "DisableGenerativeFill", 1, null),
                Machine(@"SOFTWARE\Microsoft\Windows\CurrentVersion\Policies\Paint", "DisableImageCreator", 1, null),
                Machine(@"SOFTWARE\Microsoft\Windows\CurrentVersion\Policies\Paint", "DisableGenerativeErase", 1, null));

            yield return Make("devicecompanion", "Block Vendor Software Auto-Install", "Stops Windows from downloading manufacturer apps (Razer, Logitech, printer suites) when you plug a device in.", "Debloat", TweakSafety.Moderate,
                Machine(@"SOFTWARE\Policies\Microsoft\Windows\Device Metadata", "PreventDeviceMetadataFromNetwork", 1, null),
                Machine(@"SOFTWARE\Microsoft\Windows\CurrentVersion\Device Installer", "DisableCoInstallers", 1, null));

            yield return Make("xboxservices", "Disable Xbox Services", "Turns off the four Xbox background services. Do not use if you play Game Pass or Xbox Store games. Needs a reboot.", "Debloat", TweakSafety.Moderate,
                Service("XblAuthManager", 4, 3), Service("XblGameSave", 4, 3), Service("XboxNetApiSvc", 4, 3), Service("XboxGipSvc", 4, 3));

            yield return Make("uselessservices", "Disable Unused Services", "Disables Retail Demo, Phone, Media Player sharing and Maps downloader. Rarely used on a normal PC. Needs a reboot.", "Debloat", TweakSafety.Moderate,
                Service("RetailDemo", 4, 3), Service("PhoneSvc", 4, 3), Service("WMPNetworkSvc", 4, 3), Service("MapsBroker", 4, 2));

            // ------------------------------------------------------------------ PRIVACY
            yield return Make("diagtrackservice", "Stop The Telemetry Services", "Disables the Connected User Experiences (DiagTrack) and WAP push services that upload diagnostic data. Needs a reboot.", "Privacy", TweakSafety.Moderate,
                Service("DiagTrack", 4, 2), Service("dmwappushservice", 4, 3));

            yield return Make("ceip", "Opt Out Of Customer Experience Program", "Disables the Customer Experience Improvement Program, application telemetry and the program inventory collector.", "Privacy", TweakSafety.Safe,
                Machine(@"SOFTWARE\Policies\Microsoft\SQMClient\Windows", "CEIPEnable", 0, null),
                Machine(@"SOFTWARE\Policies\Microsoft\Windows\AppCompat", "AITEnable", 0, null),
                Machine(@"SOFTWARE\Policies\Microsoft\Windows\AppCompat", "DisableInventory", 1, null),
                Machine(@"SOFTWARE\Policies\Microsoft\Windows\AppCompat", "DisableUAR", 1, null));

            yield return Make("errorreporting", "Disable Error Reporting", "Stops Windows from sending crash reports to Microsoft. Local crash dumps still work.", "Privacy", TweakSafety.Safe,
                Machine(@"SOFTWARE\Microsoft\Windows\Windows Error Reporting", "Disabled", 1, null),
                Machine(@"SOFTWARE\Policies\Microsoft\Windows\Windows Error Reporting", "Disabled", 1, null));

            yield return Make("languageoptout", "Hide Language List From Websites", "Stops websites from reading your installed languages through Windows.", "Privacy", TweakSafety.Safe,
                User(@"Control Panel\International\User Profile", "HttpAcceptLanguageOptOut", 1, null));

            yield return Make("findmydevice", "Disable Find My Device", "Stops the device from reporting its location to Microsoft. You can no longer locate it from your Microsoft account.", "Privacy", TweakSafety.Moderate,
                Machine(@"SOFTWARE\Policies\Microsoft\FindMyDevice", "AllowFindMyDevice", 0, null));

            yield return Make("signinrestart", "Don't Reuse Sign-In Info After Updates", "Stops Windows from using your sign-in credentials to finish setup and auto-reopen apps after an update.", "Privacy", TweakSafety.Safe,
                Machine(@"SOFTWARE\Microsoft\Windows\CurrentVersion\Policies\System", "DisableAutomaticRestartSignOn", 1, null));

            yield return Make("recentfiles", "Hide Recent And Frequent Files", "Stops Explorer from listing recently opened files and frequently used folders in Quick Access.", "Privacy", TweakSafety.Safe,
                User(Explorer, "ShowRecent", 0, 1), User(Explorer, "ShowFrequent", 0, 1));

            // ------------------------------------------------------------------ PERFORMANCE
            yield return Make("fastshutdown", "Faster Shutdown", "Cuts the time Windows waits for apps and services to close from 5-20 seconds to 2. Apps that hang are closed automatically, so save your work first.", "Performance", TweakSafety.Moderate,
                UserText(Desktop, "WaitToKillAppTimeout", "2000", "20000"), UserText(Desktop, "HungAppTimeout", "2000", "5000"),
                UserText(Desktop, "AutoEndTasks", "1", "0"), MachineText(@"SYSTEM\CurrentControlSet\Control", "WaitToKillServiceTimeout", "2000", "5000"));

            yield return Make("fastmenus", "Instant Menus", "Removes the 400 ms delay before sub-menus open.", "Performance", TweakSafety.Safe,
                UserText(Desktop, "MenuShowDelay", "0", "400"));

            yield return Make("gpuscheduling", "Hardware-Accelerated GPU Scheduling", "Lets the GPU manage its own memory scheduling. Lower latency on most modern cards, needs a recent driver. Reboot required.", "Performance", TweakSafety.Moderate,
                Machine(@"SYSTEM\CurrentControlSet\Control\GraphicsDrivers", "HwSchMode", 2, null));

            yield return Make("gamepriority", "Prioritize Games", "Gives games a higher GPU and CPU priority in the multimedia scheduler and removes the network throttle used for media playback.", "Performance", TweakSafety.Moderate,
                Machine(MmcssProfile, "NetworkThrottlingIndex", unchecked((int)0xFFFFFFFF), 10), Machine(MmcssProfile, "SystemResponsiveness", 0, 20),
                Machine(MmcssProfile + @"\Tasks\Games", "Priority", 6, 2),
                MachineText(MmcssProfile + @"\Tasks\Games", "Scheduling Category", "High", "Medium"),
                MachineText(MmcssProfile + @"\Tasks\Games", "SFIO Priority", "High", "Normal"));

            yield return Make("powerthrottling", "Disable Power Throttling", "Stops Windows from slowing down background processes to save power. Use on desktops only: it costs battery life on laptops.", "Performance", TweakSafety.Moderate,
                Machine(@"SYSTEM\CurrentControlSet\Control\Power\PowerThrottling", "PowerThrottlingOff", 1, null));

            yield return Make("firstlogonanimation", "Skip First Sign-In Animation", "Removes the \"Hi / We're getting things ready\" screen when a user signs in for the first time.", "Performance", TweakSafety.Safe,
                Machine(@"SOFTWARE\Microsoft\Windows\CurrentVersion\Policies\System", "EnableFirstLogonAnimation", 0, null));

            yield return Make("edgebackground", "Stop Edge Running In The Background", "Disables Edge's startup boost and background mode, which keep it in memory even when closed.", "Performance", TweakSafety.Safe,
                Machine(Edge, "StartupBoostEnabled", 0, null), Machine(Edge, "BackgroundModeEnabled", 0, null));

            yield return Make("explorerpreload", "Don't Preload File Explorer", "Stops Windows from pre-launching Explorer windows at sign-in to save memory.", "Performance", TweakSafety.Safe,
                User(Advanced, "ShouldPrelaunchFileExplorer", 0, null));

            // ------------------------------------------------------------------ IMPROVE
            yield return Make("endtask", "End Task From The Taskbar", "Adds \"End task\" to the right-click menu of every taskbar app. Kills frozen programs in one click.", "Improve", TweakSafety.Safe,
                User(Advanced + @"\TaskbarDeveloperSettings", "TaskbarEndTask", 1, null));

            yield return Make("mouseprecision", "Disable Mouse Acceleration", "Turns off \"Enhance pointer precision\" so the cursor moves the same distance for the same hand movement. Standard for gaming.", "Improve", TweakSafety.Safe,
                UserText(@"Control Panel\Mouse", "MouseSpeed", "0", "1"), UserText(@"Control Panel\Mouse", "MouseThreshold1", "0", "6"),
                UserText(@"Control Panel\Mouse", "MouseThreshold2", "0", "10"));

            yield return Make("clockseconds", "Show Seconds In The Clock", "Adds seconds to the taskbar clock.", "Improve", TweakSafety.Safe,
                User(Advanced, "ShowSecondsInSystemClock", 1, 0));

            yield return Make("fullpathtitle", "Show Full Path In Explorer Title", "Shows the whole folder path in the title bar of File Explorer windows.", "Improve", TweakSafety.Safe,
                User(Explorer + @"\CabinetState", "FullPath", 1, 0));

            yield return Make("compactexplorer", "Compact File Explorer", "Reduces the spacing between items in File Explorer lists so more files fit on screen.", "Improve", TweakSafety.Safe,
                User(Advanced, "UseCompactMode", 1, 0));

            yield return Make("lastactiveclick", "Taskbar Click Opens Last Window", "Clicking a taskbar icon with several windows open jumps to the last active one instead of showing the preview list.", "Improve", TweakSafety.Safe,
                User(Advanced, "LastActiveClick", 1, 0));

            yield return Make("noaeroshake", "Disable Aero Shake", "Stops other windows from minimizing when you shake one by accident.", "Improve", TweakSafety.Safe,
                User(Advanced, "DisallowShaking", 1, null));

            yield return Make("longpaths", "Enable Long File Paths", "Lets Windows and apps use file paths longer than 260 characters. Fixes copy and delete errors with deep folders.", "Improve", TweakSafety.Safe,
                Machine(@"SYSTEM\CurrentControlSet\Control\FileSystem", "LongPathsEnabled", 1, 0));

            yield return Make("detailedbsod", "Detailed Blue Screens", "Shows the technical details of a crash on the blue screen instead of only a QR code and a smiley.", "Improve", TweakSafety.Safe,
                Machine(@"SYSTEM\CurrentControlSet\Control\CrashControl", "DisplayParameters", 1, null),
                Machine(@"SYSTEM\CurrentControlSet\Control\CrashControl", "DisableEmoticon", 1, null));

            yield return Make("verbosestatus", "Verbose Sign-In And Shutdown Messages", "Shows what Windows is doing during startup, sign-in and shutdown instead of \"Please wait\".", "Improve", TweakSafety.Safe,
                Machine(@"SOFTWARE\Microsoft\Windows\CurrentVersion\Policies\System", "VerboseStatus", 1, null));

            yield return Make("utcclock", "Use UTC Hardware Clock (Dual Boot)", "Stops Windows and Linux from fighting over the hardware clock. Only for dual-boot PCs, otherwise the clock will be wrong.", "Improve", TweakSafety.Moderate,
                Machine(@"SYSTEM\CurrentControlSet\Control\TimeZoneInformation", "RealTimeIsUniversal", 1, null));

            yield return Make("skiplockscreen", "Skip The Lock Screen", "Goes straight to the sign-in screen. Works on Pro, Enterprise and Education.", "Improve", TweakSafety.Moderate,
                Machine(@"SOFTWARE\Policies\Microsoft\Windows\Personalization", "NoLockScreen", 1, null));

            yield return Make("noasapupdates", "Don't Get Updates \"As Soon As Available\"", "Turns off the optional early feature rollout so you get new Windows features only when they are fully released.", "Improve", TweakSafety.Safe,
                Machine(@"SOFTWARE\Microsoft\WindowsUpdate\UX\Settings", "IsContinuousInnovationOptedIn", 0, null));

            // Ultimate Performance power plan (needs powercfg, so not a plain registry tweak).
            yield return new Tweak
            {
                Id = "ultimateplan", Name = "Ultimate Performance Power Plan", Category = "Performance", Safety = TweakSafety.Moderate,
                Description = "Switches to the hidden Ultimate Performance plan: no CPU parking or throttling, always at full speed. Uses more power, avoid on laptops.",
                RunAction = () => PowerShellHelper.SetUltimatePlan(true),
                RevertAction = () => PowerShellHelper.SetUltimatePlan(false),
                CheckAction = PowerShellHelper.IsUltimatePlanActive,
            };
        }
    }
}
