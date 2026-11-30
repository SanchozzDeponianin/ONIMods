using System.Collections.Generic;
using System.Reflection;
using System.Reflection.Emit;
using KMod;
using UnityEngine;
using HarmonyLib;
using SanchozzONIMods.Lib;
using PeterHan.PLib.Core;
using PeterHan.PLib.PatchManager;

namespace CreatureGasFeeder
{
    internal sealed class Patches : UserMod2
    {
        public override void OnLoad(Harmony harmony)
        {
            if (this.LogModVersion()) return;
            base.OnLoad(harmony);
            new PPatchManager(harmony).RegisterPatchClass(typeof(Patches));
        }

        [PLibMethod(RunAt.BeforeDbInit)]
        private static void BeforeDbInit()
        {
            Utils.InitLocalization(typeof(STRINGS));
        }

        [PLibMethod(RunAt.AfterDbInit)]
        private static void AfterDbInit()
        {
            Utils.AddBuildingToPlanScreen(BUILD_CATEGORY.Farm, CreatureGasFeederConfig.ID, BUILD_SUBCATEGORY.ranching, CreatureFeederConfig.ID);
            Utils.AddBuildingToTechnology("Ranching", CreatureGasFeederConfig.ID);
        }

        // добавим пуфтам и слизнякам поведение жрать с кормушки
        [HarmonyPatch]
        private static class BaseOilFloaterPuftConfig_BaseOilFloaterPuft
        {
            private static IEnumerable<MethodBase> TargetMethods()
            {
                return new[] {
                    typeof(BaseOilFloaterConfig).GetMethod(nameof(BaseOilFloaterConfig.BaseOilFloater)),
                    typeof(BasePuftConfig).GetMethod(nameof(BasePuftConfig.BasePuft)),
                };
            }
            /*
            ChoreTable.Builder chore_table = new ChoreTable.Builder()
                <блаблабла>
                .Add(new LayEggStates.Def(), блабла)
         +++    .Add(new EatStates.Def()),
                .Add(new InhaleStates.Def, блабла)
                <блаблабла>;
            */
            private static ChoreTable.Builder Inject(ChoreTable.Builder builder)
            {
                return builder.Add(new EatStates.Def());
            }
            private static IEnumerable<CodeInstruction> Transpiler(IEnumerable<CodeInstruction> instructions, MethodBase original)
            {
                return instructions.Transpile(original, transpiler);
            }
            private static bool transpiler(ref List<CodeInstruction> instructions)
            {
                var add = typeof(ChoreTable.Builder).GetMethodSafe(nameof(ChoreTable.Builder.Add), false,
                    typeof(StateMachine.BaseDef), typeof(bool), typeof(int));
                var inhale = typeof(InhaleStates.Def).GetConstructors()[0];
                var inject = typeof(BaseOilFloaterPuftConfig_BaseOilFloaterPuft).GetMethodSafe(nameof(Inject), true, PPatchTools.AnyArguments);
                if (add == null || inhale == null || inject == null)
                    return false;
                int i = instructions.FindIndex(inst => inst.opcode == OpCodes.Newobj && inst.operand is ConstructorInfo info && info == inhale);
                if (i == -1)
                    return false;
                int j = instructions.FindLastIndex(i, inst => inst.Calls(add));
                if (j == -1)
                    return false;
                instructions.Insert(++j, new CodeInstruction(OpCodes.Call, inject));
                return true;
            }
            // также подменим существующий behaviourTag,
            // так как ChoreConsumer крашится если их два одинаковых
            // (WantsToStore используют только слизьняки)
            private static void Postfix(GameObject __result)
            {
                if (__result.TryGetComponent(out ChoreConsumer cc)
                    && cc.choreTable.GetEntry<InhaleStates.Def>().stateMachineDef is InhaleStates.Def inhale)
                {
                    inhale.behaviourTag = GameTags.Creatures.WantsToStore;
                }
            }
        }

        // оптимизация - не искать предметы на полу
        public static Tag DontFindFoodOnFloor = TagManager.Create(nameof(DontFindFoodOnFloor));

        [HarmonyPatch(typeof(SolidConsumerMonitor), nameof(SolidConsumerMonitor.FindFood))]
        private static class SolidConsumerMonitor_FindFood
        {
            private static bool ShouldEat(bool can_eat, SolidConsumerMonitor.Instance smi)
            {
                return can_eat && !smi.HasTag(DontFindFoodOnFloor);
            }
            private static IEnumerable<CodeInstruction> Transpiler(IEnumerable<CodeInstruction> instructions, MethodBase original)
            {
                return instructions.Transpile(original, transpiler);
            }
            private static bool transpiler(ref List<CodeInstruction> instructions)
            {
                var can = typeof(Diet).GetPropertySafe<bool>(nameof(Diet.CanEatAnySolid), false)?.GetGetMethod();
                var should = typeof(SolidConsumerMonitor_FindFood).GetMethodSafe(nameof(ShouldEat), true, PPatchTools.AnyArguments);
                if (can == null || should == null)
                    return false;
                int j = instructions.FindLastIndex(inst => inst.Calls(can));
                if (j == -1)
                    return false;
                instructions.Insert(++j, new CodeInstruction(OpCodes.Ldarg_0));
                instructions.Insert(++j, new CodeInstruction(OpCodes.Call, should));
                return true;
            }
        }
    }
}
