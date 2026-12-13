using UnityEngine;

namespace Ranksurge.Game
{
    /// <summary>Destroys a material made for one object when that object goes away.</summary>
    public sealed class OwnedMaterial : MonoBehaviour
    {
        public Material Material;

        void OnDestroy()
        {
            if (Material != null) Destroy(Material);
        }
    }
}
