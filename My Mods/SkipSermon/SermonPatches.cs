using System;
using System.Collections;
using System.Reflection;
using FlowCanvas;
using FlowCanvas.Nodes;
using GK2.FlowCanvasNodes;
using HarmonyLib;
using LazyBearTechnology;
using UnityEngine;

namespace Asylum.SkipSermon
{
    [HarmonyPatch(typeof(PlayerView), nameof(PlayerView.SetSermonContainerActive))]
    internal static class SuppressSkippedSermonEffectsPatch
    {
        private static bool Prefix(PlayerView __instance, bool isActive)
        {
            // The player's animation can emit this event after the skipped script finishes.
            // Keep suppression scoped to that PlayerView until the next sermon begins.
            return !isActive || Plugin.Instance?.Effects.ShouldSuppress(__instance) != true;
        }
    }

    [HarmonyPatch(typeof(CustomFlowScript), nameof(CustomFlowScript.FireEvent))]
    internal static class SermonStartedPatch
    {
        private static void Prefix(CustomFlowScript __instance, string eventName)
        {
            if (__instance.ScriptName == "System_Pray" && eventName == "sermon_start")
            {
                Plugin.Instance?.Begin(__instance);
            }
        }
    }

    [HarmonyPatch(typeof(CustomFlowScript), nameof(CustomFlowScript.Terminate))]
    internal static class SermonEndedPatch
    {
        private static void Prefix(CustomFlowScript __instance)
        {
            if (Plugin.Instance?.Session?.Owner == __instance)
            {
                Plugin.Instance.End();
            }
        }
    }

    [HarmonyPatch(typeof(LazyInput), "Update")]
    internal static class SermonEscapePatch
    {
        // Consume Esc after the game polls devices and before its UI/player reads the keys.
        private static void Postfix()
        {
            Plugin.Instance?.PollEscape();
        }
    }

    [HarmonyPatch(typeof(LazyInput), nameof(LazyInput.GetKeyDown))]
    internal static class ConsumedEscapePatch
    {
        private static bool Prefix(GameKey key, ref bool __result)
        {
            if (Plugin.Instance?.ConsumedEscape == true && (key == GameKey.Back || key == GameKey.InGameMenu))
            {
                __result = false;
                return false;
            }

            return true;
        }
    }

    [HarmonyPatch(typeof(Wait), nameof(Wait.Invoke))]
    internal static class SermonWaitPatch
    {
        private static readonly PropertyInfo ParentNode = AccessTools.Property(typeof(SimplexNode), "parentNode");

        private static void Postfix(Wait __instance, ref IEnumerator __result)
        {
            var session = Plugin.Instance?.Session;
            if (session == null)
            {
                return;
            }

            var node = (FlowNode)ParentNode.GetValue(__instance, null);
            if (session.Owns(node))
            {
                __result = SkippableWait.Run(__result, () => session.SkipRequested);
            }
        }
    }

    [HarmonyPatch(typeof(Flow_Talk), "DoTalk")]
    internal static class SermonTalkScopePatch
    {
        internal static SermonSession? TalkingSession;

        private static void Prefix(Flow_Talk __instance, out SermonSession? __state)
        {
            __state = TalkingSession;
            var session = Plugin.Instance?.Session;
            TalkingSession = session != null && session.Owns(__instance) ? session : null;
        }

        private static Exception? Finalizer(Exception? __exception, SermonSession? __state)
        {
            TalkingSession = __state;
            return __exception;
        }
    }

    [HarmonyPatch(typeof(UIDialogBubble), nameof(UIDialogBubble.ShowMessage))]
    internal static class SermonSpeechPatch
    {
        private static readonly AccessTools.FieldRef<UISpeechBubble, Func<bool>> ForceHideCondition =
            AccessTools.FieldRefAccess<UISpeechBubble, Func<bool>>("onForceHideCondition");

        private static void Postfix(UIDialogBubble __result)
        {
            var session = SermonTalkScopePatch.TalkingSession;
            if (session == null || __result == null)
            {
                return;
            }

            var previous = ForceHideCondition(__result);
            ForceHideCondition(__result) = () =>
                (!session.Ended && session.SkipRequested) || (previous?.Invoke() ?? false);
        }
    }

    [HarmonyPatch(typeof(PlayerView), "FinishSermonEnumerator")]
    internal static class SermonResultAnimationPatch
    {
        private static void Postfix(ref IEnumerator __result)
        {
            var session = Plugin.Instance?.Session;
            if (session != null)
            {
                __result = FinishAnimation(__result, session);
            }
        }

        private static IEnumerator FinishAnimation(IEnumerator original, SermonSession session)
        {
            try
            {
                while (original.MoveNext())
                {
                    // Resume the original enumerator after its animation wait; it owns the
                    // container cleanup and onAnimationFinished callback. Never invoke it twice.
                    if (original.Current is UnityEngine.WaitUntil animationWait)
                    {
                        yield return SkippableWait.Run(animationWait, () => session.SkipRequested);
                    }
                    else
                    {
                        yield return original.Current;
                    }
                }
            }
            finally
            {
                (original as IDisposable)?.Dispose();
            }
        }
    }

    [HarmonyPatch(typeof(Flow_GoTo), "GoTo")]
    internal static class SermonMovementScopePatch
    {
        private static readonly MethodInfo GetWgo = AccessTools.Method(typeof(GKCustomFlowNodeWithWgoData), "GetWgoData");

        private static void Prefix(Flow_GoTo __instance)
        {
            var session = Plugin.Instance?.Session;
            if (session == null || !session.Owns(__instance) || __instance.movePlayer)
            {
                return;
            }

            var actor = (WgoData?)GetWgo.Invoke(__instance, null);
            if (actor?.MovementComponent != null)
            {
                session.Movements.Add(actor.MovementComponent);
            }
        }
    }

    [HarmonyPatch(typeof(MovementComponent), nameof(MovementComponent.Update))]
    internal static class SermonMovementPatch
    {
        private static void Prefix(MovementComponent __instance, ref float deltaTime)
        {
            var session = Plugin.Instance?.Session;
            if (session?.SkipRequested == true && session.Movements.Contains(__instance) && deltaTime > 0f)
            {
                // Advance only parishioners through their native path and arrival callbacks.
                // Global time, player movement, and other NPCs retain their original updates.
                deltaTime = Mathf.Max(deltaTime, 60f);
            }
        }
    }
}
