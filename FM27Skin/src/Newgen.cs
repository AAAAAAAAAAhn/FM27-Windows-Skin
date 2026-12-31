using System;
using Il2CppInterop.Runtime;
using SI.Bindable;
using UnityEngine.UIElements;

namespace FM27Browser
{
    // The picture of a person is asked for by number. People the game has made up itself (young players, some staff) have theirs under another name than real ones.
    public static class Newgen
    {
        public static bool Yes(string said) => string.Equals(said, "true", StringComparison.OrdinalIgnoreCase);
        public static string Picture(long id, bool made) => (made ? "newgen_" : "person_") + id;

        // Whether the person at an address is one of them; follows when the page puts somebody else there. A player in a match (MatchPlayerReference) does not
        // know it himself, only the person behind him does, so both are asked and the one that answers counts.
        public sealed class Flag
        {
            static readonly string[] Ways = { ".Regenerated", ".Person.Regenerated" };
            readonly Bindings.Key[] keys = new Bindings.Key[2]; readonly Bindings.ValueChangedCallback[] calls = new Bindings.ValueChangedCallback[2]; readonly bool[] on = new bool[2]; readonly bool?[] said = new bool?[2];
            public bool Known => said[0] != null || said[1] != null; public bool Made => said[0] ?? said[1] ?? false;
            public void Bind(VisualElement at, string person)
            {
                Free(); for (int i = 0; i < 2; i++)
                {
                    int n = i; calls[n] = DelegateSupport.ConvertDelegate<Bindings.ValueChangedCallback>(new Action<Bindings.Key, SI.Core.TypedValue>((_, t) => { try { said[n] = t != null && !t.IsNull ? Yes(t.AsString()) : (bool?)null; } catch { said[n] = null; } }));
                    var path = BindingPath.Create(person + Ways[n]); keys[n] = BindingUtils.BindWithinScopeIfValid(at, ref path, at, calls[n]); on[n] = keys[n].IsValid();
                }
            }
            public void Free() { for (int i = 0; i < 2; i++) { try { if (on[i]) { var k = keys[i]; BindingUtils.UnbindIfValid(ref k, calls[i]); } } catch { } on[i] = false; said[i] = null; } }
            public override string ToString() => (said[0]?.ToString() ?? "-") + "/" + (said[1]?.ToString() ?? "-");
        }
    }
}
