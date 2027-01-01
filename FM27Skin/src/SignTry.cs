using UnityEngine; using UnityEngine.UIElements;
namespace FM27Browser
{
    // For checking only: puts the sign of a goal of any competition on the screen of a match, in the place where the game shows its own. "sign EPL", "sign UCL", ...; "sign -" takes it away.
    static class SignTry
    {
        static VisualElement own;
        // The pieces a sign is made of: loaded this way the game leaves a text "Unknown Template: 'name'" where each belongs.
        static readonly System.Collections.Generic.Dictionary<string, string> pieces = new System.Collections.Generic.Dictionary<string, string> { { "ClubIcon", "9947ca486d6d8c7478a50294c6151796" }, { "TeamIcon24px", "3d16f4ed68aaefd46a59beaafd3e2066" }, { "ClubCorners", "dbcd918e15a5ab745be3fbb7d629c5c6" }, { "EFL_PlayerRow", "46f0b78c40f679e4f9afcd38f2c71466" }, { "EFL_ClubIconBlock", "f953ded8386865c4ca06ae9dcee9fcda" }, { "LowerThirdItemTemplate_FIFAWorldCup", "a513b12ed92fa984f9bbaf1677acf684" }, { "LowerThirdInfoTemplate-FIFA_WorldCup", "0527d506f00280344a497ff080f216ad" } };
        static VisualTreeAsset Load(string id) => UnityEngine.AddressableAssets.Addressables.LoadAssetAsync<VisualTreeAsset>((Il2CppSystem.Object)(Il2CppSystem.String)id).WaitForCompletion();
        static int Pieces(VisualElement e, int deep)
        {
            int n = 0; for (int i = 0; i < e.hierarchy.childCount; i++)
            {
                var c = e.hierarchy[i]; string s = c.TryCast<Label>()?.text; if (s != null && s.StartsWith("Unknown Template")) { var q = s.Split((char)39); if (q.Length > 1 && pieces.TryGetValue(q[1], out string id)) { var a = Load(id); if (a != null) { c.RemoveFromHierarchy(); e.Add(c = a.Instantiate()); n++; i--; if (deep > 0) n += Pieces(c, deep - 1); continue; } } else { c.style.display = DisplayStyle.None; continue; } }
                n += Pieces(c, deep);
            }
            return n;
        }
        public static string Run(string a)
        {
            if (own != null) { own.RemoveFromHierarchy(); own = null; } GoalFace.Tried = null; var at = Live.At; if (at == null) return "no match"; if (a == "-") return "gone"; string id = GoalFace.Named(a); if (id == null) return "no such sign";
            var asset = Load(id); if (asset == null) return "not loaded";
            own = new VisualElement { pickingMode = PickingMode.Ignore }; var s = own.style; s.position = Position.Absolute; s.left = 0; s.right = 0; s.top = 420; s.alignItems = Align.Center; var e = asset.Instantiate(); e.name = id; int n = Pieces(e, 4); own.Add(e); at.Add(own); own.BringToFront(); GoalFace.Tried = own; return "put " + asset.name + " pieces " + n;
        }
    }
}
