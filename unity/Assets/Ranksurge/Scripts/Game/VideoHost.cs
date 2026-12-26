using Ranksurge.Core;

namespace Ranksurge.Game
{
    /// <summary>
    /// The one place that says where the story videos are downloaded from. How the bucket was made and how a video gets into it is in
    /// plans/2026-12-25-story-videos.md. With an empty project or bucket downloads are off. Both IDs are public. Never put a key or password here.
    /// </summary>
    public static class VideoHost
    {
        public static readonly VideoBucket Bucket = new VideoBucket
        {
            project = "eddd6826-e6a5-4756-a654-36d94c8a4828",
            environment = "production",
            bucket = "cbe0f1b3-526a-421d-9fb4-f9d98d8d02d2",
            badge = "latest",
        };
    }
}
