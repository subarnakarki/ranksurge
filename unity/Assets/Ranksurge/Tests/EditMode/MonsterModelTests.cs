// Needs the Unity engine and editor (Resources, model importers), so the plain dotnet test run skips it.
#if UNITY_5_3_OR_NEWER
using System.Linq;
using NUnit.Framework;
using Ranksurge.EditorTools;
using Ranksurge.Game;
using UnityEngine;

namespace Ranksurge.Tests
{
    public class MonsterModelTests
    {
        [OneTimeSetUp]
        public void BuildGeneratedAssets()
        {
            // The repo carries the FBX files and textures; controllers and prefabs are generated.
            MonsterModelSetup.Apply();
        }

        [Test]
        public void EveryRegisteredMonsterModelLoads()
        {
            Assert.AreEqual(14, MonsterModels.Keys.Count(), "7 regular monsters and 7 bosses");
            foreach (var key in MonsterModels.Keys)
            {
                string path = MonsterModels.ResourcePath(key);
                Assert.IsNotNull(Resources.Load<GameObject>(path), "missing model " + path);
            }
        }

        [Test]
        public void KeyForPrefersTheBossModelAndFallsBack()
        {
            Assert.AreEqual("boss-demon", MonsterModels.KeyFor("demon", true));
            Assert.AreEqual("demon", MonsterModels.KeyFor("demon", false));
            Assert.AreEqual("boss-ant", MonsterModels.KeyFor("ant", true));
            Assert.AreEqual("boss-ant", MonsterModels.KeyFor("ant", false), "the regular ant uses the boss-ant model (Meshy refuses to rig the quadruped)");
            Assert.AreEqual("boss-wolf", MonsterModels.KeyFor("wolf", true));
            Assert.AreEqual("wolf", MonsterModels.KeyFor("wolf", false));
            Assert.AreEqual("boss-goblin", MonsterModels.KeyFor("goblin", true));
            Assert.AreEqual("goblin", MonsterModels.KeyFor("goblin", false));
        }
    }
}
#endif
