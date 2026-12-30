// Needs the Unity engine (Resources), so the plain dotnet test run skips it.
#if UNITY_5_3_OR_NEWER
using NUnit.Framework;
using Ranksurge.Core;
namespace Ranksurge.Tests
{
    public class VoiceClipTests
    {
        /// <summary>Every story line has its clip. The clips are cut from the story videos (agent-tools/cut_voice_clips.py); tools/voices/make_voices.py fills gaps.</summary>
        [Test]
        public void EveryStoryLineHasAVoiceClip()
        {
            foreach (var sc in Story.All)
                for (int i = 0; i < sc.lines.Length; i++)
                {
                    var key = Story.VoiceKey(sc.id, i);
                    Assert.IsNotNull(UnityEngine.Resources.Load<UnityEngine.AudioClip>("Voice/" + key), "missing voice clip " + key);
                }
        }
    }
}
#endif
