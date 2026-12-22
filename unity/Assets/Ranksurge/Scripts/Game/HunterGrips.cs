using System.Collections.Generic;
using UnityEngine;

namespace Ranksurge.Game
{
    /// <summary>
    /// Where each hunter's weapon sits in the hand: the handle across the palm, not hung from the wrist
    /// along the fingers. Measured on every rig by tools/models/author_clips.py, whose clips aim the
    /// weapon with the same numbers. Regenerate with "author_clips.py --grips-cs"; do not edit by hand.
    /// </summary>
    public static class HunterGrips
    {
        public readonly struct Grip
        {
            public readonly bool Left;
            /// <summary>In the hand bone's axes; prop units (1 = a 3.3-unit hunter).</summary>
            public readonly Vector3 Pos;
            public readonly Quaternion Rot;
            /// <summary>The way the weapon points, for the swing trail.</summary>
            public readonly Vector3 Point;
            /// <summary>A right-hand prop worn on the left hand.</summary>
            public readonly bool Mirror;
            public Grip(bool left, Vector3 pos, Quaternion rot, Vector3 point, bool mirror = false) { Left = left; Pos = pos; Rot = rot; Point = point; Mirror = mirror; }
        }

        /// <summary>The grip for a model's hand, or false for gear placed by its own case (gauntlets, drones, board).</summary>
        public static bool TryGet(string model, bool left, out Grip grip)
        {
            grip = default;
            if (model == null || !Table.TryGetValue(model, out var row)) return false;
            foreach (var g in row)
                if (g.Left == left) { grip = g; return true; }
            return false;
        }

        static readonly Dictionary<string, Grip[]> Table = new Dictionary<string, Grip[]>
        {
            ["amara"] = new[] { new Grip(true, new Vector3(-0.0349f, 0.1785f, -0.1579f), new Quaternion(0.5931f, -0.5931f, -0.3850f, 0.3850f), new Vector3(-0.4072f, 0.0000f, 0.9133f)) },
            ["anton"] = new[] { new Grip(false, new Vector3(-0.0515f, 0.0781f, -0.1295f), new Quaternion(0.2189f, -0.3643f, -0.4662f, 0.7759f), new Vector3(0.5640f, 0.4695f, 0.6793f)) },
            ["aya"] = new[] { new Grip(false, new Vector3(-0.0086f, -0.0599f, -0.2250f), new Quaternion(0.2230f, -0.5384f, -0.3110f, 0.7508f), new Vector3(0.2268f, 0.7071f, 0.6697f)) },
            ["brigid"] = new[] { new Grip(false, new Vector3(-0.1749f, 0.4785f, -0.4172f), new Quaternion(0.6080f, 0.6080f, 0.3610f, 0.3610f), new Vector3(-0.0000f, 1.0000f, -0.0000f)) },
            ["brix"] = new[] { new Grip(false, new Vector3(0.0151f, 0.1342f, -0.0509f), new Quaternion(0.2026f, -0.3371f, -0.4735f, 0.7881f), new Vector3(0.6098f, 0.4695f, 0.6386f)), new Grip(true, new Vector3(-0.0163f, 0.1342f, -0.0508f), new Quaternion(0.4715f, -0.7847f, -0.2073f, 0.3449f), new Vector3(-0.5970f, 0.4695f, 0.6506f)) },
            ["calla"] = new[] { new Grip(false, new Vector3(0.0336f, 0.1079f, -0.0424f), new Quaternion(0.1747f, -0.5540f, -0.2448f, 0.7763f), new Vector3(0.1865f, 0.8192f, 0.5424f)) },
            ["coralie"] = new[] { new Grip(true, new Vector3(0.1408f, -0.1415f, -0.3345f), new Quaternion(-0.1838f, 0.6828f, 0.6828f, 0.1838f), new Vector3(-0.5020f, 0.0000f, 0.8649f)) },
            ["corvin"] = new[] { new Grip(false, new Vector3(-0.0080f, 0.0140f, -0.1278f), new Quaternion(0.1940f, -0.5054f, -0.3013f, 0.7849f), new Vector3(0.2769f, 0.7431f, 0.6092f)) },
            ["dex"] = new[] { new Grip(false, new Vector3(0.0991f, 0.2925f, 0.0694f), new Quaternion(0.1811f, -0.4717f, -0.3093f, 0.8057f), new Vector3(0.3275f, 0.7431f, 0.5835f)) },
            ["diego"] = new[] { new Grip(false, new Vector3(-0.0389f, 0.1386f, -0.0380f), new Quaternion(-0.0618f, 0.1029f, -0.5113f, 0.8510f), new Vector3(0.8575f, 0.4695f, -0.2104f)), new Grip(true, new Vector3(0.0197f, 0.1386f, -0.0507f), new Quaternion(0.5128f, -0.8535f, -0.0478f, 0.0796f), new Vector3(-0.8677f, 0.4695f, 0.1632f)) },
            ["doha"] = new[] { new Grip(true, new Vector3(0.1294f, 0.0200f, 0.0127f), new Quaternion(0.5133f, 0.0000f, 0.8582f, 0.0000f), new Vector3(0.8810f, 0.0000f, 0.4731f)) },
            ["eira"] = new[] { new Grip(false, new Vector3(0.1025f, 0.2298f, 0.0935f), new Quaternion(0.1966f, -0.4747f, -0.3283f, 0.7926f), new Vector3(0.3337f, 0.7071f, 0.6234f)) },
            ["estelle"] = new[] { new Grip(false, new Vector3(-0.1968f, -0.2757f, -0.3792f), new Quaternion(0.1794f, -0.4332f, -0.3380f, 0.8160f), new Vector3(0.3962f, 0.7071f, 0.5857f)) },
            ["haru"] = new[] { new Grip(false, new Vector3(0.0287f, 0.1339f, -0.0468f), new Quaternion(0.2576f, -0.4287f, -0.4460f, 0.7423f), new Vector3(0.4413f, 0.4695f, 0.7648f)) },
            ["isolde"] = new[] { new Grip(false, new Vector3(-0.2367f, -0.2368f, -0.3992f), new Quaternion(0.1791f, -0.4323f, -0.3382f, 0.8165f), new Vector3(0.3975f, 0.7071f, 0.5848f)) },
            ["jax"] = new[] { new Grip(false, new Vector3(-0.1463f, -0.0161f, -0.3382f), new Quaternion(0.2852f, -0.4073f, -0.4977f, 0.7107f), new Vector3(0.4751f, 0.3420f, 0.8107f)) },
            ["jola"] = new[] { new Grip(false, new Vector3(-0.0000f, 0.1900f, -0.0000f), new Quaternion(0.4124f, -0.0000f, -0.9110f, 0.0001f), new Vector3(-0.0000f, 1.0000f, -0.0000f)), new Grip(true, new Vector3(-0.0000f, 0.1900f, 0.0000f), new Quaternion(0.4397f, -0.0000f, 0.8981f, 0.0000f), new Vector3(-0.0000f, 1.0000f, 0.0000f), true) },
            ["kai-a"] = new[] { new Grip(false, new Vector3(0.0276f, 0.1234f, -0.0424f), new Quaternion(0.2460f, -0.4095f, -0.4525f, 0.7530f), new Vector3(0.4799f, 0.4695f, 0.7411f)) },
            ["kai-b"] = new[] { new Grip(false, new Vector3(0.0366f, 0.0996f, -0.0293f), new Quaternion(0.2620f, -0.4360f, -0.4434f, 0.7380f), new Vector3(0.4261f, 0.4695f, 0.7733f)) },
            ["kai-c"] = new[] { new Grip(false, new Vector3(0.0208f, 0.1360f, -0.0462f), new Quaternion(0.2454f, -0.4084f, -0.4528f, 0.7536f), new Vector3(0.4821f, 0.4695f, 0.7397f)) },
            ["kai-d"] = new[] { new Grip(false, new Vector3(0.0229f, 0.1285f, -0.0464f), new Quaternion(0.2299f, -0.3826f, -0.4609f, 0.7670f), new Vector3(0.5311f, 0.4695f, 0.7054f)) },
            ["kai-e"] = new[] { new Grip(false, new Vector3(0.0252f, 0.1378f, -0.0479f), new Quaternion(0.2546f, -0.4237f, -0.4477f, 0.7451f), new Vector3(0.4515f, 0.4695f, 0.7588f)) },
            ["kai-s"] = new[] { new Grip(false, new Vector3(0.0477f, 0.0949f, -0.0157f), new Quaternion(0.3243f, -0.5397f, -0.4001f, 0.6659f), new Vector3(0.1829f, 0.4695f, 0.8638f)) },
            ["kiri"] = new[] { new Grip(false, new Vector3(0.0327f, 0.1377f, -0.0343f), new Quaternion(0.2460f, -0.4726f, -0.3907f, 0.7506f), new Vector3(0.3540f, 0.5736f, 0.7387f)) },
            ["kofi"] = new[] { new Grip(false, new Vector3(-0.1825f, -0.2076f, -0.3036f), new Quaternion(0.1654f, -0.3993f, -0.3451f, 0.8331f), new Vector3(0.4429f, 0.7071f, 0.5512f)) },
            ["lio"] = new[] { new Grip(true, new Vector3(-0.0349f, 0.1485f, -0.0302f), new Quaternion(-0.6626f, 0.6626f, -0.2469f, 0.2469f), new Vector3(-0.6544f, -0.0000f, 0.7561f)) },
            ["liv"] = new[] { new Grip(false, new Vector3(-0.4416f, -0.1422f, -0.6669f), new Quaternion(0.2579f, -0.3683f, -0.5123f, 0.7317f), new Vector3(0.5597f, 0.3420f, 0.7548f)) },
            ["malik"] = new[] { new Grip(false, new Vector3(-0.2534f, -0.0610f, -0.3107f), new Quaternion(0.4772f, 0.7941f, 0.1938f, 0.3226f), new Vector3(0.6328f, 0.4695f, 0.6157f)) },
            ["mina"] = new[] { new Grip(false, new Vector3(0.0457f, 0.0186f, -0.0089f), new Quaternion(0.3922f, -0.5601f, -0.4186f, 0.5978f), new Vector3(0.0612f, 0.3420f, 0.9377f)) },
            ["mirelle"] = new[] { new Grip(false, new Vector3(-0.0037f, 0.1801f, -0.1153f), new Quaternion(0.2836f, -0.4720f, -0.4299f, 0.7155f), new Vector3(0.3474f, 0.4695f, 0.8117f)) },
            ["nadia"] = new[] { new Grip(false, new Vector3(-0.0595f, -0.2058f, -0.2376f), new Quaternion(0.4708f, 0.6723f, 0.3277f, 0.4679f), new Vector3(0.3264f, 0.3420f, 0.8812f)) },
            ["nikolai"] = new[] { new Grip(false, new Vector3(-0.3456f, -0.0894f, -0.5623f), new Quaternion(0.2619f, -0.3740f, -0.5103f, 0.7288f), new Vector3(0.5479f, 0.3420f, 0.7635f)) },
            ["noelle"] = new[] { new Grip(false, new Vector3(-0.0860f, 0.0003f, -0.1887f), new Quaternion(0.4554f, 0.7580f, 0.2405f, 0.4002f), new Vector3(0.4979f, 0.4695f, 0.7292f)), new Grip(true, new Vector3(0.0646f, 0.0003f, -0.2021f), new Quaternion(0.2445f, 0.4070f, 0.4533f, 0.7544f), new Vector3(-0.4848f, 0.4695f, 0.7379f)) },
            ["odette"] = new[] { new Grip(false, new Vector3(0.0979f, -0.0980f, 0.1811f), new Quaternion(-0.1038f, 0.7888f, -0.0791f, 0.6006f), new Vector3(0.2569f, 0.2588f, 0.9311f)), new Grip(true, new Vector3(-0.1093f, -0.0980f, 0.1745f), new Quaternion(-0.0757f, 0.5750f, -0.1063f, 0.8077f), new Vector3(-0.3162f, 0.2588f, 0.9127f)) },
            ["oren"] = new[] { new Grip(false, new Vector3(-0.1162f, -0.1200f, 0.1100f), new Quaternion(0.3954f, -0.0000f, -0.9185f, 0.0000f), new Vector3(-0.7263f, -0.0000f, 0.6874f)) },
            ["pip"] = new[] { new Grip(false, new Vector3(0.0482f, 0.1323f, -0.0201f), new Quaternion(0.3841f, -0.6393f, -0.3431f, 0.5710f), new Vector3(-0.0994f, 0.4695f, 0.8773f)) },
            ["rin"] = new[] { new Grip(false, new Vector3(0.0239f, 0.1377f, -0.0486f), new Quaternion(0.2485f, -0.4135f, -0.4511f, 0.7508f), new Vector3(0.4720f, 0.4695f, 0.7462f)), new Grip(true, new Vector3(-0.0003f, 0.1377f, -0.0541f), new Quaternion(0.4953f, -0.8244f, -0.1411f, 0.2348f), new Vector3(-0.7504f, 0.4695f, 0.4653f)) },
            ["rowan"] = new[] { new Grip(false, new Vector3(-0.2155f, -0.0642f, -0.3362f), new Quaternion(0.2201f, -0.3664f, -0.4656f, 0.7749f), new Vector3(0.5603f, 0.4695f, 0.6824f)) },
            ["tamsin"] = new[] { new Grip(false, new Vector3(0.2513f, 0.1485f, 0.2619f), new Quaternion(0.2215f, -0.6715f, 0.6715f, 0.2215f), new Vector3(0.0000f, 1.0000f, 0.0000f)) },
            ["tavita"] = new[] { new Grip(false, new Vector3(-0.0295f, 0.0772f, -0.1371f), new Quaternion(0.2499f, -0.4160f, -0.4503f, 0.7495f), new Vector3(0.4671f, 0.4695f, 0.7493f)) },
            ["wren"] = new[] { new Grip(false, new Vector3(-0.0544f, 0.1368f, -0.1497f), new Quaternion(0.2303f, -0.3833f, -0.4607f, 0.7667f), new Vector3(0.5299f, 0.4695f, 0.7063f)), new Grip(true, new Vector3(0.0546f, 0.1368f, -0.1495f), new Quaternion(0.4607f, -0.7667f, -0.2303f, 0.3833f), new Vector3(-0.5299f, 0.4695f, 0.7063f)) },
            ["yuna"] = new[] { new Grip(false, new Vector3(-0.0129f, 0.1068f, -0.1018f), new Quaternion(0.4561f, 0.7591f, 0.2392f, 0.3981f), new Vector3(0.5021f, 0.4695f, 0.7263f)) },
        };
    }
}
