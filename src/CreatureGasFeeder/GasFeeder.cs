using System.Collections.Generic;

namespace CreatureGasFeeder
{
    public class GasFeeder : GameStateMachine<GasFeeder, GasFeeder.Instance>
    {
        public class Def : BaseDef { }

        public new class Instance : GameInstance
        {
#pragma warning disable CS0649
            [MyCmpReq]
            private KBatchedAnimController kbac;

            [MyCmpReq]
            private SymbolOverrideController syoc;

            [MyCmpReq]
            private Operational operational;

            [MyCmpReq]
            private Storage storage;
#pragma warning restore CS0649

            private readonly MeterController meter;
            private SimHashes current_override;
            private static readonly HashedString slime_symbol = "slime_mold";

            public Instance(IStateMachineTarget master, Def def) : base(master)
            {
                meter = new MeterController(kbac, "meter_target", "meter", Meter.Offset.Infront, Grid.SceneLayer.NoLayer, "lure_meter");
                meter.SetPositionPercent(1f);
            }

            public bool IsActive => operational.IsOperational && !storage.IsEmpty();

            public void UpdateMeter()
            {
                meter.SetPositionPercent(1f - (storage.MassStored() / storage.capacityKg));
                UpdateSymbol();
            }
            public void UpdateSymbol()
            {
                if (storage.IsEmpty() || !sm.SymbolOverrides.TryGetValue(storage[0].PrefabID(), out var @override))
                    @override = SimHashes.Vacuum;
                if (@override != current_override)
                {
                    current_override = @override;
                    var symbol = (@override == SimHashes.Vacuum) ? null
                        : ElementLoader.FindElementByHash(@override).substance.anim.GetData().build.GetSymbolByIndex(0);
                    if (symbol != null)
                    {
                        syoc.AddSymbolOverride(slime_symbol, symbol);
                        kbac.SetSymbolVisiblity(slime_symbol, true);
                        kbac.SetBatchGroupOverride(CreatureGasFeederConfig.ID + @override.ToString());
                    }
                    else
                    {
                        syoc.RemoveSymbolOverride(slime_symbol);
                        kbac.SetSymbolVisiblity(slime_symbol, false);
                        kbac.SetBatchGroupOverride(HashedString.Invalid);
                    }
                }
            }
        }

        private Dictionary<Tag, SimHashes> SymbolOverrides;

        public class PreLoop : State
        {
            public State pre;
            public State loop;
        }
        public PreLoop on;
        public PreLoop off;

        public override void InitializeStates(out BaseState default_state)
        {
            SymbolOverrides = new()
            {
                { GameTags.Oxygen, SimHashes.OxyRock },
                { SimHashes.ContaminatedOxygen.CreateTag(), SimHashes.SlimeMold },
                { SimHashes.ChlorineGas.CreateTag(), SimHashes.BleachStone },
                { GameTags.CarbonDioxide, SimHashes.RefinedCarbon },
                { GameTags.Hydrogen, SimHashes.SolidHydrogen },
                { SimHashes.Methane.CreateTag(), SimHashes.SolidMethane },
                { SimHashes.Propane.CreateTag(), SimHashes.SolidPropane },
                { SimHashes.SourGas.CreateTag(), SimHashes.Sulfur },
                { SimHashes.Steam.CreateTag(), SimHashes.Snow },
                { SimHashes.Fallout.CreateTag(), SimHashes.SolidNuclearWaste },
            };
            base.InitializeStates(out default_state);
            serializable = SerializeType.Never;
            default_state = off.loop;
            off
                .EventTransition(GameHashes.OperationalChanged, on.pre, smi => smi.IsActive)
                .EventTransition(GameHashes.OnStorageChange, on.pre, smi => { smi.UpdateMeter(); return smi.IsActive; });
            off.pre
                .QueueAnim("working_pst")
                .OnAnimQueueComplete(off.loop);
            off.loop
                .QueueAnim("off");
            on
                .EventTransition(GameHashes.OperationalChanged, off.pre, smi => !smi.IsActive)
                .EventTransition(GameHashes.OnStorageChange, off.pre, smi => { smi.UpdateMeter(); return !smi.IsActive; });
            on.pre
                .QueueAnim("working_pre")
                .OnAnimQueueComplete(on.loop);
            on.loop
                .QueueAnim("working_loop", true);
        }
    }
}
