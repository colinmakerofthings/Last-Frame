# Last-Frame

Automatic cleanup of Jellyfin watch progress.

LastFrame is a Jellyfin plugin that automatically cleans up watch progress.

If something is almost finished, it gets marked as watched.
If something was barely started and then abandoned, it gets reset to unwatched.

## Features

* Mark items as watched when playback passes a configurable percentage (e.g. 98%)
* Reset items to unwatched if only a small portion was watched and enough time has passed
* Runs automatically as a scheduled background task
* Fully configurable via the Jellyfin admin dashboard
* Works per user and respects existing watch history

## Installation

1. Install the plugin from the Jellyfin plugin catalog (once available)
1. Restart Jellyfin
1. Configure settings under Dashboard → Plugins → LastFrame

## Configuration

You can configure:

* Completion threshold (percentage watched)
* Abandonment threshold (percentage watched)
* Time delay before resetting abandoned items
* Media types to include (movies, episodes)

## Notes

LastFrame does not delete media or modify files.

It only adjusts watch state based on playback progress.

## License

MIT
