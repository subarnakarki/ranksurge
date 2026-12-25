using Ranksurge.Core;

namespace Ranksurge.Game
{
    /// <summary>
    /// The one place that says where the story videos are downloaded from. Fill in project and bucket once the bucket exists; how is in
    /// plans/2026-12-25-story-videos.md. Until then downloads are off. Both IDs are public. Never put a key or password here.
    /// </summary>
    public static class VideoHost
    {
        public static readonly VideoBucket Bucket = new VideoBucket
        {
            project = "",
            environment = "production",
            bucket = "",
            badge = "latest",
        };
    }
}
