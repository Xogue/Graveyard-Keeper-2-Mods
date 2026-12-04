using HarmonyLib;
using UnityEngine;

namespace Asylum.SkipSermon
{
    internal sealed class SermonEffects
    {
        private static readonly AccessTools.FieldRef<PlayerView, Transform> Container =
            AccessTools.FieldRefAccess<PlayerView, Transform>("sermonContainer");

        private PlayerView? suppressedView;

        internal bool ShouldSuppress(PlayerView view)
        {
            return suppressedView != null && suppressedView == view;
        }

        internal void Suppress(PlayerView view)
        {
            suppressedView = view;
            Clear();
        }

        internal void Clear()
        {
            if (suppressedView == null)
            {
                return;
            }

            var container = Container(suppressedView);
            if (container == null)
            {
                return;
            }

            foreach (var particles in container.GetComponentsInChildren<ParticleSystem>(true))
            {
                particles.Stop(false, ParticleSystemStopBehavior.StopEmittingAndClear);
            }

            // Avoid SetSermonContainerActive(false): that method also plays sermon audio.
            container.gameObject.SetActive(false);
        }

        internal void BeginSermon()
        {
            Clear();
            suppressedView = null;
        }
    }
}
