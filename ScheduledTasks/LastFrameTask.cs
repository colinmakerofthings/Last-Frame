using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Jellyfin.Data.Enums;
using MediaBrowser.Controller.Entities;
using MediaBrowser.Controller.Entities.Movies;
using MediaBrowser.Controller.Entities.TV;
using MediaBrowser.Controller.Library;
using MediaBrowser.Model.Entities;
using MediaBrowser.Model.Tasks;
using Microsoft.Extensions.Logging;

namespace Jellyfin.Plugin.LastFrame.ScheduledTasks;

/// <summary>
/// Scheduled task to manage watch status based on playback position.
/// </summary>
public class LastFrameTask : IScheduledTask
{
    private readonly IUserManager _userManager;
    private readonly ILibraryManager _libraryManager;
    private readonly IUserDataManager _userDataManager;
    private readonly ILogger<LastFrameTask> _logger;

    /// <summary>
    /// Initializes a new instance of the <see cref="LastFrameTask"/> class.
    /// </summary>
    /// <param name="userManager">Instance of the <see cref="IUserManager"/> interface.</param>
    /// <param name="libraryManager">Instance of the <see cref="ILibraryManager"/> interface.</param>
    /// <param name="userDataManager">Instance of the <see cref="IUserDataManager"/> interface.</param>
    /// <param name="logger">Instance of the <see cref="ILogger{LastFrameTask}"/> interface.</param>
    public LastFrameTask(
        IUserManager userManager,
        ILibraryManager libraryManager,
        IUserDataManager userDataManager,
        ILogger<LastFrameTask> logger)
    {
        _userManager = userManager;
        _libraryManager = libraryManager;
        _userDataManager = userDataManager;
        _logger = logger;
    }

    /// <inheritdoc />
    public string Name => "LastFrame Cleanup";

    /// <inheritdoc />
    public string Key => "LastFrameCleanup";

    /// <inheritdoc />
    public string Description
    {
        get
        {
            var config = Plugin.Instance?.Configuration;
            var prefix = config?.DryRunMode == true ? "[DRY RUN] " : string.Empty;
            return $"{prefix}Automatically manages watch status by marking completed items as watched and resetting abandoned items to unwatched.";
        }
    }

    /// <inheritdoc />
    public string Category => "Library";

    /// <inheritdoc />
    public IEnumerable<TaskTriggerInfo> GetDefaultTriggers()
    {
        return Array.Empty<TaskTriggerInfo>();
    }

    /// <inheritdoc />
    public async Task ExecuteAsync(IProgress<double> progress, CancellationToken cancellationToken)
    {
        var config = Plugin.Instance?.Configuration;
        if (config == null)
        {
            _logger.LogError("Plugin configuration is not available");
            return;
        }

        if (!config.IsValid(out var errorMessage))
        {
            _logger.LogWarning("Invalid plugin configuration: {ErrorMessage}", errorMessage);
            return;
        }

        var dryRun = config.DryRunMode;
        _logger.LogInformation("Starting LastFrame cleanup task (Dry Run: {DryRun})", dryRun);

        var users = _userManager.Users.ToList();
        var totalUsers = users.Count;
        var processedUsers = 0;
        var totalMarkedWatched = 0;
        var totalResetUnwatched = 0;

        foreach (var user in users)
        {
            if (cancellationToken.IsCancellationRequested)
            {
                break;
            }

            var (markedWatched, resetUnwatched) = await ProcessUserInternalAsync(user, config, dryRun, cancellationToken).ConfigureAwait(false);
            totalMarkedWatched += markedWatched;
            totalResetUnwatched += resetUnwatched;

            processedUsers++;
            progress.Report((double)processedUsers / totalUsers * 100);
        }

        var action = dryRun ? "would have" : string.Empty;
        _logger.LogInformation(
            "LastFrame cleanup task completed. {Action} Marked {MarkedWatched} items as watched and reset {ResetUnwatched} items to unwatched",
            dryRun ? "Would have" : string.Empty,
            totalMarkedWatched,
            totalResetUnwatched);
    }

    private async Task<(int markedWatched, int resetUnwatched)> ProcessUserInternalAsync(
        dynamic user,
        Configuration.PluginConfiguration config,
        bool dryRun,
        CancellationToken cancellationToken)
    {
        await Task.CompletedTask; // Suppress async warning
        var markedWatched = 0;
        var resetUnwatched = 0;

        if (user == null)
        {
            return (0, 0);
        }

        // Get user as entity for query
        var userEntity = _userManager.GetUserById(user.Id);
        if (userEntity == null)
        {
            return (0, 0);
        }

        var query = new InternalItemsQuery(userEntity)
        {
            IsVirtualItem = false,
            IncludeItemTypes = GetMediaTypes(config),
            Recursive = true
        };

        var items = _libraryManager.GetItemList(query);

        foreach (var item in items)
        {
            if (cancellationToken.IsCancellationRequested)
            {
                break;
            }

            var userData = _userDataManager.GetUserData(userEntity, item);
            
            // Skip items with no runtime or no playback position
            if (item.RunTimeTicks == null || item.RunTimeTicks <= 0)
            {
                continue;
            }

            var runtimeTicks = item.RunTimeTicks.Value;
            var playbackPositionTicks = userData.PlaybackPositionTicks;
            var completionPercentage = (double)playbackPositionTicks / runtimeTicks * 100;

            // Mark as watched if completion threshold is met and not already marked
            if (completionPercentage >= config.CompletionThreshold && !userData.Played)
            {
                if (dryRun)
                {
                    _logger.LogInformation(
                        "[DRY RUN] Would mark as watched: User={User}, Item={Item}, Completion={Completion:F1}%",
                        (string)user.Username,
                        item.Name,
                        completionPercentage);
                }
                else
                {
                    userData.Played = true;
                    userData.PlaybackPositionTicks = 0;
                    userData.LastPlayedDate = DateTime.UtcNow;
                    _userDataManager.SaveUserData(userEntity, item, userData, UserDataSaveReason.TogglePlayed, CancellationToken.None);
                    
                    _logger.LogInformation(
                        "Marked as watched: User={User}, Item={Item}, Completion={Completion:F1}%",
                        (string)user.Username,
                        item.Name,
                        completionPercentage);
                }

                markedWatched++;
            }
            // Reset to unwatched if abandonment criteria are met
            else if (userData.Played &&
                     completionPercentage <= config.AbandonmentThreshold &&
                     userData.LastPlayedDate.HasValue &&
                     (DateTime.UtcNow - userData.LastPlayedDate.Value).TotalDays >= config.TimeDelayDays)
            {
                if (dryRun)
                {
                    _logger.LogInformation(
                        "[DRY RUN] Would reset to unwatched: User={User}, Item={Item}, Completion={Completion:F1}%, LastPlayed={LastPlayed:yyyy-MM-dd}",
                        (string)user.Username,
                        (string)item.Name,
                        (double)completionPercentage,
                        (DateTime)userData.LastPlayedDate!.Value);
                }
                else
                {
                    userData.Played = false;
                    userData.PlaybackPositionTicks = 0;
                    _userDataManager.SaveUserData(userEntity, item, userData, UserDataSaveReason.TogglePlayed, CancellationToken.None);
                    
                    _logger.LogInformation(
                        "Reset to unwatched: User={User}, Item={Item}, Completion={Completion:F1}%, LastPlayed={LastPlayed:yyyy-MM-dd}",
                        (string)user.Username,
                        (string)item.Name,
                        (double)completionPercentage,
                        (DateTime)userData.LastPlayedDate!.Value);
                }

                resetUnwatched++;
            }
        }

        return (markedWatched, resetUnwatched);
    }

    private static BaseItemKind[] GetMediaTypes(Configuration.PluginConfiguration config)
    {
        var types = new List<BaseItemKind>();

        if (config.ProcessMovies)
        {
            types.Add(BaseItemKind.Movie);
        }

        if (config.ProcessEpisodes)
        {
            types.Add(BaseItemKind.Episode);
        }

        return types.ToArray();
    }
}
