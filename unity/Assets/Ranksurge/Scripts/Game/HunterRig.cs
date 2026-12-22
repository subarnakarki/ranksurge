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
        public RuntimeAnimatorController controller;
    }
}
