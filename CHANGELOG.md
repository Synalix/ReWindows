# Changelog

## 0.1.3

**The biggest release so far.** Eight months after 0.1.2 this is close to a new app: a redesigned interface, a tweak library more than twice the size, a safety net of restore points, and an updater so you never have to come back to this page to stay current.

At a glance, compared with 0.1.2:

| | 0.1.2 | 0.1.3 |
|---|---|---|
| Tweaks | 33 | **82** |
| Removable apps | 19 | **37** |
| Restore point before changes | no | **yes, verified** |
| Updates | manual | **built in** |
| Interface | basic list | **redesigned** |

### New
- **A new look.** The tweak and app lists were redesigned from scratch: one row per item with a short description and a safety badge, filter chips and search at the top, and the actions (Select all, Safe only, Apply, Revert) in a bar at the bottom where you expect them. The window now shrinks down to 720 px wide without anything overlapping. There is also a new logo.
- **82 tweaks, rewritten.** The old list was thin, so it was rebuilt from scratch around what is actually worth doing. They are sorted into Debloat, Privacy, Performance and Improve, and every one has a Safe, Moderate or Dangerous label.
- **A restore point before every change.** ReWindows creates one and checks that it really exists before touching anything. If Windows refuses, you choose: Retry, Apply anyway, or Cancel. (If System Restore was switched off for `C:`, ReWindows turns it on first. You can disable the whole thing in Settings.)
- **Updates from GitHub.** ReWindows checks for a newer release when it starts and shows a banner with **Update** and **Later**. It downloads the new exe, checks it against the SHA-256 GitHub publishes, and installs it when you click **Restart now** or the next time you open the app. Turn it off in Settings if you prefer.
- **37 apps you can remove**, up from 19, including Copilot, Teams, Clipchamp, Phone Link, Xbox, Netflix, TikTok and the promoted third-party apps some PCs ship with. Every one can be put back through winget, and if winget is missing ReWindows now offers to install it.
- **Soft gradient** background, and your background choice is remembered between runs.

### Fixed
- Changing the theme colour no longer opens a small extra panel that only fills the window after you switch tabs.
- Reverting Group Policy tweaks now removes policy values instead of writing fake defaults, which could leave Settings showing "Some of these settings are managed by your organization". Registry tweaks still restore their declared defaults rather than a snapshot of each user's previous custom values.
- **Disable Widgets** was changing the Chat button setting instead of the Widgets one.
- **Disable Explorer Auto Discovery** wiped your saved folder views without turning auto discovery off. It now does what it says.
- **Remove Explorer Home & Gallery** had its keys in the wrong place and could report itself as applied when it was not. Rewritten, and revert restores Home exactly as Windows ships it.
- **Disable Background Apps** said "applied" when only half of it was. The Game Bar, Bing and Inking & Typing tweaks had the same kind of gap and now check everything they change.
- Windows Maps is gone from the app list: its Store link points at an unrelated third-party app, so Restore would have installed the wrong thing. "Paint Cocreator" is now just "Microsoft Paint", because that is what removing it does. Spotify restores from the Store version again.
- Five tweaks (unused services, telemetry services, driver updates, location, background apps) were marked Safe and are now Moderate, since they can change how Windows behaves.
- Restore point creation no longer leaves the "one per 24 hours" setting switched off if it times out.
- The update installer refuses a download that has no checksum or does not come from GitHub, and only accepts an asset named `ReWindows.exe`.
- A window dismissed with Esc during the restore point or winget prompts could leave the app stuck on "busy". It now counts as Cancel.
- Settings are written safely, so a crash cannot leave a half-written file.

### Under the hood
- Moved to Avalonia 12 and SukiUI 7 on .NET 10. The XAML previewer works again.
- The code is organised into `Models`, `Services`, `ViewModels` and `Views`.
- Releases are automated: pushing a tag like `v0.1.3` builds and publishes `ReWindows.exe`, with these notes.
