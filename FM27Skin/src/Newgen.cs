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

        // Whether the person at an address is one of them; follows when the page puts somebody else there.
        public sealed class Flag
        {
            Bindings.Key key; Bindings.ValueChangedCallback call; bool on; public bool Known, Made;
            public void Bind(VisualElement at, string person)
            {
                Free(); call = DelegateSupport.ConvertDelegate<Bindings.ValueChangedCallback>(new Action<Bindings.Key, SI.Core.TypedValue>((_, t) => { try { Known = t != null && !t.IsNull; Made = Known && Yes(t.AsString()); } catch { Known = Made = false; } }));
                var path = BindingPath.Create(person + ".Regenerated"); key = BindingUtils.BindWithinScopeIfValid(at, ref path, at, call); on = key.IsValid();
            }
            public void Free() { try { if (on) { var k = key; BindingUtils.UnbindIfValid(ref k, call); } } catch { } on = Known = Made = false; }
        }
    }
}
