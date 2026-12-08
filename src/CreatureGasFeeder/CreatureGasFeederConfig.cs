using System.Collections.Generic;
using System.Linq;
using TUNING;
using UnityEngine;
using SanchozzONIMods.Lib;

namespace CreatureGasFeeder
{
    public class CreatureGasFeederConfig : IBuildingConfig
    {
        public const string ID = "CreatureGasFeeder";
        public const float CAPACITY = 200f;

        private static readonly HashSet<Tag> forbiddenTags = new();

        public override string[] GetRequiredDlcIds() => Utils.GetDlcIds(base.GetRequiredDlcIds());

        public override BuildingDef CreateBuildingDef()
        {
            var def = BuildingTemplates.CreateBuildingDef(
                id: ID,
                width: 1,
                height: 4,
                anim: "airbornecreaturetrap_kanim",
                hitpoints: BUILDINGS.HITPOINTS.TIER2,
                construction_time: BUILDINGS.CONSTRUCTION_TIME_SECONDS.TIER4,
                construction_mass: new[] { BUILDINGS.CONSTRUCTION_MASS_KG.TIER2[0], 1f },
                construction_materials: new[] { MATERIALS.GLASSES[0], MATERIALS.GASKET },
                melting_point: BUILDINGS.MELTING_POINT_KELVIN.TIER1,
                build_location_rule: BuildLocationRule.OnFloor,
                decor: BUILDINGS.DECOR.PENALTY.TIER2,
                noise: NOISE_POLLUTION.NONE);
            def.AudioCategory = "Metal";
            def.InputConduitType = ConduitType.Gas;
            def.UtilityInputOffset = CellOffset.none;
            return def;
        }

        public override void ConfigureBuildingTemplate(GameObject go, Tag prefab_tag)
        {
            var storage = go.AddOrGet<Storage>();
            storage.capacityKg = CAPACITY;
            storage.showInUI = true;
            storage.showDescriptor = true;
            storage.allowItemRemoval = false;
            storage.allowSettingOnlyFetchMarkedItems = false;
            storage.showCapacityStatusItem = true;
            storage.showCapacityAsMainStatus = true;
            storage.SetDefaultStoredItemModifiers(Storage.StandardInsulatedStorage);

            var consumer = go.AddOrGet<FilteredConduitConsumer>();
            consumer.conduitType = ConduitType.Gas;
            consumer.consumptionRate = ConduitFlow.MAX_LIQUID_MASS;
            consumer.capacityTag = GameTags.Gas;
            consumer.wrongElementResult = ConduitConsumer.WrongElementResult.Dump;
            consumer.forceAlwaysSatisfied = true;
            consumer.OperatingRequirement = Operational.State.Functional;
            consumer.capacityKG = CAPACITY;

            go.AddOrGet<UserNameable>();
            go.AddOrGet<TreeFilterable>();
            go.AddOrGet<CreatureFeeder>().effectId = "AteFromFeeder";
            go.GetComponent<KPrefabID>().prefabInitFn += OnPrefabInit;
        }

        public override void DoPostConfigureComplete(GameObject go)
        {
            SymbolOverrideControllerUtil.AddToPrefab(go);
            go.AddOrGetDef<GasFeeder.Def>();
        }

        public override void ConfigurePost(BuildingDef def)
        {
            var eatAnims = new[] { "inhale_pre", "inhale_loop", "inhale_pst" };
            var critters = new HashSet<Tag>();
            var diets = DietManager.CollectDiets(new Tag[]
            {
                GameTags.Creatures.Species.PuftSpecies,
                GameTags.Creatures.Species.OilFloaterSpecies,
            });
            foreach (var pair in diets)
            {
                var diet = pair.Value;
                // как в обычной кормушке. хз зачем. вдруг добавят хищных пуфтоф
                if (diet.CanEatPreyCritter)
                {
                    for (int i = 0; i < diet.preyInfos.Length; i++)
                    {
                        foreach (Tag tag in diet.preyInfos[i].consumedTags)
                            forbiddenTags.Add(tag);
                    }
                }
                // выбираем газы (учитывая моддовых сликстеров)
                if (diet.CanEatAnySolid)
                {
                    for (int i = 0; i < diet.solidEdiblesInfo.Length; i++)
                    {
                        var info = diet.solidEdiblesInfo[i];
                        bool eat_gas = false;
                        foreach (Tag tag in info.consumedTags)
                        {
                            var element = ElementLoader.GetElement(tag);
                            if (element != null && element.IsGas)
                            {
                                eat_gas = true;
                                break;
                            }
                        }
                        if (eat_gas)
                        {
                            critters.Add(pair.Key);
                            info.eatAnims = eatAnims;
                            foreach (Tag tag in info.consumedTags)
                            {
                                var element = ElementLoader.GetElement(tag);
                                if (element == null || !element.IsGas)
                                    forbiddenTags.Add(tag);
                            }
                        }
                    }
                }
            }
            def.BuildingComplete.GetComponent<Storage>().storageFilters = critters.ToList();
            // добавим возможность жрать с кормушки
            foreach (var tag in diets.Keys)
            {
                var critter = Assets.TryGetPrefab(tag);
                if (critter != null)
                {
                    var calorie = critter.GetDef<CreatureCalorieMonitor.Def>();
                    if (calorie != null)
                    {
                        var consumer = critter.AddOrGetDef<SolidConsumerMonitor.Def>();
                        consumer.diet = calorie.diet;
                        critter.AddTag(Patches.DontFindFoodOnFloor);
                        if (critter.HasTag(GameTags.Creatures.Flyer))
                        {
                            consumer.possibleEatPositionOffsets = new[] { Vector3.up * 3f };
                            consumer.navigatorSize = Vector2.right;
                        }
                        else if (critter.HasTag(GameTags.Creatures.Hoverer))
                        {
                            consumer.possibleEatPositionOffsets = new[] { Vector3.zero, Vector3.up };
                        }

                        if (critter.TryGetComponent(out ChoreConsumer cc)
                            && cc.choreTable.GetEntry<InhaleStates.Def>().stateMachineDef is InhaleStates.Def inhale
                            && critter.GetDef<GasAndLiquidConsumerMonitor.Def>() is GasAndLiquidConsumerMonitor.Def gas_consumer)
                        {
                            gas_consumer.behaviourTag = inhale.behaviourTag;
                        }
                    }
                }
            }
        }

        private void OnPrefabInit(GameObject instance)
        {
            if (instance.TryGetComponent(out TreeFilterable filterable))
            {
                foreach (Tag tag in forbiddenTags)
                    filterable.ForbiddenTags.Add(tag);
            }
        }
    }
}
