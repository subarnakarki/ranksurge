// Needs the Unity engine (Resources), so the plain dotnet test run skips it.
#if UNITY_5_3_OR_NEWER
using NUnit.Framework;
namespace Ranksurge.Tests
{
    public class ItemIconTests
    {
        [Test]
        public void EveryGearTypeHasAnIcon()
        {
            string[] bases =
            {
                "dagger", "longsword", "katana", "war-lance", "rune-staff", "gauntlets", "storm-bow", "chain-blade",
                "hunter-coat", "breach-plate", "shade-cloak", "raid-vest", "mana-ring", "rift-amulet", "echo-earring", "guild-sigil",
            };
            foreach (var b in bases)
                Assert.IsNotNull(UnityEngine.Resources.Load<UnityEngine.Texture2D>("Art/Items/" + b), "missing icon " + b);
        }
    }
}
#endif
