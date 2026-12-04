using System;
using BepInEx;
using HarmonyLib;
using LazyBearTechnology;
using UnityEngine;

namespace Asylum.SkipSermon
{
    [BepInPlugin(Id, "Skip Sermon", "1.0.2")]
    public sealed class Plugin : BaseUnityPlugin
    {
        internal const string Id = "asylum.graveyardkeeper2.skipsermon";

        internal static Plugin? Instance { get; private set; }

        internal SermonSession? Session { get; private set; }

        internal SermonEffects Effects { get; } = new SermonEffects();

        private Harmony? harmony;
        private SermonPrompt? prompt;
        private int consumedEscapeFrame = -1;
        private bool promptFailed;

        private void Awake()
        {
            Instance = this;
            harmony = new Harmony(Id);
            try
            {
                harmony.PatchAll(typeof(Plugin).Assembly);
                Logger.LogInfo("Skip Sermon loaded. Press Esc during a sermon to skip its presentation.");
            }
            catch (Exception exception)
            {
                harmony.UnpatchSelf();
                Logger.LogError($"Skip Sermon could not patch this game version: {exception}");
                enabled = false;
            }
        }

        internal void Begin(CustomFlowScript owner)
        {
            End();
            Effects.BeginSermon();
            var controller = owner.GetComponent<FlowCanvas.FlowScriptController>();
            if (controller == null || controller.graph == null)
            {
                Logger.LogWarning("Sermon graph unavailable; keeping the original ceremony.");
                return;
            }

            Session = new SermonSession(owner, controller.graph);
            promptFailed = false;
        }

        internal void End()
        {
            Effects.Clear();
            Session?.End();
            Session = null;
            prompt?.Hide();
        }

        internal void PollEscape()
        {
            var session = Session;
            if (session == null || session.Ended || session.Owner == null)
            {
                return;
            }

            // Menus keep their own Esc behavior. This also excludes the opening prayer window.
            if (LazyWindowsStackController.ActiveWindow != null || !Input.GetKeyDown(KeyCode.Escape))
            {
                return;
            }

            consumedEscapeFrame = Time.frameCount;
            LazyInput.ClearKeyDown(GameKey.Back);
            LazyInput.ClearKeyDown(GameKey.InGameMenu);
            LazyInput.WaitForRelease(GameKey.Back);
            LazyInput.WaitForRelease(GameKey.InGameMenu);

            if (!session.SkipRequested)
            {
                session.RequestSkip();
                Effects.Suppress(MainGame.PlayerController.View);
                prompt?.Hide();
                Logger.LogInfo("Skipping sermon presentation; original reward and completion flows remain active.");
            }
        }

        internal bool ConsumedEscape => consumedEscapeFrame == Time.frameCount;

        private void Update()
        {
            if (Session != null && Session.Owner == null)
            {
                End();
            }

            PollEscape();
            if (Session == null || Session.SkipRequested || LazyWindowsStackController.ActiveWindow != null)
            {
                prompt?.Hide();
                return;
            }

            if (!promptFailed)
            {
                try
                {
                    prompt ??= new SermonPrompt();
                    prompt.Show();
                }
                catch (Exception exception)
                {
                    promptFailed = true;
                    prompt?.Hide();
                    Logger.LogError($"Could not create the game's sermon skip prompt: {exception}");
                }
            }
        }

        private void OnDestroy()
        {
            End();
            prompt?.Dispose();
            harmony?.UnpatchSelf();
            Instance = null;
        }
    }
}
