using System.Collections.Generic;
using System.Reflection;
using System.Reflection.Emit;
using HarmonyLib;
using SanchozzONIMods.Lib;
using PeterHan.PLib.Core;

namespace CreatureGasFeeder
{
    [HarmonyPatch]
    public class FilteredConduitConsumer : ConduitConsumer
    {
#pragma warning disable CS0649
        [MyCmpReq]
        private TreeFilterable filterable;
#pragma warning restore CS0649

        private readonly HashSet<SimHashes> filter = new();

        private float space_remaining_filtered(SimHashes element)
        {
            return filter.Contains(element) ? space_remaining_kg : 0f;
        }

        public override void OnSpawn()
        {
            base.OnSpawn();
            GetConduitManager().RemoveConduitUpdater(ConduitUpdate);
            GetConduitManager().AddConduitUpdater(FilteredConduitUpdate, ConduitFlowPriority.Default);
            OnFilterChanged(filterable.AcceptedTags);
            filterable.OnFilterChanged += OnFilterChanged;
        }

        public override void OnCleanUp()
        {
            if (filterable != null)
                filterable.OnFilterChanged -= OnFilterChanged;
            GetConduitManager().RemoveConduitUpdater(FilteredConduitUpdate);
            base.OnCleanUp();
        }

        private void OnFilterChanged(HashSet<Tag> new_filter)
        {
            filter.Clear();
            foreach (var tag in new_filter)
            {
                var element = ElementLoader.FindElementByTag(tag);
                if (element != null)
                    filter.Add(element.id);
            }
        }

        private void FilteredConduitUpdate(float dt)
        {
            if (isConsuming && isOn)
                FilteredConsume(dt, GetConduitManager());
        }

        [HarmonyReversePatch(HarmonyReversePatchType.Original)]
        [HarmonyPatch(typeof(ConduitConsumer), nameof(ConduitConsumer.Consume))]
        private void FilteredConsume(float dt, ConduitFlow conduit_mgr)
        {
#pragma warning disable CS8321
            static IEnumerable<CodeInstruction> Transpiler(IEnumerable<CodeInstruction> instructions, MethodBase original) =>
                instructions.Transpile(original, AddFiltered);
#pragma warning restore CS8321
            Consume(dt, conduit_mgr);
        }

        private static bool AddFiltered(ref List<CodeInstruction> instructions)
        {
            var content = typeof(ConduitFlow).GetMethodSafe(nameof(ConduitFlow.GetContents), false, typeof(int));
            var element = typeof(ConduitFlow.ConduitContents).GetFieldSafe(nameof(ConduitFlow.ConduitContents.element), false);
            var remaining = typeof(ConduitConsumer).GetPropertySafe<float>(nameof(space_remaining_kg), false)?.GetGetMethod();
            var filtered = typeof(FilteredConduitConsumer).GetMethodSafe(nameof(space_remaining_filtered), false, typeof(SimHashes));
            if (content == null || element == null || remaining == null || filtered == null)
                return false;

            int i = instructions.FindIndex(inst => inst.Calls(content));
            if (i == -1 || !instructions[i + 1].IsStloc())
                return false;
            int j = instructions.FindIndex(i, inst => inst.Calls(remaining));
            if (j == -1)
                return false;

            instructions.Insert(j++, instructions[i + 1].GetMatchingLoadInstruction());
            instructions.Insert(j++, new CodeInstruction(OpCodes.Ldfld, element));
            instructions[j].operand = filtered;
            return true;
        }
    }
}
