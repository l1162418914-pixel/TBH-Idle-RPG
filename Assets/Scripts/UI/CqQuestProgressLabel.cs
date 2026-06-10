using TBH.CQ.Gameplay;
using UnityEngine;
using UnityEngine.UI;

namespace TBH.CQ.UI
{
    /// <summary>任务 HUD 进度文案，读取 GameStateService 占位数据。</summary>
    [RequireComponent(typeof(RectTransform))]
    public sealed class CqQuestProgressLabel : MonoBehaviour
    {
        Text _label;

        void Awake() => _label = GetComponentInChildren<Text>();

        void Start() => Refresh();

        public void Refresh()
        {
            if (_label == null)
                return;
            _label.text = GameStateService.Instance != null
                ? GameStateService.Instance.FormatQuestHud()
                : "击败怪物 (254/500)";
        }
    }
}
