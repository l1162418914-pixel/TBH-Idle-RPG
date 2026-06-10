using System.Collections.Generic;
using UnityEngine;

namespace TBH.CQ.Shell
{
    /// <summary>固定可点 UI。对标 Godot 组 shell_interactive。</summary>
    public sealed class ShellInteractive : MonoBehaviour
    {
        static readonly List<ShellInteractive> Registry = new();
        public static IReadOnlyList<ShellInteractive> All => Registry;

        void OnEnable() => Registry.Add(this);
        void OnDisable() => Registry.Remove(this);
    }

    /// <summary>必须可点 UI（弹窗标题栏等）。对标 shell_force_interactive。</summary>
    public sealed class ShellForceInteractive : MonoBehaviour
    {
        static readonly List<ShellForceInteractive> Registry = new();
        public static IReadOnlyList<ShellForceInteractive> All => Registry;

        void OnEnable() => Registry.Add(this);
        void OnDisable() => Registry.Remove(this);
    }
}
