import os
ROOT=os.path.join(os.path.dirname(os.path.abspath(__file__)),'../..')
import subprocess,sys
T=ROOT+'/tools/models/author_clips.py'
rows=subprocess.run([sys.executable,T,'--grips-cs'],capture_output=True,text=True,check=True).stdout
open(ROOT+'/unity/Assets/Ranksurge/Scripts/Game/HunterGrips.cs','w').write('''using System.Collections.Generic;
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
'''+rows+'''        };
    }
}
''')
