using System.IO;
using NUnit.Framework;
using Ranksurge.Core;

namespace Ranksurge.Tests
{
    /// <summary>
    /// The baked Lantern Plaza mesh (plans/2026-12-17-lantern-plaza-3d.md) reads cleanly, stays inside
    /// the phone budget and sits where the home camera and the team expect it.
    /// </summary>
    public class PlazaMeshTests
    {
        static string Find(string rel)
        {
            foreach (var start in new[] { TestContext.CurrentContext.TestDirectory, Directory.GetCurrentDirectory() })
                for (var d = new DirectoryInfo(start); d != null; d = d.Parent)
                {
                    foreach (var root in new[] { d.FullName, Path.Combine(d.FullName, "unity") })
                    {
                        var p = Path.Combine(root, rel);
                        if (File.Exists(p)) return p;
                    }
                }
            return null;
        }

        static PlazaMesh Load()
        {
            var path = Find("Assets/Resources/Models/Hometown/plaza.bytes");
            Assert.IsNotNull(path, "plaza.bytes not found under Assets/Resources/Models/Hometown");
            return PlazaMesh.Read(File.ReadAllBytes(path));
        }

        [Test]
        public void ReadsWithinThePhoneBudget()
        {
            var m = Load();
            Assert.Greater(m.Parts.Count, 0);
            Assert.Greater(m.TriangleCount, 20000, "the square looks empty");
            Assert.Less(m.TriangleCount, 200000, "over the phone budget for the home square");
        }

        [Test]
        public void EveryPartHasItsAtlasAndData()
        {
            foreach (var p in Load().Parts)
            {
                Assert.That(p.atlas, Is.InRange(0, 2), p.name);
                Assert.AreEqual(p.VertexCount * 2, p.uvs.Length, p.name);
                if (p.ground) Assert.AreEqual(p.positions.Length, p.normals.Length, p.name);
                else Assert.IsNull(p.normals, p.name);
                foreach (var f in p.uvs) Assert.That(f, Is.InRange(-0.01f, 1.01f), p.name + " UV outside its atlas");
            }
        }

        [Test]
        public void SitsAroundTheTeam()
        {
            float minY = float.MaxValue, maxX = 0, minZ = float.MaxValue, maxZ = float.MinValue;
            bool groundUnderTeam = false;
            foreach (var p in Load().Parts)
                for (int i = 0; i < p.VertexCount; i++)
                {
                    float x = p.positions[i * 3], y = p.positions[i * 3 + 1], z = p.positions[i * 3 + 2];
                    minY = System.Math.Min(minY, y); maxX = System.Math.Max(maxX, System.Math.Abs(x));
                    minZ = System.Math.Min(minZ, z); maxZ = System.Math.Max(maxZ, z);
                    if (p.ground && System.Math.Abs(y) < 0.05f && System.Math.Abs(x) < 3 && System.Math.Abs(z - 7.2f) < 3) groundUnderTeam = true;
                }
            // The team stands at (0, 0, 7.2) (HometownLayout.TeamCenter): the cobbles are under them at y 0,
            // and the square stays inside the bounds the bake was cut to.
            Assert.IsTrue(groundUnderTeam, "no cobbles under the team");
            Assert.That(minY, Is.GreaterThan(-6f));
            Assert.That(maxX, Is.LessThan(70f));
            Assert.That(minZ, Is.GreaterThan(-45f));
            Assert.That(maxZ, Is.LessThan(75f));
        }
    }
}
