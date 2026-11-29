namespace SpellBrigadeElements.Game;

using System;
using UnityEngine;
using UnityEngine.Bindings;
using Object = UnityEngine.Object;

/// <summary>
/// Unity 6 passes strings to native code as a ManagedSpanWrapper. The game's generated interop builds that wrapper
/// through Il2CppSystem.ReadOnlySpan.GetPinnableReference, which doesn't exist in the interop mscorlib, so every
/// AssetBundle call that takes a string (LoadFromFile, LoadFromMemory, LoadAsset) throws MissingMethodException.
/// These helpers build the wrapper from a pinned .NET string and call Unity's native entry points directly.
/// </summary>
internal static unsafe class BundleCalls
{
    public static AssetBundle? LoadFromFile(string path)
    {
        fixed (char* p = path)
        {
            var w = new ManagedSpanWrapper(p, path.Length);
            var h = AssetBundle.LoadFromFile_Internal_Injected(ref w, 0u, 0ul);
            return h == IntPtr.Zero ? null : Unmarshal.UnmarshalUnityObject<AssetBundle>(h);
        }
    }

    public static Object? LoadAsset(AssetBundle bundle, string name, Il2CppSystem.Type type)
    {
        var self = Object.MarshalledUnityObject.MarshalNotNull(bundle);
        if (self == IntPtr.Zero) return null;
        fixed (char* p = name)
        {
            var w = new ManagedSpanWrapper(p, name.Length);
            var h = AssetBundle.LoadAsset_Internal_Injected(self, ref w, type);
            return h == IntPtr.Zero ? null : Unmarshal.UnmarshalUnityObject<Object>(h);
        }
    }
}
