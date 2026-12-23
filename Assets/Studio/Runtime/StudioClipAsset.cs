using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Animations;
using UnityEngine.Playables;

namespace MatPom.Studio
{
    // One authored clip driven by the director; never advances by itself during warm-up.
    public sealed class StudioClipAsset : PlayableAsset
    {
        public AnimationClip clip;
        public override double duration => clip == null ? 0d : clip.length;
        public override IEnumerable<PlayableBinding> outputs
        {
            get { yield return AnimationPlayableBinding.Create("Authored animation", this); }
        }
        public override Playable CreatePlayable(PlayableGraph graph, GameObject owner) => AnimationClipPlayable.Create(graph, clip);
    }
}
