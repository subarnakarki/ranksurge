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
            WeaponPropSetup.Apply();
        }

        /// <summary>
        /// Boss weapon props (plans/2026-12-19-meshy-models-new-art.md): every registered prop has its
        /// source files and a generated prefab, and measures its registered tip numerically, with the
        /// prefab root's unit compensation included (CLAUDE.md rule 7: FBX unit declarations lie, and
        /// Kai's dagger once shipped at about 1 cm). The prop's bone must exist in the boss rig.
        /// </summary>
        [Test]
        public void BossPropsExistAndMeasureTheirRegisteredTips()
        {
            var failures = new System.Collections.Generic.List<string>();
            foreach (var kv in MonsterModels.Props)
            {
                var model = Resources.Load<GameObject>(MonsterModels.ResourcePath(kv.Key));
                if (model == null) { failures.Add(kv.Key + " model prefab missing, its props' bones cannot be checked"); continue; }
                foreach (var p in kv.Value)
                {
                    if (!System.IO.File.Exists(WeaponPropSetup.SourceFbx(p.Name))) { failures.Add(p.Name + " source FBX missing"); continue; }
                    var prefab = Resources.Load<GameObject>(HunterModels.WeaponPropPath(p.Name));
                    if (prefab == null) { failures.Add(p.Name + " prefab not generated"); continue; }
                    if (!model.GetComponentsInChildren<Transform>(true).Any(t => t.name == p.Bone))
                        failures.Add(kv.Key + " has no bone " + p.Bone + " for " + p.Name);
                    var go = Object.Instantiate(prefab);
                    try
                    {
                        var rs = go.GetComponentsInChildren<Renderer>(true);
                        if (rs.Length == 0) { failures.Add(p.Name + " has no renderer"); continue; }
                        var b = rs[0].bounds;
                        foreach (var r in rs) b.Encapsulate(r.bounds);
                        if (b.max.y < p.Tip * 0.85f || b.max.y > p.Tip * 1.15f)
                            failures.Add(p.Name + " tip at " + b.max.y.ToString("0.000") + ", registered " + p.Tip);
                    }
                    finally { Object.DestroyImmediate(go); }
                }
            }
            Assert.IsEmpty(failures, string.Join("; ", failures));
        }

        [Test]
        public void EveryRegisteredMonsterModelLoads()
        {
            Assert.AreEqual(28, MonsterModels.Keys.Count(), "21 regular monsters and 7 bosses");
            foreach (var key in MonsterModels.Keys)
            {
                string path = MonsterModels.ResourcePath(key);
                Assert.IsNotNull(Resources.Load<GameObject>(path), "missing model " + path);
            }
        }

        /// <summary>Every Dead clip must be over (frame 67 of 89) when the dissolve starts, bosses at full speed included.</summary>
        [Test]
        public void DeathsAreOverBeforeTheDissolve()
        {
            foreach (var key in MonsterModels.Keys)
            {
                // The controller comes from its asset: another fixture may have rebuilt it since this prefab was first
                // loaded, and a loaded prefab can go on holding the deleted one. The file on disk must still name it.
                string path = MonsterModelSetup.Dir(key) + "/" + key + "-controller.controller";
                var controller = UnityEditor.AssetDatabase.LoadAssetAtPath<UnityEditor.Animations.AnimatorController>(path);
                Assert.IsNotNull(controller, key + " controller not generated");
                CollectionAssert.Contains(UnityEditor.AssetDatabase.GetDependencies(MonsterModelSetup.Prefab(key), false), path, key + " prefab does not use its controller");
                var death = controller.layers[0].stateMachine.anyStateTransitions.First(t => t.destinationState.name == "Death").destinationState;
                Assert.AreEqual(MonsterModels.DeathSpeed(key), death.speed, key);
                float over = ((AnimationClip)death.motion).length * 67f / 89f / death.speed;
                Assert.LessOrEqual(over, MonsterModels.DeathFall(key) + 0.02f, key + " still dying when the dissolve starts");
            }
        }

        /// <summary>Every attack leaves FollowThrough seconds after its contact (or at 95% of a short clip), so no monster
        /// goes on swinging at nobody through the next fighter's turn; and every body has its reach measured.</summary>
        [Test]
        public void AttacksEndSoonAfterTheirContact()
        {
            foreach (var key in MonsterModels.Keys)
            {
                Assert.IsTrue(MonsterModels.HasReach(key), key + " has no reach (agent-tools/plant_attacks.py prints it)");
                var controller = UnityEditor.AssetDatabase.LoadAssetAtPath<UnityEditor.Animations.AnimatorController>(
                    MonsterModelSetup.Dir(key) + "/" + key + "-controller.controller");
                foreach (var slot in new[] { Core.SkillSlot.Basic, Core.SkillSlot.Skill, Core.SkillSlot.Ultimate })
                {
                    var state = controller.layers[0].stateMachine.states.First(s => s.state.name == HunterModels.State(slot)).state;
                    float length = ((AnimationClip)state.motion).length, contact = MonsterModels.ImpactDelay(key, slot);
                    Assert.Less(contact, length, key + " " + slot + " lands after its clip");
                    foreach (var t in state.transitions)
                        Assert.AreEqual(Mathf.Min(contact + MonsterModels.FollowThrough, 0.95f * length), t.exitTime * length, 0.02f, key + " " + slot);
                }
            }
        }

        [Test]
        public void EveryMonsterHasItsOwnDeathEffects()
        {
            foreach (var key in MonsterModels.Keys) Assert.IsTrue(SkillFx.HasDeathCues(key), key + " has no line in SkillFx.DeathCues");
        }

        [Test]
        public void KeyForPrefersTheBossModelAndFallsBack()
        {
            Assert.AreEqual("boss-demon", MonsterModels.KeyFor("demon", true));
            Assert.AreEqual("demon", MonsterModels.KeyFor("demon", false));
            Assert.AreEqual("boss-ant", MonsterModels.KeyFor("ant", true));
            Assert.AreEqual("hive-soldier", MonsterModels.KeyFor("ant", false), "the regular ant has its own body, not a small boss");
            Assert.AreEqual("boss-wolf", MonsterModels.KeyFor("wolf", true));
            Assert.AreEqual("wolf", MonsterModels.KeyFor("wolf", false));
            Assert.AreEqual("boss-goblin", MonsterModels.KeyFor("goblin", true));
            Assert.AreEqual("goblin", MonsterModels.KeyFor("goblin", false));
            // The per-stage pilot monsters have no boss variants: the regular
            // model serves both lookups (plans/2026-12-21-monster-ch1-pilot.md).
            Assert.AreEqual("stallskulk", MonsterModels.KeyFor("stallskulk", false));
            Assert.AreEqual("stallskulk", MonsterModels.KeyFor("stallskulk", true));
            Assert.AreEqual("lurker", MonsterModels.KeyFor("lurker", false));
            Assert.AreEqual("lurker", MonsterModels.KeyFor("lurker", true));
            Assert.AreEqual("strongbox", MonsterModels.KeyFor("strongbox", false));
            Assert.AreEqual("strongbox", MonsterModels.KeyFor("strongbox", true));
            Assert.AreEqual("dockfang", MonsterModels.KeyFor("dockfang", false));
            Assert.AreEqual("dockfang", MonsterModels.KeyFor("dockfang", true));
            Assert.AreEqual("rivetling", MonsterModels.KeyFor("rivetling", false));
            Assert.AreEqual("rivetling", MonsterModels.KeyFor("rivetling", true));
            Assert.AreEqual("orrery", MonsterModels.KeyFor("orrery", false));
            Assert.AreEqual("orrery", MonsterModels.KeyFor("orrery", true));
            // The hand-rigged monsters (plans/2026-12-22-custom-rigged-monsters.md) have no boss variants either.
            foreach (var id in new[] { "serpent", "anchorback", "broodling", "emberwing", "shardling", "breachmaw", "whelp" })
            {
                Assert.AreEqual(id, MonsterModels.KeyFor(id, false));
                Assert.AreEqual(id, MonsterModels.KeyFor(id, true));
            }
        }

        /// <summary>
        /// Minions look smaller than every boss at battle scale: shorter in their longest direction and less bulky
        /// (Subarna, 2026-12-23; plans/2026-12-23-battle-feel-and-size-build.md). Measured from the real models, the
        /// way MonsterModel3D sizes them, so a new long-bodied minion fails here until it has a MinionScale.
        /// </summary>
        [Test]
        public void MinionsAreSmallerThanEveryBoss()
        {
            var sizes = MonsterModels.Keys.ToDictionary(k => k, k =>
            {
                var go = Object.Instantiate(Resources.Load<GameObject>(MonsterModels.ResourcePath(k)));
                var rs = go.GetComponentsInChildren<Renderer>(true);
                var b = rs[0].bounds;
                foreach (var r in rs) b.Encapsulate(r.bounds);
                Object.DestroyImmediate(go);
                var s = b.size * (MonsterModels.HeightFor(k) / b.size.y);
                // The wolf's tail is 37% of its length (it has no tail bones to measure by). Counting it made the body tiny.
                float body = k == "wolf" ? s.z * 0.63f : s.z;
                return (longest: Mathf.Max(s.x, s.y, body), bulk: Mathf.Pow(s.x * s.y * s.z, 1f / 3f));
            });
            float bossLongest = sizes.Where(p => MonsterModels.IsBossKey(p.Key)).Min(p => p.Value.longest);
            float bossBulk = sizes.Where(p => MonsterModels.IsBossKey(p.Key)).Min(p => p.Value.bulk);
            foreach (var p in sizes.Where(p => !MonsterModels.IsBossKey(p.Key)))
            {
                Assert.Less(p.Value.longest, bossLongest, p.Key + " is as long as a boss");
                Assert.Less(p.Value.bulk, bossBulk, p.Key + " is as bulky as a boss");
            }
        }
    }
}
#endif
