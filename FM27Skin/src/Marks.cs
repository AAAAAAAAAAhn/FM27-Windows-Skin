using System;
using System.Collections.Generic;
using System.Linq;
using Il2CppInterop.Runtime;
using SI.Bindable;
using SI.Bindable.Events;
using UnityEngine;

namespace FM27Browser
{
    // The game keeps a list of every screen that can be a bookmark, with its name, picture and the event that opens it.
    // The start menu shows the ones below, in this order, and the search finds the others too.
    public static class Marks
    {
        public class Place { public string Title, Icon; public uint Uid; public UnityEngine.AddressableAssets.AssetReferenceT<PanelID> Panel, Main; public OpenPanelEventContext Event; public bool Chosen, Sub; }
        // By number, so it holds in every language of the game. The names are those of the pictures.
        public static readonly Dictionary<uint, string> Drawn = new Dictionary<uint, string> { [3720559105] = "news", [3199626752] = "msg", [1381513472] = "first", [2263778048] = "setpiece", [1204137728] = "staff", [4045698048] = "youth", [837367296] = "fixtures", [3285910016] = "hierarchy", [575271936] = "groups", [1331635968] = "medical", [3173313024] = "players", [1361953024] = "transfers", [811968000] = "shortlist", [3145537024] = "budget", [3400157696] = "staffsearch", [221703168] = "stafftransfers", [5585921] = "finances", [3574631936] = "competitions", [2384599296] = "data", [2362315008] = "vision" };
        public static readonly uint[] Wanted = Drawn.Keys.ToArray();
        static GameWorldTabsAndBookmarksModule module; static float next; static List<Place> list = new List<Place>();

        static GameWorldTabsAndBookmarksModule Module()
        {
            if (module != null && module.m_possibleBookmarks != null) return module; module = null;
            foreach (var o in Resources.FindObjectsOfTypeAll(Il2CppType.Of<GameWorldTabsAndBookmarksModule>())) { var m = o.TryCast<GameWorldTabsAndBookmarksModule>(); if (m != null && m.m_possibleBookmarks != null) { module = m; break; } }
            return module;
        }
        public static List<Place> All()
        {
            float now = Time.realtimeSinceStartup; if (now < next) return list; next = now + 4f;
            var m = Module(); if (m == null) { list = new List<Place>(); return list; }
            var r = new List<Place>(); var b = m.m_possibleBookmarks.Bookmarks;
            for (int i = 0; b != null && i < b.Count; i++)
            {
                var x = b[i]; if (x == null) continue; string t = x.BookmarkText; if (string.IsNullOrWhiteSpace(t) || r.Exists(y => y.Uid == x.PanelUID)) continue;
                r.Add(new Place { Title = t.Trim(), Icon = x.IconStyle, Uid = x.PanelUID, Panel = x.PanelIDRef, Main = x.MainPanelIDRef, Event = x.OpenEvent, Chosen = x.IsSelected });
            }
            var map = m.m_mainNavigationMap;
            if (map != null && map.m_map != null) foreach (uint uid in Wanted) if (!r.Exists(y => y.Uid == uid)) foreach (var tab in map.m_map) { var l = tab == null ? null : tab.PanelSubTabsList; if (l != null && l.SubMenus != null) foreach (var e in l.SubMenus) Under(e, uid, r); }
            return list = r;
        }
        public static void Open(Place p)
        {
            var m = Module(); if (m == null) return;
            if (p.Sub) { m.SendPanelOpenEvent(p.Event); return; }
            var e = new FM.UI.OpenBookmarkEvent(); e._BookmarkPanelID_k__BackingField = p.Panel; e._MainTabPanelID_k__BackingField = p.Main; m.OnOpenBookmarkEvent(e);
        }
        static void Sub(System.Text.StringBuilder sb, SIDropdownElement<PanelSubtabInfo> e, string pad)
        {
            var x = e.PropertyValue; if (x != null) sb.AppendLine(pad + x.PanelUID + " [" + x.TranslationString + "] " + x.PanelIDRef?.AssetGUID + " ev=" + (x.OpenEvent != null));
            var c = e.ChildList; if (c != null) foreach (var k in c) Sub(sb, k, pad + "  ");
        }
        // Some screens are not among the bookmarks but stand in the menus of the game; those are taken from there.
        static void Under(SIDropdownElement<PanelSubtabInfo> e, uint uid, List<Place> into)
        {
            var x = e.PropertyValue; if (x != null && x.PanelUID == uid && x.OpenEvent != null && !into.Exists(y => y.Uid == uid)) { string t = x.TranslationString; if (!string.IsNullOrWhiteSpace(t)) into.Add(new Place { Title = t.Trim(), Uid = uid, Event = x.OpenEvent, Sub = true }); }
            var c = e.ChildList; if (c != null) foreach (var k in c) Under(k, uid, into);
        }
        // Opens a page of the game's menus by its number, which is the same in every language.
        public static bool Page(uint uid) { var r = new List<Place>(); var m = Module(); var map = m?.m_mainNavigationMap; if (map == null || map.m_map == null) return false; foreach (var t in map.m_map) { var l = t?.PanelSubTabsList; if (l != null && l.SubMenus != null) foreach (var e in l.SubMenus) Under(e, uid, r); } if (r.Count == 0) return false; m.SendPanelOpenEvent(r[0].Event); return true; }
        // Development only: opens an entry of the game's menus by its title, "main title > entry" or the entry alone.
        public static string OpenSub(string title)
        {
            var m = Module(); var map = m?.m_mainNavigationMap; if (map == null || map.m_map == null) return "no menu"; PanelSubtabInfo hit = null;
            void In(SIDropdownElement<PanelSubtabInfo> e) { var x = e.PropertyValue; if (hit == null && x != null && x.OpenEvent != null && (x.TranslationString ?? "").Trim() == title) hit = x; var c = e.ChildList; if (c != null) foreach (var k in c) In(k); }
            foreach (var t in map.m_map) { var l = t.PanelSubTabsList; if (l != null && l.SubMenus != null) foreach (var e in l.SubMenus) In(e); }
            if (hit == null) return "no entry"; m.SendPanelOpenEvent(hit.OpenEvent); return "opened";
        }
        public static string Dump()
        {
            next = 0; var sb = new System.Text.StringBuilder(); foreach (var p in All()) sb.AppendLine("B " + p.Uid + " [" + p.Title + "] " + p.Icon + " chosen=" + p.Chosen + " panel=" + p.Panel?.AssetGUID + " main=" + p.Main?.AssetGUID + " ev=" + (p.Event != null));
            var m = Module(); if (m == null) return "no module"; var map = m.m_mainNavigationMap; if (map != null && map.m_map != null) foreach (var t in map.m_map) { sb.AppendLine("T " + t.PanelRef?.AssetGUID + " " + t.DisplayValue.ToString()); var l = t.PanelSubTabsList; if (l != null && l.SubMenus != null) foreach (var e in l.SubMenus) Sub(sb, e, "  "); }
            return sb.ToString();
        }
    }
}