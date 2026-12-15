using KSerialization;
using UnityEngine;

namespace NoManualDelivery
{
    [SerializationConfig(MemberSerialization.OptIn)]
    public class Automatable2 : Automatable
    {
        [Serialize]
        [SerializeField]
        private bool automationPikup = false;    // разрешить "подбор"

        [Serialize]
        [SerializeField]
        private bool automationHold = true;      // "умный" режим для доставки

        [Serialize]
        [SerializeField]
        private bool automationHoldPikup = true; // "умный" режим для подбора

        [SerializeField]
        public bool allowStoreInUI = true;

        [SerializeField]
        public bool allowPikupInUI = false;

        public System.Func<Automatable2, bool> showInUIcb; // показывать УИ

        public bool ShowInUI => showInUIcb == null || showInUIcb(this);

        public override void OnPrefabInit()
        {
            SetAutomationOnly(false);
            hOnCopySettings = Subscribe((int)GameHashes.CopySettings, OnCopySettingsDelegate, this);
        }

        public override void OnSpawn()
        {
            base.OnSpawn();
            if (allowStoreInUI)
                SetAutomationStore(GetAutomationOnly(), automationHold);
            else
                SetAutomationStore(false, false);
            if (allowPikupInUI)
                SetAutomationPikup(GetAutomationPikup(), automationHoldPikup);
            else
                SetAutomationPikup(false, false);
        }

        public override void OnCleanUp()
        {
            Unsubscribe(ref hOnCopySettings);
            base.OnCleanUp();
        }

        private int hOnCopySettings;
        private static new readonly System.Action<object, object> OnCopySettingsDelegate = (cmp, data) => ((Automatable2)cmp).OnCopySettings(data);
        private new void OnCopySettings(object data)
        {
            if (((GameObject)data).TryGetComponent(out Automatable automatable))
            {
                if (automatable is Automatable2 other)
                {
                    SetAutomationStore(other.GetAutomationOnly(), other.GetAutomationHoldStore());
                    SetAutomationPikup(other.GetAutomationPikup(), other.GetAutomationHoldPikup());
                }
                else
                    SetAutomationStore(automatable.GetAutomationOnly(), false);
            }
        }

        public void SetAutomationStore(bool only, bool hold)
        {
            SetAutomationOnly(only);
            automationHold = !only && hold && ModOptions.Instance.HoldMode.Chores;
        }
        public bool GetAutomationPikup() => automationPikup;
        public void SetAutomationPikup(bool only) => automationPikup = only;
        public void SetAutomationPikup(bool only, bool hold)
        {
            automationPikup = only;
            automationHoldPikup = !only && hold && ModOptions.Instance.HoldMode.Items;
        }
        public bool GetAutomationHoldStore() => automationHold;
        public bool GetAutomationHoldPikup() => automationHoldPikup;
    }
}
