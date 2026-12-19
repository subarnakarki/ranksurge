// Needs the Unity engine (Texture2D), so the plain dotnet test run skips it.
#if UNITY_5_3_OR_NEWER
using System.Reflection;
using NUnit.Framework;
using Ranksurge.Game;
using UnityEngine;

namespace Ranksurge.Tests
{
    /// <summary>
    /// Round card portraits cut from the one source portrait at runtime
    /// (plans/2026-12-18-fullbody-portraits-one-image.md).
    /// </summary>
    public class PortraitRoundTests
    {
        static Texture2D Build(Texture2D src, string framingKey)
        {
            var m = typeof(Art).GetMethod("BuildRound", BindingFlags.NonPublic | BindingFlags.Static, null,
                new[] { typeof(Texture2D), typeof(string) }, null);
            Assert.IsNotNull(m, "Art.BuildRound(Texture2D, string) not found");
            return (Texture2D)m.Invoke(null, new object[] { src, framingKey });
        }

        /// <summary>
        /// Texture rows run bottom-up while the crop is measured top-down. The first version wrote the
        /// circle's top row into the texture's bottom row, so every round showed upside down.
        /// </summary>
        [Test]
        public void RoundIsNotUpsideDown()
        {
            // A portrait whose top 30% is red and the rest blue.
            const int W = 200, H = 400;
            var src = new Texture2D(W, H, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
            var px = new Color32[W * H];
            for (int y = 0; y < H; y++) for (int x = 0; x < W; x++)
                px[y * W + x] = H - 1 - y < H * 0.3f ? new Color32(255, 0, 0, 255) : new Color32(0, 0, 255, 255);
            src.SetPixels32(px);
            src.Apply();

            // No framing entry, so the default face box applies: the circle covers about 7% to 55% of the
            // portrait's height, counted from the top.
            var round = Build(src, "no-such-hunter");
            try
            {
                int s = round.width;
                var upper = round.GetPixel(s / 2, (int)(s * 0.85f));
                var lower = round.GetPixel(s / 2, (int)(s * 0.15f));
                Assert.Greater(upper.r, 0.9f, "the upper part of the round should come from the top of the portrait");
                Assert.Less(upper.b, 0.1f, "the upper part of the round should come from the top of the portrait");
                Assert.Greater(lower.b, 0.9f, "the lower part of the round should come from lower in the portrait");
                Assert.Less(lower.r, 0.1f, "the lower part of the round should come from lower in the portrait");
            }
            finally
            {
                Object.DestroyImmediate(round);
                Object.DestroyImmediate(src);
            }
        }
    }
}
#endif
