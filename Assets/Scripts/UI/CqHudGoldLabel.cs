using TBH.CQ.Gameplay;
using TBH.CQ.Shell;
using UnityEngine;
using UnityEngine.UI;

namespace TBH.CQ.UI
{
    /// <summary>右下角 HUD 金币占位显示。</summary>
    [RequireComponent(typeof(RectTransform))]
    public sealed class CqHudGoldLabel : MonoBehaviour
    {
        Text _label;

        void Awake()
        {
            _label = GetComponentInChildren<Text>();
            if (GetComponent<ShellForceInteractive>() == null)
                gameObject.AddComponent<ShellForceInteractive>();
        }

        void Start() => Refresh();

        public void Refresh()
        {
            if (_label == null)
                return;
            var gold = GameStateService.Instance != null
                ? GameStateService.Instance.FormatGold()
                : "12,345";
            _label.text = $"💰 {gold}";
        }
    }
}
