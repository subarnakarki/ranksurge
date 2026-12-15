namespace Ranksurge.Core
{
    /// <summary>
    /// Feature flags: switch a whole feature off for a release without deleting its code.
    /// Flip a value here to turn a feature back on (plans/2026-12-15-skins-off-for-mvp.md).
    /// </summary>
    public static class Features
    {
        /// <summary>
        /// Skins: the Wardrobe, skin previews, buying skins and wearing them. Off for the MVP. Saves keep any
        /// skin bought or worn, so turning this back on restores them as they were.
        /// </summary>
        public static bool Skins = false;
    }
}
