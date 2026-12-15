using UnityEngine;

namespace Ranksurge.Game
{
    /// <summary>
    /// Sits on each monster model's generated prefab (Resources/Models/Monsters/{key}) and
    /// points at the model's textures and Animator controller, which live outside Resources
    /// in Assets/Ranksurge/Models/Monsters/{key}/. Filled in by the editor setup
    /// (Ranksurge.EditorTools.MonsterModelSetup); see <see cref="MonsterModels"/>.
    /// The monster GLBs carry only a base-colour map, so normalMap and
    /// metallicSmoothness are null for this batch.
    /// </summary>
    public sealed class MonsterRig : MonoBehaviour
    {
        public string model;
        public Texture2D baseMap;
        public Texture2D normalMap;
        public Texture2D metallicSmoothness;
        public RuntimeAnimatorController controller;
    }
}
