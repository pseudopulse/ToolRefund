using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using BepInEx;
using BepInEx.Logging;
using GlobalSettings;
using MonoMod.RuntimeDetour;
using MonoMod.Utils;
using UnityEngine;

namespace ToolRefund
{
    [BepInPlugin(GUID, NAME, VERSION)]
    public class ToolRefund : BaseUnityPlugin
    {
        public const string GUID = "pseudopulse.ToolRefund";
        public const string NAME = "ToolRefund";
        public const string VERSION = "1.0.0";
        public delegate bool orig_TryReplenishSingle(ToolItem self, bool doReplenish, float inCost, out float outCost, out int reserveCost);
        public delegate void orig_OnWasUsed(ToolItem self, bool isEmpty);
        public delegate IEnumerator orig_Respawn(HeroController self, Transform point);
        public static Dictionary<string, int> ToolMapBuffer = new();
        public static Dictionary<string, int> ToolMap = new();
        private void Awake()
        {
            new Hook(
                typeof(ToolItem).GetMethod(nameof(ToolItem.TryReplenishSingle), (BindingFlags)(-1)),
                typeof(ToolRefund).GetMethod(nameof(RefundTool), (BindingFlags)(-1))
            );

            new Hook(
                typeof(ToolItem).GetMethod(nameof(ToolItem.OnWasUsed), (BindingFlags)(-1)),
                typeof(ToolRefund).GetMethod(nameof(MarkForRefund), (BindingFlags)(-1))
            );

            new Hook(
                typeof(HeroController).GetMethod(nameof(HeroController.Respawn), (BindingFlags)(-1)),
                typeof(ToolRefund).GetMethod(nameof(Reset), (BindingFlags)(-1))
            );
        }

        public static bool RefundTool(orig_TryReplenishSingle orig, ToolItem self, bool doReplenish, float inCost, out float outCost, out int reserveCost) {
            bool val = orig(self, doReplenish, inCost, out outCost, out reserveCost);
            ToolMapBuffer.Clear();

            if (ToolMap.ContainsKey(self.name) && ToolMap[self.name] > 0) {
                outCost = 0;
                if (!doReplenish) {
                    return true;
                }

                ToolMap[self.name]--;
                return true;
            }

            return val;
        }

        public static void MarkForRefund(orig_OnWasUsed orig, ToolItem self, bool isEmpty) {
            orig(self, isEmpty);

            if (!ToolMapBuffer.ContainsKey(self.name)) {
                ToolMapBuffer.Add(self.name, 0);
            }

            ToolMapBuffer[self.name] += 1;
        }

        public static IEnumerator Reset(orig_Respawn orig, HeroController self, Transform point) {
            ToolMap.Clear();
            ToolMap.AddRange(ToolMapBuffer);
            return orig(self, point);
        }
    }
}