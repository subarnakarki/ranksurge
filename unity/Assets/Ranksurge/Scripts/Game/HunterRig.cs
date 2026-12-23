using UnityEngine;

namespace Ranksurge.Game
{
    /// <summary>
    /// Sits on each rig model's generated prefab (Resources/Models/Hunters/{model}) and points at
    /// the model's textures and Animator controller, which live outside Resources in
    /// Assets/Ranksurge/Models/Hunters/{model}/. Filled in by the editor setup
    /// (Ranksurge.EditorTools.HunterModelSetup); see <see cref="HunterModels"/>.
    /// </summary>
    public sealed class HunterRig : MonoBehaviour
    {
        public string model;
        public Texture2D baseMap;
        public Texture2D normalMap;
        public Texture2D metallicSmoothness;
        /// <summary>Sharp painted face laid over the base colour by the model's second UV set, or null (tools/models/face_map.py).</summary>
        public Texture2D faceMap;
        /// <summary>A weapon in the mesh: its registered tip in the weapon bone's own space, worked out from the bind pose
        /// when the prefab is generated (the pose the tip was measured in). Zero when the hunter holds a prop.</summary>
        public Vector3 weaponTip;
        public RuntimeAnimatorController controller;
    }
}
