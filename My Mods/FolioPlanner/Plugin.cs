using System;
using System.Collections.Generic;
using BepInEx;
using HarmonyLib;
using LazyBearTechnology;
using UnityEngine;

namespace Asylum.FolioPlanner
{
    [BepInPlugin(Id, "Folio Planner", "1.3.1")]
    public sealed class Plugin : BaseUnityPlugin
    {
        internal const string Id = "asylum.graveyardkeeper2.folioplanner";
        internal static Plugin? Instance { get; private set; }
        internal PinBoard? Pins { get; private set; }
        private Harmony? harmony;
        private GameSave? currentSave;
        private bool failed;

        private void Awake()
        {
            Instance = this;
            harmony = new Harmony(Id);
            try
            {
                harmony.PatchAll(typeof(Plugin).Assembly);
                MainGame.OnGoToMainMenu += ClearSession;
                Logger.LogInfo("Folio Planner loaded. Open the folio and select Planner.");
            }
            catch (Exception exception)
            {
                harmony.UnpatchSelf();
                Logger.LogError(exception);
                enabled = false;
            }
        }

        private void Update()
        {
            var save = MainGame.Instance != null ? MainGame.Instance.GameSave : null;
            if (!ReferenceEquals(save, currentSave))
            {
                ClearSession();
                currentSave = save;
            }
        }

        private void ClearSession()
        {
            if (Pins != null)
            {
                Destroy(Pins.gameObject);
                Pins = null;
            }

            foreach (var view in Resources.FindObjectsOfTypeAll<FolioView>())
            {
                view.ResetSession();
            }
        }

        internal void Opened(UIAlchemyFolioWindow window, UIAlchemyFolioWindowData data)
        {
            if (failed)
            {
                return;
            }

            try
            {
                var save = MainGame.Instance.GameSave;
                if (!ReferenceEquals(save, currentSave))
                {
                    ClearSession();
                    currentSave = save;
                }

                var view = window.GetComponent<FolioView>() ?? window.gameObject.AddComponent<FolioView>();
                view.Opened(window, data);
            }
            catch (Exception exception)
            {
                failed = true;
                var view = window.GetComponent<FolioView>();
                if (view != null)
                {
                    view.RestoreNative();
                    Destroy(view);
                }

                Logger.LogError($"Planner UI unavailable; keeping the original folio. {exception}");
            }
        }

        internal void Pin(Plan plan)
        {
            if (Pins == null)
            {
                var root = new GameObject("Asylum.FolioPlanner.Pins", typeof(RectTransform));
                Pins = root.AddComponent<PinBoard>();
                Pins.Initialize();
            }

            Pins.Add(plan);
        }

        internal void Report(Exception exception)
        {
            Logger.LogError(exception);
        }

        internal static List<Ingredient> Discovered()
        {
            var items = new List<Ingredient>();
            foreach (var item in GameBalance.Me.itemDefs)
            {
                if (!item.canBeUsedInAlchemy)
                {
                    continue;
                }

                var survey = GameBalance.GetSurveyDefForItemOrNull(item.id);
                // Match the bench's knowledge gate, rather than infer discovery from ownership.
                if (survey == null || !MainGame.Instance.GameSave.knowledgeSystem.IsSurveyCompleted(survey))
                {
                    continue;
                }

                var runes = item.GetRunesAsVector3Int();
                if (survey == null && runes != Vector3Int.zero)
                {
                    continue;
                }

                items.Add(new Ingredient(item.id, LLBase.L(item.id), new Elements(runes.x, runes.y, runes.z)));
            }

            return new List<Ingredient>(IngredientCatalog.Normalize(items));
        }

        private void OnDestroy()
        {
            MainGame.OnGoToMainMenu -= ClearSession;
            ClearSession();
            foreach (var view in Resources.FindObjectsOfTypeAll<FolioView>())
            {
                view.RestoreNative();
                Destroy(view);
            }

            harmony?.UnpatchSelf();
            Instance = null;
        }
    }

    [HarmonyPatch(typeof(UIAlchemyFolioWindow), nameof(UIAlchemyFolioWindow.Open), typeof(UIAlchemyFolioWindowData))]
    internal static class OpenPatch
    {
        [HarmonyPostfix]
        [HarmonyPriority(Priority.Last)]
        private static void Postfix(UIAlchemyFolioWindow __instance, UIAlchemyFolioWindowData data)
        {
            Plugin.Instance?.Opened(__instance, data);
        }
    }

    [HarmonyPatch(typeof(UIAlchemyFolioWindow), nameof(UIAlchemyFolioWindow.DisplayTab))]
    internal static class NativeTabPatch
    {
        [HarmonyPrefix]
        private static void Prefix(UIAlchemyFolioWindow __instance)
        {
            __instance.GetComponent<FolioView>()?.RestoreNative();
        }
    }

    [HarmonyPatch(typeof(UIAlchemyFolioWindow), "OnTabButtonClicked")]
    internal static class NativeTabClickPatch
    {
        [HarmonyPostfix]
        private static void Postfix(UIAlchemyFolioWindow __instance, UIFolioWindowTab tabButton)
        {
            // The game ignores a click on its remembered tab. It must still exit our custom tab.
            if (__instance.GetComponent<FolioView>()?.IsPlannerActive == true)
            {
                __instance.DisplayTab(tabButton.Tab);
            }
        }
    }
}
