using UnityEngine;

namespace TBH.CQ.Platform
{
    /// <summary>每帧一次 Win32 鼠标边沿，供 CqStripInput / MapPan 共用。</summary>
    [DefaultExecutionOrder(-15)]
    public sealed class CqMousePoll : MonoBehaviour
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Bootstrap()
        {
            if (FindObjectOfType<CqMousePoll>() != null)
                return;
            var go = new GameObject(nameof(CqMousePoll));
            DontDestroyOnLoad(go);
            go.AddComponent<CqMousePoll>();
        }

        void Update()
        {
            WinMouseInput.PollEdges();
            WinMouseInput.PollWheel();
        }
    }
}
