namespace Ranksurge.Core
{
    /// <summary>
    /// The version players see (title, Settings, store). The one place it is set: ProjectSetup writes it into every build and
    /// agent-tools/check_android_build.py checks the finished file against it.
    /// </summary>
    public static class GameVersion
    {
        public const string Name = "0.2.0";
    }
}
