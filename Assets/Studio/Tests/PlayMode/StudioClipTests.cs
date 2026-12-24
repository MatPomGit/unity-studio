using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.Animations;
using UnityEngine.Playables;
using UnityEngine.TestTools;

namespace UnityStudio.Tests.PlayMode
{
    public sealed class StudioClipTests
    {
        [UnityTest]
        public IEnumerator AuthoredClipEvaluatesAtDirectorTime()
        {
            var owner = new GameObject("Studio clip test");
            var clip = new AnimationClip();
            var asset = ScriptableObject.CreateInstance<MatPom.Studio.StudioClipAsset>();
            var graph = PlayableGraph.Create("Studio clip test");
            try
            {
                asset.clip = clip;
                var animator = owner.AddComponent<Animator>();
                graph.SetTimeUpdateMode(DirectorUpdateMode.Manual);
                var playable = asset.CreatePlayable(graph, owner);
                Assert.IsTrue(playable.IsValid());
                Assert.AreEqual(typeof(AnimationClipPlayable), playable.GetPlayableType());
                var output = AnimationPlayableOutput.Create(graph, "Animation", animator);
                output.SetSourcePlayable(playable);
                graph.Play();
                graph.Evaluate(0.25f);
                yield return null;
                Assert.AreEqual(0.25d, playable.GetTime(), 1e-5d);
            }
            finally
            {
                graph.Destroy();
                Object.Destroy(asset);
                Object.Destroy(clip);
                Object.Destroy(owner);
            }
        }
    }
}
