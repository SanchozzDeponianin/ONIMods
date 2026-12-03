using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Reflection.Emit;
using System.Runtime.CompilerServices;
using HarmonyLib;
using SanchozzONIMods.Lib;
using PeterHan.PLib.Options;
using PeterHan.PLib.PatchManager;

namespace DeadPlantsNotifier
{
    internal sealed class Patches : KMod.UserMod2
    {
        public override void OnLoad(Harmony harmony)
        {
            if (this.LogModVersion()) return;
            base.OnLoad(harmony);
            new PPatchManager(harmony).RegisterPatchClass(typeof(Patches));
            new POptions().RegisterOptions(this, typeof(ModOptions));
        }

        [PLibMethod(RunAt.BeforeDbInit)]
        private static void BeforeDbInit()
        {
            Utils.InitLocalization(typeof(STRINGS));
        }

        [PLibMethod(RunAt.OnStartGame)]
        private static void OnStartGame()
        {
            ModOptions.Reload();
        }

        const BindingFlags flags = BindingFlags.Static | BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;

        [HarmonyPatch]
        private static class Component_CreateDeathNotification
        {
            private static IEnumerable<MethodBase> TargetMethods()
            {
                return new MethodBase[] {
                    typeof(StandardCropPlant).GetMethod(nameof(StandardCropPlant.CreateDeathNotification), flags),
                    typeof(CritterTrapPlant).GetMethod(nameof(CritterTrapPlant.CreateDeathNotification), flags),
                };
            }
            private static void Postfix(StateMachineComponent __instance, Notification __result)
            {
                __result.customClickCallback = __result.CustomClick;
                __result.customClickData = Grid.PosToCell(__instance);
            }
        }

        [HarmonyPatch]
        private static class SMI_CreateDeathNotification
        {
            private static IEnumerable<MethodBase> TargetMethods()
            {
                return new MethodBase[] {
                    typeof(SpaceTreePlant).GetMethod(nameof(SpaceTreePlant.CreateDeathNotification), flags),
                    typeof(VineBranch).GetMethod(nameof(VineMother.CreateDeathNotification), flags),
                    typeof(VineMother).GetMethod(nameof(VineMother.CreateDeathNotification), flags),
                    typeof(SeaTreeBranch).GetMethod(nameof(SeaTreeRoot.CreateDeathNotification), flags),
                    typeof(SeaTreeRoot).GetMethod(nameof(SeaTreeRoot.CreateDeathNotification), flags),
                };
            }
            private static void Postfix(StateMachine.Instance smi, Notification __result)
            {
                __result.customClickCallback = __result.CustomClick;
                __result.customClickData = Grid.PosToCell(smi);
            }
        }

        [HarmonyPatch]
        private static class SM_InitializeStates_dead_Enter
        {
            private static IEnumerable<MethodBase> TargetMethods()
            {
                var death = typeof(EffectConfigs).GetField(nameof(EffectConfigs.PlantDeathId));
                var types = new List<Type>() {
                    typeof(ColdBreather.States),
                    typeof(Oxyfern.States),
                    typeof(OxyCoral),
                    typeof(PrickleGrass.States),
                    typeof(EvilFlower.States) };
                types.AddRange(types.SelectMany(type => type.GetNestedTypes(BindingFlags.Public | BindingFlags.NonPublic)
                    .Where(subtype => subtype.IsDefined(typeof(CompilerGeneratedAttribute)))));
                var methods = types.SelectMany(type => type.GetMethods(flags)
                    .Where(m => m.ReturnType == typeof(void) && m.GetParameters().Length == 1
                        && typeof(StateMachine.Instance).IsAssignableFrom(m.GetParameters()[0].ParameterType)
                        && PatchProcessor.ReadMethodBody(m).Any(code => code.Key == OpCodes.Ldsfld && code.Value is FieldInfo field && field == death)));
                return methods;
            }
            private static void Prefix(StateMachine.Instance smi)
            {
                if ((smi is PrickleGrass.StatesInstance || smi is EvilFlower.StatesInstance) && !ModOptions.Instance.decorative_plants)
                    return;
                if (smi.gameObject.HasTag(GameTags.Uprooted))
                    return;
                // грязно, но работает, лол
                if (smi.gameObject.TryGetComponent(out ReceptacleMonitor rm) && rm.Replanted)
                    smi.gameObject.AddOrGet<Notifier>().Add(Unsafe.As<StandardCropPlant>(smi.GetMaster()).CreateDeathNotification());
            }
        }
    }

    internal static class OnClick
    {
        public static void CustomClick(this Notification notification, object data)
        {
            int cell = (int)data;
            if (Grid.IsValidCell(cell) && Grid.WorldIdx[cell] != 255)
            {
                var position = Grid.CellToPosCBC(cell, Grid.SceneLayer.Building);
                position.z = -40f;
                GameUtil.FocusCameraOnWorld(Grid.WorldIdx[cell], position);
            }
        }
    }
}
