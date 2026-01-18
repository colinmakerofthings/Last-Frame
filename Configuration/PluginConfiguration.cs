using MediaBrowser.Model.Plugins;

namespace Jellyfin.Plugin.LastFrame.Configuration;

/// <summary>
/// Plugin configuration for LastFrame.
/// </summary>
public class PluginConfiguration : BasePluginConfiguration
{
    /// <summary>
    /// Initializes a new instance of the <see cref="PluginConfiguration"/> class.
    /// </summary>
    public PluginConfiguration()
    {
        CompletionThreshold = 98;
        AbandonmentThreshold = 10;
        TimeDelayDays = 7;
        ProcessMovies = true;
        ProcessEpisodes = true;
        DryRunMode = false;
    }

    /// <summary>
    /// Gets or sets the completion threshold percentage (0-100).
    /// Items with playback position >= this threshold will be marked as watched.
    /// </summary>
    public int CompletionThreshold { get; set; }

    /// <summary>
    /// Gets or sets the abandonment threshold percentage (0-100).
    /// Items with playback position at or below this threshold may be reset to unwatched.
    /// </summary>
    public int AbandonmentThreshold { get; set; }

    /// <summary>
    /// Gets or sets the time delay in days before resetting abandoned items.
    /// Must be at least 1.
    /// </summary>
    public int TimeDelayDays { get; set; }

    /// <summary>
    /// Gets or sets a value indicating whether to process movies.
    /// </summary>
    public bool ProcessMovies { get; set; }

    /// <summary>
    /// Gets or sets a value indicating whether to process episodes.
    /// </summary>
    public bool ProcessEpisodes { get; set; }

    /// <summary>
    /// Gets or sets a value indicating whether dry run mode is enabled.
    /// When enabled, no changes are made - only logs what would be changed.
    /// </summary>
    public bool DryRunMode { get; set; }

    /// <summary>
    /// Validates the configuration.
    /// </summary>
    /// <returns>True if configuration is valid, false otherwise.</returns>
    public bool IsValid(out string? errorMessage)
    {
        if (CompletionThreshold < 0 || CompletionThreshold > 100)
        {
            errorMessage = "Completion threshold must be between 0 and 100.";
            return false;
        }

        if (AbandonmentThreshold < 0 || AbandonmentThreshold > 100)
        {
            errorMessage = "Abandonment threshold must be between 0 and 100.";
            return false;
        }

        if (CompletionThreshold <= AbandonmentThreshold)
        {
            errorMessage = "Completion threshold must be greater than abandonment threshold.";
            return false;
        }

        if (TimeDelayDays < 1)
        {
            errorMessage = "Time delay must be at least 1 day.";
            return false;
        }

        if (!ProcessMovies && !ProcessEpisodes)
        {
            errorMessage = "At least one media type (Movies or Episodes) must be enabled.";
            return false;
        }

        errorMessage = null;
        return true;
    }
}
