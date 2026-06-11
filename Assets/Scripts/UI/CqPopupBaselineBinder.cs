using TBH.CQ.Gameplay;
using TBH.CQ.Interaction;
using TBH.CQ.Shell;
using UnityEngine;
using UnityEngine.UI;

namespace TBH.CQ.UI
{
    /// <summary>基础版弹窗占位：槽位、升级/英雄底部按钮。</summary>
    public static class CqPopupBaselineBinder
    {
        static readonly string[] BuildingSlotLabels = { "装备", "材料", "技能", "空" };
        static readonly string[] HeroFooterLabels = { "详情", "操作" };

        public static void Apply(CqPopupBuilder.Built ui, CqPickable pickable, CqPopupStyle style)
        {
            if (ui == null || pickable == null)
                return;

            if (style == CqPopupStyle.LargeLeft)
                ApplyBuilding(ui, pickable);
            else
                BindHeroFooter(ui, pickable);
        }

        static void ApplyBuilding(CqPopupBuilder.Built ui, CqPickable pickable)
        {
            ApplyBuildingSlots(ui, pickable);
            BindBuildingUpgrade(ui, pickable);
        }

        static void ApplyBuildingSlots(CqPopupBuilder.Built ui, CqPickable pickable)
        {
            if (ui.SlotCells == null || ui.SlotCells.Length == 0)
                return;

            for (var i = 0; i < ui.SlotCells.Length; i++)
            {
                var cell = ui.SlotCells[i];
                if (cell == null)
                    continue;
                var label = cell.GetComponentInChildren<Text>();
                if (label != null)
                {
                    if (pickable.ContentId == "training" && CqModules.IdleSlowChain && i == 0)
                        label.text = "慢训";
                    else
                        label.text = i < BuildingSlotLabels.Length ? BuildingSlotLabels[i] : "槽位";
                }
            }
        }

        static void BindBuildingUpgrade(CqPopupBuilder.Built ui, CqPickable pickable)
        {
            if (ui.FooterButtons == null || ui.FooterButtons.Length == 0)
                return;

            var btn = ui.FooterButtons[0];
            btn.onClick.RemoveAllListeners();
            btn.onClick.AddListener(() =>
            {
                var ok = BuildingService.Instance?.TryUpgrade(pickable.ContentId) ?? false;
                if (ok)
                    FlashUpgradeOk(btn);
            });
        }

        static void FlashUpgradeOk(Button btn)
        {
            if (btn == null)
                return;
            var img = btn.GetComponent<Image>();
            if (img == null)
                return;
            img.color = new Color(0.25f, 0.55f, 0.32f, 1f);
        }

        static void BindHeroFooter(CqPopupBuilder.Built ui, CqPickable pickable)
        {
            if (ui.FooterButtons == null)
                return;

            for (var i = 0; i < ui.FooterButtons.Length; i++)
            {
                var btn = ui.FooterButtons[i];
                if (btn == null)
                    continue;

                var idx = i;
                var label = idx < HeroFooterLabels.Length ? HeroFooterLabels[idx] : $"Btn{idx}";
                btn.onClick.RemoveAllListeners();
                btn.onClick.AddListener(() => OnHeroFooter(pickable, idx, label));
            }
        }

        static void OnHeroFooter(CqPickable pickable, int index, string label)
        {
            CqStandaloneDiag.Write($"[HeroPopup] {label} {pickable.ContentId} (stub)");
            HeroService.Instance?.OnFooterAction(pickable.ContentId, index);
        }

        public static bool TryInvokeBuildingSlot(CqPopupBuilder.Built ui, CqPickable pickable, Vector2 screenPos)
        {
            if (ui?.SlotCells == null || pickable == null)
                return false;

            for (var i = 0; i < ui.SlotCells.Length; i++)
            {
                var cell = ui.SlotCells[i];
                if (cell == null)
                    continue;
                var rt = cell.rectTransform;
                if (!RectTransformUtility.RectangleContainsScreenPoint(rt, screenPos, null))
                    continue;

                BuildingService.Instance?.OnSlotClicked(pickable.ContentId, i);
                FlashCell(cell);
                return true;
            }

            return false;
        }

        static void FlashCell(Image cell)
        {
            if (cell == null)
                return;
            cell.color = new Color(0.35f, 0.42f, 0.52f, 1f);
        }
    }
}
