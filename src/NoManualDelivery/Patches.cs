using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Reflection.Emit;
using HarmonyLib;
using UnityEngine;
using TUNING;
using SanchozzONIMods.Lib;
using PeterHan.PLib.Core;
using PeterHan.PLib.Options;
using PeterHan.PLib.PatchManager;
using PeterHan.PLib.UI;

namespace NoManualDelivery
{
    internal sealed class Patches : KMod.UserMod2
    {
        public override void OnLoad(Harmony harmony)
        {
            if (this.LogModVersion()) return;
            new PPatchManager(harmony).RegisterPatchClass(typeof(Patches));
            new POptions().RegisterOptions(this, typeof(ModOptions));
            ModOptions.Reload();
            if (ModOptions.Instance.AllowTransferArmPickupGasLiquid)
            {
                STORAGEFILTERS.SOLID_TRANSFER_ARM_CONVEYABLE = STORAGEFILTERS.SOLID_TRANSFER_ARM_CONVEYABLE
                    .Append(STORAGEFILTERS.GASES).Append(STORAGEFILTERS.LIQUIDS);
            }
        }

        [PLibMethod(RunAt.BeforeDbInit)]
        private static void BeforeDbInit(Harmony harmony)
        {
            Utils.InitLocalization(typeof(STRINGS));
            harmony.PatchAll();
        }

        // ручной список добавленных построек
        private static readonly List<string> BuildingToMakeAutomatable = new()
        {
            StorageLockerConfig.ID,
            StorageLockerSmartConfig.ID,
            ObjectDispenserConfig.ID,
            StorageTileConfig.ID,
            RationBoxConfig.ID,
            RefrigeratorConfig.ID,
            "MiniFridge",
            LonelyMinionHouseConfig.ID,
            DiningTableConfig.ID,
            MultiMinionDiningTableConfig.ID,
            OuthouseConfig.ID,
            CreatureFeederConfig.ID,
            FishFeederConfig.ID,
            EggIncubatorConfig.ID,
            IceCooledFanConfig.ID,
            IceMachineConfig.ID,
            SolidBoosterConfig.ID,
            ResearchCenterConfig.ID,
            SweepBotStationConfig.ID,
            SpiceGrinderConfig.ID,
            GeoTunerConfig.ID,
            MissileLauncherConfig.ID,
            // из ДЛЦ:
            NuclearReactorConfig.ID,
            NoseconeHarvestConfig.ID,
            RailGunPayloadOpenerConfig.ID,
            // из ДЛЦ2:
            IceKettleConfig.ID,
            OxysconceConfig.ID,
            // из ДЛЦ3:
            ElectrobankChargerConfig.ID,
            LargeElectrobankDischargerConfig.ID,
            SmallElectrobankDischargerConfig.ID,

            // из модов:
            // Rendezvous Table https://steamcommunity.com/sharedfiles/filedetails/?id=3609497409
            "DualMinionDiningTable",
            // Advanced Refrigeration https://steamcommunity.com/sharedfiles/filedetails/?id=2021324045
            // Ronivan's Legacy https://steamcommunity.com/sharedfiles/filedetails/?id=3557584850
            "SimpleFridge",
            "FridgeRed",
            "FridgeYellow",
            "FridgeBlue",
            "FridgeAdvanced",
            "FridgePod",
            "SpaceBox",
            "HightechSmallFridge",
            "HightechBigFridge",
            "AIO_FridgeLarge",
            // Storage Pod  https://steamcommunity.com/sharedfiles/filedetails/?id=1873476551
            "StoragePodConfig",
            // Big Storage  https://steamcommunity.com/sharedfiles/filedetails/?id=1913589787
            "BigSolidStorage",
            "BigBeautifulStorage",
            // Trashcans    https://steamcommunity.com/sharedfiles/filedetails/?id=2037089892
            "SolidTrashcan",
            // Freezer https://steamcommunity.com/sharedfiles/filedetails/?id=2618339179
            "Freezer",
            // Modified Storage https://steamcommunity.com/sharedfiles/filedetails/?id=1900617368
            "Ktoblin.ModifiedRefrigerator",
            "Ktoblin.ModifiedStorageLockerSmart",
            // Gravitas Shipping Container https://steamcommunity.com/sharedfiles/filedetails/?id=2942005501
            "GravitasBigStorage_Container",
            // Big Storage Restoraged https://steamcommunity.com/sharedfiles/filedetails/?id=3059711743
            "BigStorageLocker",
            "BigBeautifulStorageLocker",
            "BigSmartStorageLocker",
            "BigStorageTile",
        };

        private static readonly List<string> BuildingToMakeAutomatableWithTransferArmPickupGasLiquid = new()
        {
            AdvancedResearchCenterConfig.ID,
            LiquidPumpingStationConfig.ID,
            LiquidBottlerConfig.ID,
            GasBottlerConfig.ID,
            BottleEmptierConduitGasConfig.ID,
            BottleEmptierConduitLiquidConfig.ID,
            BottleEmptierConfig.ID,
            BottleEmptierGasConfig.ID,
        };

        // allowStoreInUI, allowPikupInUI
        private static readonly Dictionary<string, ValueTuple<bool, bool>> BuildingAutomatableParameters = new()
        {
            { IceMachineConfig.ID, new(false, true) },
            { IceKettleConfig.ID, new(true, false) },
            { LiquidPumpingStationConfig.ID, new(false, true) },
            { LiquidBottlerConfig.ID, new(false, true) },
            { GasBottlerConfig.ID, new(false, true) },
            { SweepBotStationConfig.ID, new(false, true) },
            { LonelyMinionHouseConfig.ID, new(true, true) },
        };

        // добавляем компонент к постройкам
        [PLibMethod(RunAt.BeforeDbPostProcess)]
        private static void BeforeDbPostProcess()
        {
            if (ModOptions.Instance.AllowAlwaysPickupEdible)
                AlwaysCouldBePickedUpByMinionTags = AlwaysCouldBePickedUpByMinionTags.Append(STORAGEFILTERS.FOOD).Append(GameTags.MedicalSupplies);
            if (ModOptions.Instance.AllowTransferArmPickupGasLiquid)
            {
                BuildingToMakeAutomatable.AddRange(BuildingToMakeAutomatableWithTransferArmPickupGasLiquid);
                BuildingAutomatableParameters[IceMachineConfig.ID] = new(true, true);
                BuildingAutomatableParameters[IceKettleConfig.ID] = new(true, true);
            }
            foreach (var def in Assets.BuildingDefs)
            {
                var go = def?.BuildingComplete;
                if (go != null)
                {
                    if (
                        BuildingToMakeAutomatable.Contains(def.PrefabID)
                        || (go.TryGetComponent<ManualDeliveryKG>(out _) && (go.TryGetComponent<ElementConverter>(out _) || go.TryGetComponent<EnergyGenerator>(out _)) && !go.TryGetComponent<ResearchCenter>(out _))
                        || (go.TryGetComponent<PlantablePlot>(out var plot) && plot.AcceptsFertilizer)
                        || go.TryGetComponent<ComplexFabricator>(out _)
                        || go.TryGetComponent<TinkerStation>(out _)
                        )
                    {
                        if (go.TryGetComponent(out Automatable automatable))
                            UnityEngine.Object.DestroyImmediate(automatable);
                        var automatable2 = go.AddOrGet<Automatable2>();
                        automatable2.allowPikupInUI = go.GetComponent<Storage>().allowItemRemoval;
                        automatable2.SetAutomationStore(false, ModOptions.Instance.HoldMode.ChoresDefault);
                        automatable2.SetAutomationPikup(false, ModOptions.Instance.HoldMode.ItemsDefault);
                        if (BuildingAutomatableParameters.TryGetValue(def.PrefabID, out var @params))
                        {
                            automatable2.allowStoreInUI = @params.Item1;
                            automatable2.allowPikupInUI = @params.Item2;
                        }
                    }
                }
            }
            // не показывать УИ для псевдосюжетных штук до их завершения
            static void AddShowInUICondition(string ID, Func<Automatable2, bool> condition, bool hide_copy = false)
            {
                var go = Assets.GetBuildingDef(ID)?.BuildingComplete;
                if (go != null && go.TryGetComponent(out KPrefabID kPrefabID))
                {
                    go.AddOrGet<Automatable2>().showInUIcb = condition;
                    kPrefabID.prefabInitFn += (inst) =>
                    {
                        if (inst.TryGetComponent(out Automatable2 automatable))
                            automatable.showInUIcb = condition;
                    };
                    if (hide_copy)
                        go.AddOrGet<CopyBuildingSettings>().enabled = false;
                }
            }
            AddShowInUICondition(LonelyMinionHouseConfig.ID, (a) => StoryManager.Instance.IsStoryComplete(Db.Get().Stories.LonelyMinion));
            AddShowInUICondition(FossilDigSiteConfig.ID, (a) => StoryManager.Instance.IsStoryComplete(Db.Get().Stories.FossilHunt));
            AddShowInUICondition(MegaBrainTankConfig.ID, (a) => a.TryGetComponent(out Activatable activatable) && activatable.IsActivated, true);
            Assets.GetBuildingDef(LonelyMinionHouseConfig.ID).BuildingComplete.AddOrGet<CopyBuildingSettings>().copyGroupTag = GameTags.StorageLocker;
            AutomatableHolder.LongTimeout = ModOptions.Instance.HoldMode.Timeout;
        }

        [PLibMethod(RunAt.OnStartGame)]
        private static void OnStartGame()
        {
            if (ModOptions.Instance.HoldMode.Enabled)
                Game.Instance.FindOrAdd<TransferArmGroupProber>();
        }

        [PLibMethod(RunAt.OnEndGame)]
        private static void OnEndGame()
        {
            TransferArmGroupProber.DestroyInstance();
        }

        [PLibMethod(RunAt.OnDetailsScreenInit)]
        private static void OnDetailsScreenInit()
        {
            PUIUtils.AddSideScreenContent<Automatable2SideScreen>();
        }

        [HarmonyPatch(typeof(AutomatableSideScreen), nameof(AutomatableSideScreen.IsValidForTarget))]
        private static class AutomatableSideScreen_IsValidForTarget
        {
            private static void Postfix(GameObject target, ref bool __result)
            {
                if (__result && target.TryGetComponent<Automatable>(out var automatable) && automatable is Automatable2)
                    __result = false;
            }
        }

        private static Tag[] AlwaysCouldBePickedUpByMinionTags = new Tag[0];

        // разрешить дупликам всегда хватать еду
        // разрешение подбирать вещи определяется второй галкой если она есть
        // запретить дупликам подбирать вещи если они "зарезервированы" "умным режимом"
        [HarmonyPatch(typeof(Pickupable), nameof(Pickupable.CouldBePickedUpByMinion), new Type[] { typeof(int) })]
        private static class Pickupable_CouldBePickedUpByMinion
        {
            private static bool Prefix(Pickupable __instance, int carrierID, ref bool __result)
            {
                if (__instance.KPrefabID.HasAnyTags(AlwaysCouldBePickedUpByMinionTags))
                    __result = __instance.CouldBePickedUpCommon(carrierID);
                else
                {
                    __result = __instance.CouldBePickedUpCommon(carrierID) && __instance.CouldBePickedUp();
                    if (__result && __instance.TryGetHolder(out var holder))
                        __result = holder.IsTimeOut();
                }
                return false;
            }
        }

        #region twiks
        // разрешить дупликам доставку для Tinkerable объектов, типа генераторов
        [HarmonyPatch(typeof(Tinkerable), nameof(Tinkerable.UpdateChore))]
        private static class Tinkerable_UpdateChore
        {
            private static void Postfix(Chore ___chore)
            {
                if (___chore != null && ___chore is FetchChore chore)
                {
                    string id = ChorePreconditions.instance.IsAllowedByAutomation.id;
                    chore.GetPreconditions().RemoveAll(x => x.condition.id == id);
                    chore.automatable = null;
                }
            }
        }

        // дуплы обжирающиеся от стресса, будут игнорировать установленную галку
        [HarmonyPatch(typeof(BingeEatChore.StatesInstance), nameof(BingeEatChore.StatesInstance.FindFood))]
        private static class BingeEatChore_StatesInstance_FindFood
        {
            /*
            if ( блаблабла && 
                item.GetComponent<Pickupable>()
        ---         .CouldBePickedUpByMinion(base.GetComponent<KPrefabID>().InstanceID)
        +++         .CouldBePickedUpCommon(base.GetComponent<KPrefabID>().InstanceID)
               )
            {
                блаблабла
            */
            private static IEnumerable<CodeInstruction> Transpiler(IEnumerable<CodeInstruction> instructions, MethodBase method)
            {
                return instructions.Transpile(method, transpiler);
            }

            private static bool transpiler(ref List<CodeInstruction> instructions)
            {
                var CouldBePickedUpByMinion = typeof(Pickupable).GetMethodSafe(nameof(Pickupable.CouldBePickedUpByMinion), false, typeof(int));
                var CouldBePickedUpCommon = typeof(Pickupable).GetMethodSafe(nameof(Pickupable.CouldBePickedUpCommon), false, typeof(int));
                if (CouldBePickedUpByMinion != null && CouldBePickedUpCommon != null)
                {
                    instructions = PPatchTools.ReplaceMethodCallSafe(instructions, CouldBePickedUpByMinion, CouldBePickedUpCommon).ToList();
                    return true;
                }
                return false;
            }
        }

        // станция бота-подметашки
        // при изменении хранилища станция принудительно помечает все ресурсы "для переноски"
        // изза этого дуплы всегда будут игнорировать установленную галку (другая задача переноски, не учитывает галку вообще)
        // поправим эту другую задачу. ФТ зачемто имеет копию этого же метода, придется тоже патчить
        [HarmonyPatch]
        private static class ClearableManager_CollectAndSortClearables
        {
            /*
            --- int navigationCost = pickupable.GetNavigationCost(navigator, pickupable.cachedCell);
            +++ int navigationCost = pickupable.CouldBePickedUp() ? pickupable.GetNavigationCost(navigator, pickupable.cachedCell) : -1;
                if (navigationCost != -1)
                    <блаблабла>
            */
            private static IEnumerable<MethodBase> TargetMethods()
            {
                var methods = new List<MethodBase> { typeof(ClearableManager).GetMethod(nameof(ClearableManager.CollectAndSortClearables)) };
                var ft = PPatchTools.GetTypeSafe("PeterHan.FastTrack.PathPatches.AsyncBrainGroupUpdater", "FastTrack")
                    ?.GetMethodSafe("SortClearables", true, typeof(Navigator), typeof(ClearableManager));
                if (ft != null)
                    methods.Add(ft);
                return methods;
            }
            public static bool CouldBePickedUp(Pickupable pickupable)
            {
                return pickupable.CouldBePickedUp() && (!pickupable.TryGetHolder(out var holder) || holder.IsTimeOut());
            }
            private static IEnumerable<CodeInstruction> Transpiler(IEnumerable<CodeInstruction> instructions, MethodBase method, ILGenerator IL)
            {
                return instructions.Transpile(method, IL, transpiler);
            }
            private static bool transpiler(ref List<CodeInstruction> instructions, ILGenerator IL)
            {
                var pickupable = typeof(ClearableManager.MarkedClearable).GetFieldSafe(nameof(ClearableManager.MarkedClearable.pickupable), false);
                var get_cost = typeof(Workable).GetMethodSafe(nameof(Workable.GetNavigationCost), false, typeof(Navigator), typeof(int));
                var can_pikup = typeof(ClearableManager_CollectAndSortClearables).GetMethodSafe(nameof(CouldBePickedUp), true, typeof(Pickupable));
                if (pickupable == null || get_cost == null || can_pikup == null)
                    return false;
                int i = instructions.FindIndex(inst => inst.Calls(get_cost));
                if (i == -1) return false;
                int j = instructions.FindLastIndex(i, inst => inst.LoadsField(pickupable));
                if (j == -1) return false;
                // есть некая разница в локальных переменных ваниллы и фт
                if (!instructions[j + 1].IsStloc())
                {
                    j = instructions.FindLastIndex(--j, inst => inst.LoadsField(pickupable));
                    if (j == -1) return false;
                }
                var @else = IL.DefineLabel();
                var endif = IL.DefineLabel();
                instructions[i + 1].labels.Add(endif);
                instructions.Insert(++j, new(OpCodes.Dup));
                instructions.Insert(++j, new(OpCodes.Call, can_pikup));
                instructions.Insert(++j, new(OpCodes.Brtrue_S, @else));
                instructions.Insert(++j, new(OpCodes.Pop));
                instructions.Insert(++j, new(OpCodes.Ldc_I4_M1));
                instructions.Insert(++j, new(OpCodes.Br_S, endif));
                instructions[++j].labels.Add(@else);
                return true;
            }
            private static Exception Finalizer(Exception __exception)
            {
                if (__exception is not null)
                    PUtil.LogExcWarn(__exception);
                return null;
            }
        }

        // скрывать кнопку копировать настройки
        [HarmonyPatch(typeof(CopyBuildingSettings), nameof(CopyBuildingSettings.OnRefreshUserMenu))]
        private static class CopyBuildingSettings_OnRefreshUserMenu
        {
            private static bool Prefix(CopyBuildingSettings __instance)
            {
                if (__instance.TryGetComponent(out Automatable2 automatable))
                    return __instance.enabled && automatable.ShowInUI;
                else
                    return true;
            }
        }

        // чайник, боттлеры, ручной насос
        // убираем AnimOverrides если воду берёт рука
        [HarmonyPatch(typeof(Workable), nameof(Workable.GetAnim))]
        private static class Workable_GetAnim
        {
            private static bool Prepare() => ModOptions.Instance.AllowTransferArmPickupGasLiquid;
            private static void Postfix(WorkerBase worker, ref Workable.AnimInfo __result)
            {
                if (!worker.UsesMultiTool())
                    __result.overrideAnims = null;
            }
        }

        // ящег-збрасыватель
        // пофиксим ручное переключение вкл/выкл
        [HarmonyPatch(typeof(ObjectDispenser), nameof(ObjectDispenser.Toggle))]
        internal static class AutomaticDispenser_Toggle
        {
            private static void Postfix(ObjectDispenser.Instance ___smi, bool ___switchedOn)
            {
                ___smi.SetSwitchState(___switchedOn);
            }
        }
        #endregion

        #region smartmode
        // "умный режим" - разрешить доставку дупликам только если рука не может это сделать за некоторый таймаут
        // "резервируем" чоры доставки в зоне досягаемости руки
        [HarmonyPatch]
        private static class FetchChore_Constructor
        {
            private static bool Prepare() => ModOptions.Instance.HoldMode.Chores;

            // если свежесозданная чора в зоне досягаемости руки - зарезервируем на короткое время
            private static MethodBase TargetMethod() => typeof(FetchChore).GetConstructors()[0];

            [HarmonyPriority(Priority.Low)]
            private static void Postfix(FetchChore __instance)
            {
                if (__instance.automatable is Automatable2)
                {
                    var holder = new AutomatableHolder();
                    if (__instance.destination != null && TransferArmGroupProber.Get().IsReachable(Grid.PosToCell(__instance.destination)))
                        holder.SetShortTimeout();
                    __instance.AddPrecondition(IsAllowedByAutomationHoldEarly, holder);
                    __instance.AddPrecondition(IsAllowedByAutomationHoldLater, holder);
                }
            }

            // если чора в зоне досягаемости руки но рука выполняет другую чору - зарезервируем
            // должно запускаться до ChorePreconditions.IsMoreSatisfyingEarly
            private static Chore.Precondition IsAllowedByAutomationHoldEarly = new()
            {
                id = nameof(IsAllowedByAutomationHoldEarly),
                description = global::STRINGS.DUPLICANTS.CHORES.PRECONDITIONS.IS_ALLOWED_BY_AUTOMATION,
                sortOrder = -3,
                canExecuteOnAnyThread = true,
                fn = delegate (ref Chore.Precondition.Context context, object data)
                {
                    if (context.consumerState.hasSolidTransferArm && context.consumerState.choreDriver.HasChore())
                    {
                        var automatable = ((FetchChore)context.chore).automatable as Automatable2;
                        if (automatable != null)
                            ((AutomatableHolder)data).SetLongTimeout();
                    }
                    return true;
                }
            };

            // если кусок для переноски найден и:
            //  - это рука - рука может это сделать, продлим таймаут
            //  - это не рука - запрещаем дупликам если таймаут не истёк
            // должно запускаться после FetchChore.IsFetchTargetAvailable
            private static Chore.Precondition IsAllowedByAutomationHoldLater = new()
            {
                id = nameof(IsAllowedByAutomationHoldLater),
                description = global::STRINGS.DUPLICANTS.CHORES.PRECONDITIONS.IS_ALLOWED_BY_AUTOMATION,
                sortOrder = 2,
                canExecuteOnAnyThread = false,
                fn = delegate (ref Chore.Precondition.Context context, object data)
                {
                    var automatable = ((FetchChore)context.chore).automatable as Automatable2;
                    if (automatable == null)
                        return true;
                    if (context.consumerState.hasSolidTransferArm)
                    {
                        if (context.data as Pickupable != null)
                            ((AutomatableHolder)data).RefreshTimestamp();
                        return true;
                    }
                    else
                        return !automatable.GetAutomationHoldStore() || ((AutomatableHolder)data).IsTimeOut();
                }
            };
        }

        // "резервируем" предметы на полу в зоне досягаемости руки, если она может их доставить
        // если до было !HasChore а после стало HasChore, значит произошел полный поиск чоры без скипа через IsMoreSatisfying
        // и мы можем полагаться на GetSuceededPreconditionContexts как список возможных чор
        [HarmonyPatch(typeof(SolidTransferArm), nameof(SolidTransferArm.Sim))]
        private static class SolidTransferArm_Sim
        {
            private static bool Prepare() => ModOptions.Instance.HoldMode.Items;

            private static void Prefix(SolidTransferArm __instance, ref bool __state)
            {
                __state = !__instance.choreDriver.HasChore();
            }

            private static void Postfix(SolidTransferArm __instance, bool __state)
            {
                if (__state && __instance.choreDriver.HasChore())
                {
                    var contexts = __instance.choreConsumer.GetSuceededPreconditionContexts();
                    int n = contexts.Count;
                    for (int i = 0; i < n; i++)
                    {
                        var chore = contexts[i].chore as FetchChore;
                        if (chore != null && chore.destination != null)
                        {
                            int m = __instance.pickupables.Count;
                            for (int j = 0; j < m; j++)
                            {
                                var pickupable = __instance.pickupables[j];
                                if (pickupable.CanBeHolded()
                                    && FetchManager.IsFetchablePickup(pickupable, chore, chore.destination)
                                    && pickupable.TryGetHolder(out var holder))
                                {
                                    holder.RefreshTimestamp();
                                }
                            }
                        }
                    }
                }
            }
        }

        // для отслеживания областей досягаемости рук
        [HarmonyPatch(typeof(SolidTransferArm), nameof(SolidTransferArm.AsyncUpdate))]
        private static class SolidTransferArm_AsyncUpdate
        {
            private static bool Prepare() => ModOptions.Instance.HoldMode.Enabled;
            /*
                MinionGroupProber.Get().Occupy(list1);
            +++ TransferArmGroupProber.Get().Occupy(list1);
                MinionGroupProber.Get().Vacate(list2);
            +++ TransferArmGroupProber.Get().Vacate(list2);
            */
            private static IEnumerable<CodeInstruction> Transpiler(IEnumerable<CodeInstruction> instructions, MethodBase method)
            {
                return instructions.Transpile(method, transpiler);
            }

            private static bool transpiler(ref List<CodeInstruction> instructions)
            {
                var occupy = typeof(MinionGroupProber).GetMethodSafe(nameof(MinionGroupProber.Occupy), false, typeof(List<int>));
                var vacate = typeof(MinionGroupProber).GetMethodSafe(nameof(MinionGroupProber.Vacate), false, typeof(List<int>));
                var get = typeof(TransferArmGroupProber).GetMethodSafe(nameof(TransferArmGroupProber.Get), true);
                if (occupy != null && vacate != null && get != null)
                {
                    int i = instructions.FindIndex(inst => inst.Calls(occupy));
                    int j = instructions.FindIndex(inst => inst.Calls(vacate));
                    if (i == -1 || j == -1)
                        return false;
                    // в обратном порядке
                    instructions.Insert(j + 1, instructions[j].Clone());
                    instructions.Insert(j + 1, instructions[j - 1].Clone());
                    instructions.Insert(j + 1, new CodeInstruction(OpCodes.Call, get));
                    instructions.Insert(i + 1, instructions[i].Clone());
                    instructions.Insert(i + 1, instructions[i - 1].Clone());
                    instructions.Insert(i + 1, new CodeInstruction(OpCodes.Call, get));
                    return true;
                }
                return false;
            }
        }

        [HarmonyPatch(typeof(SolidTransferArm), nameof(SolidTransferArm.OnCleanUp))]
        private static class SolidTransferArm_OnCleanUp
        {
            private static bool Prepare() => ModOptions.Instance.HoldMode.Enabled;
            private static void Prefix(HashSet<int> ___reachableCells)
            {
                TransferArmGroupProber.Get().Vacate(___reachableCells.ToList());
            }
        }

        // присоседимся к FetchableMonitor чтобы дёргать из Pickupable без GetComponent
        internal static FetchableMonitor.ObjectParameter<AutomatableHolder> PickupableHolder;

        [HarmonyPatch(typeof(FetchableMonitor), nameof(FetchableMonitor.InitializeStates))]
        private static class FetchableMonitor_InitializeStates
        {
            private static bool Prepare() => ModOptions.Instance.HoldMode.Enabled;
            private static void Postfix(FetchableMonitor __instance)
            {
                PickupableHolder = __instance.AddParameter(nameof(AutomatableHolder), new FetchableMonitor.ObjectParameter<AutomatableHolder>());
                __instance.root.EventHandler(GameHashes.OnStore, OnStore);
            }
            private static void OnStore(FetchableMonitor.Instance smi)
            {
                if (!smi.pickupable.CanBeHolded())
                    PickupableHolder.Get(smi)?.SetZeroTimeout();
            }
        }
        #endregion
    }
}
