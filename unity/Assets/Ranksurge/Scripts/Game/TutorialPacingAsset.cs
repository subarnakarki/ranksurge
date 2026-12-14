using Ranksurge.Core;
using UnityEngine;

namespace Ranksurge.Game
{
    /// <summary>
    /// The tutorial's reward pacing as a ScriptableObject (Resources/TutorialPacing.asset), so the free pull, the guarantee
    /// flag, the prologue fight's levels and the rank-up grant can be tuned in the Inspector without code.
    /// This script's .meta is committed with a fixed GUID (the only .meta in the repo) so the committed asset can point at it.
    /// </summary>
    [CreateAssetMenu(fileName = "TutorialPacing", menuName = "Ranksurge/Tutorial Pacing")]
    public sealed class TutorialPacingAsset : ScriptableObject
    {
        public const string ResourcePath = "TutorialPacing";

        public TutorialPacing pacing = new TutorialPacing();

        /// <summary>The pacing from the asset, or Core's defaults when the asset is missing.</summary>
        public static TutorialPacing Load()
        {
            var asset = Resources.Load<TutorialPacingAsset>(ResourcePath);
            if (asset != null && asset.pacing != null) return asset.pacing;
            Debug.LogWarning("Resources/TutorialPacing asset missing, using the default tutorial pacing");
            return new TutorialPacing();
        }
    }
}
