using System.Collections;
using TBH.CQ.Gameplay;
using TBH.CQ.Shell;
using UnityEngine;
using UnityEngine.UI;

namespace TBH.CQ.UI
{
    /// <summary>任务 HUD 点击入口。基础版打开占位任务面板。</summary>
    [RequireComponent(typeof(RectTransform))]
    public sealed class CqQuestHudClick : MonoBehaviour
    {
        static readonly Color NormalColor = new(0.08f, 0.08f, 0.1f, 0.92f);
        static readonly Color FlashColor = new(0.18f, 0.28f, 0.42f, 0.98f);

        RectTransform _rt;
        Image _bg;
        Coroutine _flash;

        void Awake()
        {
            _rt = GetComponent<RectTransform>();
            _bg = GetComponent<Image>();
            if (GetComponent<ShellForceInteractive>() == null)
                gameObject.AddComponent<ShellForceInteractive>();
        }

        public bool ContainsScreenPoint(Vector2 screenPos) =>
            _rt != null &&
            _rt.gameObject.activeInHierarchy &&
            RectTransformUtility.RectangleContainsScreenPoint(_rt, screenPos, null);

        public void OnClicked()
        {
            CqStandaloneDiag.Write("[QuestHud] click");
            QuestService.Instance?.OpenPanel();
            if (_bg != null)
            {
                if (_flash != null)
                    StopCoroutine(_flash);
                _flash = StartCoroutine(FlashOnce());
            }
        }

        IEnumerator FlashOnce()
        {
            _bg.color = FlashColor;
            yield return new WaitForSecondsRealtime(0.12f);
            _bg.color = NormalColor;
            _flash = null;
        }
    }
}
