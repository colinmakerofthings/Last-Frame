# Last-Frame

![C#](https://img.shields.io/badge/C%23-239120?style=flat&logo=csharp&logoColor=white)
![.NET](https://img.shields.io/badge/.NET-512BD4?style=flat&logo=dotnet&logoColor=white)
![License](https://img.shields.io/badge/license-GPLv3-blue.svg)
![Jellyfin](https://img.shields.io/badge/Jellyfin-10.11.3-purple.svg)

Automatic cleanup of Jellyfin watch progress.

LastFrame is a Jellyfin plugin that automatically cleans up watch progress.

If something is almost finished, it gets marked as watched.
If something was barely started and then abandoned, it gets reset to unwatched.

## Features

* **Automatic watch completion** - Mark items as watched when playback passes a configurable percentage (default: 98%)
* **Abandoned item cleanup** - Reset items to unwatched if only a small portion was watched (default: ≤10%) and enough time has passed (default: 7 days)
* **Dry-run mode** - Test your configuration without making changes; the scheduled task shows "[DRY RUN]" in the dashboard
* **Scheduled background task** - Runs automatically at 3 AM daily (configurable)
* **Full dashboard configuration** - Configure all settings via the Jellyfin admin dashboard with real-time validation
* **Per-user operation** - Works independently for each user and respects existing watch history
* **Media type filtering** - Choose to process Movies, Episodes, or both
* **Info-level logging** - Logs all status changes with user, item, and completion percentage details

## Installation

### From Source

1. Clone this repository
2. Build the plugin:
   ```bash
   dotnet build -c Release
   ```
3. Copy `bin/Release/net9.0/Jellyfin.Plugin.LastFrame.dll` to your Jellyfin plugins directory:
   - Windows: `%AppData%\Jellyfin\Server\plugins\LastFrame\`
   - Linux: `/var/lib/jellyfin/plugins/LastFrame/`
   - Docker: `/config/plugins/LastFrame/`
4. Restart Jellyfin
5. Configure settings under Dashboard → Plugins → LastFrame

## Configuration

Configure all settings via Dashboard → Plugins → LastFrame:

### Thresholds

* **Completion Threshold** (0-100%, default: 98%) - Items with playback position at or above this percentage will be marked as watched
* **Abandonment Threshold** (0-100%, default: 10%) - Items with playback position at or below this percentage may be reset to unwatched
* **Time Delay** (minimum 1 day, default: 7 days) - Number of days to wait before resetting abandoned items

### Media Types

* **Process Movies** - Enable automatic watch status management for movies
* **Process Episodes** - Enable automatic watch status management for TV episodes

At least one media type must be enabled.

### Options

* **Dry Run Mode** - When enabled, the plugin logs what changes it would make without actually modifying watch status. The scheduled task description will show "[DRY RUN]" when active. Use this to test your configuration before applying changes.

## Usage

1. Configure your desired thresholds and options in the plugin settings
2. **Enable Dry Run Mode** and manually run the "LastFrame Cleanup" scheduled task from Dashboard → Scheduled Tasks
3. Review the logs to verify the plugin would make the changes you expect
4. **Disable Dry Run Mode** and let the task run automatically (default: 3 AM daily) or run it manually

The plugin will process all users and their libraries according to your configuration.

## Notes

* LastFrame does not delete media or modify files - it only adjusts watch state based on playback progress
* All changes are logged at Info level with user, item name, completion percentage, and timestamps
* Configuration includes real-time validation to prevent invalid settings
* The plugin respects Jellyfin's user data and operates independently per user

## Requirements

* Jellyfin Server 10.11.3 or compatible
* .NET 9.0 runtime

## Troubleshooting

**Plugin not appearing after installation**
- Ensure the DLL is in the correct plugins directory
- Restart Jellyfin completely
- Check Jellyfin logs for plugin loading errors

**Changes not being made**
- Verify Dry Run Mode is disabled in plugin settings
- Check that at least one media type is enabled
- Review scheduled task logs for errors or validation warnings
- Ensure completion threshold > abandonment threshold

**Want to test without making changes**
- Enable Dry Run Mode in plugin settings
- Run the scheduled task manually
- Review logs to see what would be changed

## Status

⚠️ **This project is currently in initial development.**

## License

GPLv3

Binary distributions of this plugin are licensed under GPLv3 due to linking against Jellyfin libraries. See [LICENSE](LICENSE) for details.
