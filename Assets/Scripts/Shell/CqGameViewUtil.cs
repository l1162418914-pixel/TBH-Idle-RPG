using UnityEngine;

namespace TBH.CQ.Shell
{
    /// <summary>Play 与 Edit 模式下获取 Game 视图尺寸。</summary>
    public static class CqGameViewUtil
    {
        public static Vector2 GetSize()
        {
            if (Application.isPlaying)
                return new Vector2(Screen.width, Screen.height);

#if UNITY_EDITOR
            return UnityEditor.Handles.GetMainGameViewSize();
#else
            return new Vector2(Screen.width, Screen.height);
#endif
        }
    }
}
