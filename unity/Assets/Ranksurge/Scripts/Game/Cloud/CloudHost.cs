namespace Ranksurge.Game
{
    /// <summary>
    /// Which part of the Unity Cloud project players' saves go to. The project itself is cloudProjectId in ProjectSettings.
    /// Every build uses "beta" until the store build gets "production" (plans/2026-12-26-cloud-saves.md, PR 4), so testers
    /// never mix with players. The IDs are public. Never put a key or password here.
    /// </summary>
    public static class CloudHost
    {
        public const string Environment = "beta";
    }
}
