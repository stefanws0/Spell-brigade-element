namespace SpellBrigadeElements.Game;

using UnityEngine;
using UnityEngine.Bindings;

/// <summary>
/// Shader/VFX property ids. <c>Shader.PropertyToID(string)</c> marshals the name through a helper that's missing from
/// this game's interop, so the native call is made directly with a hand-built span (like <see cref="BundleCalls"/>).
/// </summary>
internal static unsafe class Ids
{
    public static int Of(string name)
    {
        fixed (char* p = name)
        {
            var w = new ManagedSpanWrapper(p, name.Length);
            return Shader.PropertyToID_Injected(ref w);
        }
    }
}
