using UnityEngine;
using PeterHan.PLib.UI;
using static STRINGS.UI.UISIDESCREENS.AUTOMATABLE_SIDE_SCREEN;

namespace NoManualDelivery
{
    internal class Automatable2SideScreen : SideScreenContent
    {
        private Automatable2 target;
        private GameObject store;
        private GameObject pikup;

        public override void OnPrefabInit()
        {
            var star = PUITuning.Images.GetSpriteByName("icon_star");
            var Tooltip = ALLOWMANUALBUTTONTOOLTIP.text;
            var TooltipStar = $"{Tooltip}\n{(star == null ? "•" : STRINGS.STAR)} {STRINGS.AUTOMATABLE_TOOLTIP.text}";

            if (gameObject.TryGetComponent(out BoxLayoutGroup baseLayout))
                baseLayout.Params.Alignment = TextAnchor.MiddleLeft;

            var check_size = new Vector2(28f, 26f);
            var cb_store = new PCheckBox("Automatable_Store")
            {
                CheckColor = Instantiate(PUITuning.Colors.ComponentLightStyle),
                CheckSize = check_size,
                Margin = new RectOffset(1, 1, 1, 1),
                ComponentBackColor = PUITuning.Colors.Transparent,
                DynamicSize = true,
                Text = ALLOWMANUALBUTTON.text,
                TextAlignment = TextAnchor.MiddleLeft,
                TextStyle = PUITuning.Fonts.TextDarkStyle,
                ToolTip = ModOptions.Instance.HoldMode.Chores ? TooltipStar : Tooltip,
                OnChecked = OnChecked,
            }.AddOnRealize(realized => store = realized);

            var cb_pikup = new PCheckBox("Automatable_Pikup")
            {
                CheckColor = Instantiate(PUITuning.Colors.ComponentLightStyle),
                CheckSize = check_size,
                Margin = new RectOffset(1, 1, 1, 1),
                ComponentBackColor = PUITuning.Colors.Transparent,
                DynamicSize = true,
                Text = ALLOWMANUALBUTTON.text,
                TextAlignment = TextAnchor.MiddleLeft,
                TextStyle = PUITuning.Fonts.TextDarkStyle,
                ToolTip = ModOptions.Instance.HoldMode.Items ? TooltipStar : Tooltip,
                OnChecked = OnChecked,
            }.AddOnRealize(realized => pikup = realized);

            var color = new Color32(79, 84, 104, 255); // как Automatable
            cb_store.CheckColor.activeColor = color;
            cb_store.CheckColor.hoverColor = color;
            cb_pikup.CheckColor.activeColor = color;
            cb_pikup.CheckColor.hoverColor = color;

            var panel = new PPanel("MainPanel")
            {
                Alignment = TextAnchor.MiddleLeft,
                Direction = PanelDirection.Vertical,
                Margin = new RectOffset(14, 14, 10, 14),
                FlexSize = Vector2.right,
                BackColor = PUITuning.Colors.Transparent,
            }.AddChild(cb_store).AddChild(cb_pikup).AddTo(gameObject);

            foreach (var toggle in new[] { store, pikup })
            {
                if (toggle.TryGetComponent(out MultiToggle multi))
                {
                    var offcet = new Vector2(4f, 2f);
                    multi.states[PCheckBox.STATE_CHECKED].rect_margins = check_size - offcet;
                    multi.states[PCheckBox.STATE_CHECKED].use_rect_margins = true;
                    multi.states[PCheckBox.STATE_PARTIAL].rect_margins = check_size - offcet;
                    multi.states[PCheckBox.STATE_PARTIAL].use_rect_margins = true;
                    if (star != null)
                        multi.states[PCheckBox.STATE_PARTIAL].sprite = star;
                }
            }
            ContentContainer = gameObject;
            base.OnPrefabInit();
            UpdateScreen();
        }

        private void UpdateScreen()
        {
            if (target != null && store != null && pikup != null)
            {
                int state = target.GetAutomationOnly() ? PCheckBox.STATE_UNCHECKED
                    : (target.GetAutomationHoldStore() ? PCheckBox.STATE_PARTIAL : PCheckBox.STATE_CHECKED);
                PCheckBox.SetCheckState(store, state);
                store.GetComponentInChildren<LocText>().text = target.allowPikupInUI ? STRINGS.ALLOWMANUALSTORE.text : ALLOWMANUALBUTTON.text;
                store.SetActive(target.allowStoreInUI);

                state = target.GetAutomationPikup() ? PCheckBox.STATE_UNCHECKED
                    : (target.GetAutomationHoldPikup() ? PCheckBox.STATE_PARTIAL : PCheckBox.STATE_CHECKED);
                PCheckBox.SetCheckState(pikup, state);
                pikup.GetComponentInChildren<LocText>().text = target.allowStoreInUI ? STRINGS.ALLOWMANUALPIKUP.text : ALLOWMANUALBUTTON.text;
                pikup.SetActive(target.allowPikupInUI);
            }
        }

        private void OnChecked(GameObject go, int state)
        {
            if (target != null)
            {
                bool is_store = go == store;
                bool allow_hold = is_store ? ModOptions.Instance.HoldMode.Chores : ModOptions.Instance.HoldMode.Items;
                state++;
                if (state > (allow_hold ? PCheckBox.STATE_PARTIAL : PCheckBox.STATE_CHECKED))
                    state = PCheckBox.STATE_UNCHECKED;
                if (is_store)
                    target.SetAutomationStore(state == PCheckBox.STATE_UNCHECKED, state == PCheckBox.STATE_PARTIAL);
                else
                    target.SetAutomationPikup(state == PCheckBox.STATE_UNCHECKED, state == PCheckBox.STATE_PARTIAL);
                PCheckBox.SetCheckState(go, state);
                KFMOD.PlayUISound(WidgetSoundPlayer.getSoundPath(ToggleSoundPlayer.default_values[state]));
            }
        }

        public override bool IsValidForTarget(GameObject target)
        {
            return target.TryGetComponent(out Automatable2 automatable) && automatable.ShowInUI;
        }

        public override void SetTarget(GameObject target)
        {
            this.target = target?.GetComponent<Automatable2>();
            UpdateScreen();
        }

        public override void ClearTarget() => target = null;
        public override int GetSideScreenSortOrder() => -10;
        public override string GetTitle() => TITLE.text;
    }
}
