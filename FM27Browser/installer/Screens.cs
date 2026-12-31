using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;

// What is changed in the game's screens: the same as FM27Native\template.py and patch.py, where each change is explained. A change is tried out there first and then
// written here; build-installer.ps1 compares the files both make and stops when they differ.
class Template
{
    public const int Is_ = 2, AtLeast = 3; const string When0 = "d52cf0b2ba55c764b9ecda52092aa257", TextFunction = "aeb3536b8c3b6e64b8690d740a14587c"; const string Path0 = "SI.VisualScripting.GenericVisualArg`1[SI.Bindable.BindingPath]";
    readonly Bundle b; readonly Obj o; readonly string name; readonly Fields v; public readonly List<Ref> Refs; public readonly Dictionary<long, Ref> By = new Dictionary<long, Ref>();
    public Template(Bundle b, string name, Obj at = null)
    {
        var found = at != null ? new List<Obj> { at } : b.Objects.Where(x => b.Name(x) == name).ToList(); if (found.Count != 1) throw new Bad(name + ": " + found.Count);
        this.b = b; o = found[0]; this.name = name; v = b.Open(o); Refs = (List<Ref>)v["references"]; foreach (var r in Refs) By[r.Id] = r;
    }
    public static byte[] Arg(string kind, params byte[][] body) { var k = B.Raw.GetBytes(kind); var x = B.Join(new[] { (byte)k.Length }, k, B.Join(body)); return B.Join(B.I32(x.Length), x); }
    public static byte[] Word(string s) { var x = Encoding.UTF8.GetBytes(s); if (x.Length > 127) throw new Bad("long word"); return B.Join(new[] { (byte)x.Length }, x); }
    public static byte[] PathArg(string path) { return Arg(Path0, new byte[] { 1 }, Word(path)); }
    static byte[] Written(string form, string path, string kind, string second = null)
    {
        var one = new byte[] { 1 }; Func<string, string, byte[]> value = (p, n) => B.Join(one, Word(p), one, Word(n), one, Word(kind), new byte[] { 0 });
        return B.Join(new byte[] { 2 }, Arg("SI.VisualScripting.StringVisualArg", one, Word(form)), Arg("SI.VisualScripting.StructListVisualArg`1[SI.Bindable.TranslationArg]", new byte[] { (byte)(second == null ? 1 : 2) }, value(path, "1"), second == null ? new byte[0] : value(second, "2")));
    }
    static bool Element(Ref r) { return r.K[0] == "VisualElementAsset" || r.K[0] == "TemplateAsset"; }
    static long Own(Ref r) { return r.V.In("m_SerializedData").Id; }
    public static List<object> Names(params string[] s) { return s.Cast<object>().ToList(); }
    public Ref Data(string n)
    {
        var f = Refs.Where(r => r.V != null && r.K[0].EndsWith("/UxmlSerializedData") && r.V.Any(k => k.N == "name" && k.V is string && (string)k.V == n)).ToList(); if (f.Count != 1) throw new Bad(name + "/" + n + ": " + f.Count);
        return Refs.First(r => Element(r) && Own(r) == f[0].Id);
    }
    public static bool Is(Ref r, string full) { return r.K[0] == "VisualElementAsset" && (string)r.V["m_FullTypeName"] == full; }
    public Ref Kind(string full) { return Refs.First(r => Is(r, full) && Own(r) > 0); }
    public Ref Alias(string a) { return Refs.First(r => r.K[0] == "TemplateAsset" && (string)r.V["m_TemplateAlias"] == a); }
    public Fields Values(Ref e) { return By[Own(e)].V; }
    public Ref Kid(Ref e, int i) { return By[((Fields)e.V.List("m_Children")[i]).Id]; }
    public Ref Add(Ref parent, string full, string called, List<object> classes, Ref before = null, Template from = null, string shown = null, Ref like = null)
    {
        var there = from ?? this; like = like ?? there.Kind(full); var own = there.By[Own(like)]; long at = By.Keys.Max() + 1; int key = (int)(B.Crc(B.Raw.GetBytes(name + "/" + called)) & 0x7fffffff);
        if (Refs.Any(r => (Element(r) || r.K[0] == "UxmlObjectAsset") && B.Num(r.V["m_Id"]) == key)) throw new Bad("number taken: " + called);
        var a = (Fields)B.Copy(like.V); var d = (Fields)B.Copy(own.V);
        a["m_Id"] = B.I32(key); a["m_Parent"] = Fields.Rid(parent.Id); a["m_Children"] = new List<object>(); a["m_RuleIndex"] = B.I32(-1); a["m_Properties"] = new List<object>(); a["m_Classes"] = new List<object>(classes); a["m_SerializedData"] = Fields.Rid(at + 1);
        d["uxmlAssetId"] = B.I32(key); d["name"] = shown ?? called; d["name_UxmlAttributeFlags"] = new byte[] { 1 };
        var x = new Ref { Id = at, K = like.K, V = a }; var y = new Ref { Id = at + 1, K = own.K, V = d }; Refs.Add(x); Refs.Add(y); By[x.Id] = x; By[y.Id] = y;
        var kids = parent.V.List("m_Children"); int i = before == null ? kids.Count : kids.FindIndex(k => ((Fields)k).Id == before.Id); if (i < 0) throw new Bad("place of " + called); kids.Insert(i, Fields.Rid(at)); return x;
    }
    public Ref Of(long id) { return By[id]; }
    public Ref Box(Ref parent, string called, List<object> classes = null, Ref before = null) { return Add(parent, "UnityEngine.UIElements.VisualElement", called, classes ?? new List<object>(), before); }
    void Use(Template donor, string alias)
    {
        var mine = v.List("m_Usings"); Func<object, string> a = u => (string)((Fields)u)["alias"]; if (mine.Any(u => a(u) == alias)) return;
        mine.Add(B.Copy(donor.v.List("m_Usings").First(u => a(u) == alias))); var sorted = mine.OrderBy(a, StringComparer.Ordinal).ToList(); mine.Clear(); mine.AddRange(sorted);
    }
    public Ref Picture(Ref parent, string called, string path, Template faces, Ref before = null)
    {
        var e = Add(parent, "SI.Bindable.BindingRemapper", called, new List<object>(), before, faces); var m = Values(e).List("Mappings"); if (m.Count != 1 || (string)((Fields)m[0])["from"] != "person") throw new Bad("picture"); ((Fields)m[0]).In("to")["m_path"] = path;
        Use(faces, "PersonPicture"); Add(e, "", called + "Picture", new List<object>(), null, faces, "PersonPicture", faces.Alias("PersonPicture")); return e;
    }
    public Ref Badge(Ref parent, string called, string path, Template donor)
    {
        var e = Add(parent, "SI.Bindable.BindingRemapper", called, new List<object>(), null, donor); var m = Values(e).List("Mappings").Cast<Fields>().ToList(); if (string.Join(",", m.Select(x => (string)x["from"]).OrderBy(x => x, StringComparer.Ordinal)) != "minValue,propertyValue") throw new Bad("badge");
        foreach (var x in m) x.In("to")["m_path"] = path; Use(donor, "AttributeBadge"); Add(e, "", called + "Badge", new List<object>(), null, donor, "AttributeBadge", donor.Alias("AttributeBadge")); return e;
    }
    public void Move(Ref e, Ref to) { By[e.V.In("m_Parent").Id].V.List("m_Children").RemoveAll(k => ((Fields)k).Id == e.Id); e.V["m_Parent"] = Fields.Rid(to.Id); to.V.List("m_Children").Add(Fields.Rid(e.Id)); }
    public Ref Text(Ref parent, string called, List<object> classes, string form = null, string path = null, string kind = null, Template from = null, string second = null)
    {
        var e = Add(parent, "SI.Bindable.SIText", called, classes, null, from); var d = Values(e); d["DebugDisplay"] = ""; d["TextBinding_UxmlAttributeFlags"] = new byte[] { 1 }; var t = d.In("TextBinding"); var f = t.In("m_visualFunction");
        t["m_kind"] = B.I32(form != null ? 2 : 1); t.In("m_direct")["Path"] = new Fields { new KV("m_path", form != null ? "" : path) }; f.In("m_target")["m_guid"] = form != null ? TextFunction : "";
        f.In("m_inputs").In("m_variable")["m_argumentBytes"] = form != null ? Written(form, path ?? "Person.Height", kind ?? "number", second) : new byte[0]; return e;
    }
    public Ref When(Ref parent, string called, List<object> classes, string path, int how, int number, Ref like, Template donor)
    {
        var e = Add(parent, "", called, classes, null, donor, null, like); var d = Values(e); d["pickingMode"] = B.I32(1); d["InvertDirectBinding"] = new byte[] { 0 }; d["StyleClassToApplyOnVisible"] = ""; var t = d.In("Binding"); var f = t.In("m_visualFunction");
        t["m_kind"] = B.I32(2); t.In("m_direct")["Path"] = new Fields { new KV("m_path", "") }; f.In("m_target")["m_guid"] = When0;
        f.In("m_inputs").In("m_variable")["m_argumentBytes"] = B.Join(new byte[] { 4 }, Arg("SI.VisualScripting.EnumVisualArg`1[SI.VisualScripting.GeneralVisualFunction+ComparisonOperator]", B.I32(how)), Arg("SI.VisualScripting.Int32VisualArg", B.I32(number)), Arg("SI.Bindable.BindingKeyVisualArg", new byte[] { 0 }), PathArg(path)); return e;
    }
    public void Done() { b.Close(o, v); }
}

class Screens
{
    public static readonly string[] Work = { "gameworld", "global", "tiles", "letters" };
    public static string FileOf(string k) { return k == "tiles" ? "ui-tileslayouts_assets_all.bundle" : k == "letters" ? "initscene-assets_assets_all.bundle" : "ui-visualtreeassets_assets_" + k + "visualtreeassetpreload.bundle"; }
    // Makes the changed files out of those in one folder and puts them into another.
    public static void Build(string old, string to)
    {
        var s = new Screens(old);
        foreach (string k in Work)
        {
            var b = s.all[k]; Action<Bundle>[] work = k == "gameworld" ? new Action<Bundle>[] { s.Feet, s.Chart, s.Words, s.More, s.Money, s.Pitch, s.Shirts, s.Pictured, s.Numbers, s.Subjects, s.Tired, s.Beside } : k == "global" ? new Action<Bundle>[] { s.Names, s.State, s.Term, s.Shirts, s.Pictured, s.Beside, s.Unplated } : k == "tiles" ? new Action<Bundle>[] { s.Still } : new Action<Bundle>[] { s.Ink };
            foreach (var w in work) w(b); string p = Path.Combine(to, FileOf(k)); b.Save(p);
            var c = new Bundle(p); if (c.Objects.Count != b.Objects.Count) throw new Bad("check of " + k);
            for (int i = 0; i < c.Objects.Count; i++) { var x = c.Objects[i]; var is_ = c.Get(x); if (x.Id != b.Objects[i].Id || !B.Same(is_, b.Get(b.Objects[i])) || b.New.ContainsKey(x.Id) && !B.Same(is_, c.Pack(x, c.Open(x)))) throw new Bad("check of " + k); }
        }
    }
    // The tiles below the attributes keep their least width: see patch.py.
    static readonly string[] StillIn = new[] { "Large", "Standard", "Small" }.Select(n => "PlayerReportOverviewComposition-" + n).ToArray();
    void Still(Bundle b)
    {
        foreach (string n in StillIn)
        {
            var o = b.Objects.First(x => b.Name(x) == n); var v = b.Open(o);
            foreach (Fields c in v.List("m_gridComponents")) if ((string)c["m_elementID"] != "PlayerAttributesBlock") 
                {
                    string id = (string)c["m_elementID"]; c.In("m_maxSize")["x"] = c.In("m_minSize")["x"]; c.In("m_maxSize")["y"] = B.I32(n == StillIn[0] ? 3 : 2);
                    if (n == StillIn[2] && (id == "PlayerSeasonStats" || id == "CareerStats")) c.In("m_location")["x"] = B.I32(id == "CareerStats" ? 6 : 8);
                }
            b.Close(o, v);
        }
    }
    public static bool Stands(Bundle b) { return b.Objects.Where(o => b.Name(o) == StillIn[0]).Any(o => b.Open(o).List("m_gridComponents").Any(c => B.Num(((Fields)c).In("m_maxSize")["x"]) == 2)); }
    readonly Dictionary<string, Bundle> all = new Dictionary<string, Bundle>(); Dictionary<string, List<string>> known;
    Screens(string old) { foreach (string k in Work) all[k] = new Bundle(Path.Combine(old, FileOf(k))); }

    static readonly string[] Hidden = { "Consistency", "꾸준함", "ImportantMatches", "중요 경기", "Versatility", "다재다능", "InjuryProneness", "부상 빈도", "Dirtiness", "더티 플레이", "AttributeControversy", "논쟁성", "AttributeProfessionalism", "프로 의식",
        "AttributeAmbition", "포부", "AttributePressure", "압박감 대처", "AttributeTemperament", "참을성", "AttributeLoyalty", "의리", "AttributeAdaptability", "적응력", "AttributeSportsmanship", "스포츠맨십" };
    const string Hide = "unity-hidden", Plain = "UnityEngine.UIElements.VisualElement", Number = "[%number#1]";
    static List<object> L(params string[] s) { return Template.Names(s); }
    static List<object> Quiet(params string[] more) { return L(new[] { "body-sm", "global-text-secondary" }.Concat(more).ToArray()); }
    static List<object> Value { get { return L("body-md", "global-text-primary"); } }
    static void Mark(Ref e, string name) { var l = new List<object>(e.V.List("m_Classes")); l.Add(name); e.V["m_Classes"] = l; }

    void Feet(Bundle b)
    {
        var t = new Template(b, "PlayerReportFootednessBlock"); var big = new Template(b, "PlayerAttributesLargeBlock"); Mark(t.Data("FootednessFrame"), "fwn-game");
        var box = t.Box(t.Data("FootednessExpect"), "FMWFeet", L(Hide, "column-direction-normal", "align-self-stretch")); var row = t.Box(box, "FMWFeetRow", L("row-direction-normal", "align-self-stretch"));
        foreach (string i in new[] { "Left", "Right" })
        {
            var c = t.Box(row, "FMWFoot" + i, L("row-direction-normal", "flex-grow-class", "fwn-row", "fwn-column")); t.Box(c, "FMWSole" + i); t.Text(c, "FMWFootName" + i, Quiet("fwn-name"), i == "Left" ? "왼발" : "오른발"); t.Text(c, "FMWFootValue" + i, Value, Number, "Person.Footedness." + i + "Footedness");
        }
        var lists = new Template(b, "NonPlayerReportPersonalBlock");
        foreach (var q in new[] { new[] { "Nations", "국가 홈그로운", "a9817bffc21ebb84e83c0b425fb2218c", "nation" }, new[] { "Clubs", "클럽 홈그로운", "77b58603771ac3a4eba9afd076e90a8f", "club" } })
        {
            var r = t.Box(box, "FMWHome" + q[0], L("row-direction-normal", "align-self-stretch", "fwn-row")); t.Text(r, "FMWHomeName" + q[0], Quiet("fwn-name"), q[1]);
            var d = t.Values(t.Add(r, "SI.Bindable.WrappedObjectList", "FMWHomeList" + q[0], L("row-direction-normal"), null, lists)); d.In("ItemTemplate")["m_AssetGUID"] = q[2]; d["ItemParamName"] = q[3];
            var v = d.In("VisualFuncBinding").In("m_inputs").In("m_variable"); var got = (byte[])v["m_argumentBytes"]; var tail = Template.PathArg("person.SecondaryNationalityList"); int cut = got.Length - tail.Length;
            if (cut < 0 || !B.Same(B.Cut(got, cut, tail.Length), tail)) throw new Bad("home-grown"); v["m_argumentBytes"] = B.Join(B.Cut(got, 0, cut), Template.PathArg("Person.HomegrownCurrentRule.HomegrownCurrentRule" + q[0]));
        }
        var vars = t.Add(box, "SI.Bindable.BindingVariables", "FMWPriceOpen", L("align-self-stretch"), null, new Template(b, "PlayerInstructionGroupAttackBoxDepthTile_2x1")); var dv = t.Values(vars); var one = (Fields)dv.List("ValueVariables")[0]; one["m_name"] = "fmwprice"; one.In("m_scopeValue")["m_serializedData"] = "Bool|0|"; dv["ValueVariables"] = new List<object> { one };
        box = t.Add(vars, "SI.Bindable.SICheckBox", "FMWPrice", L("row-direction-normal", "justify-content-center"), null, big); t.Values(box).In("SelectionBinding")["m_path"] = "fmwprice";
        t.Text(box, "FMWPriceName", Quiet(), "이적 시 요구 금액"); var sw = t.Add(box, "SI.Bindable.BindableSwitchElement", "FMWPriceSwitch", L(), null, big); t.Values(sw).In("Binding").In("m_direct").In("Path")["m_path"] = "fmwprice";
        t.Text(sw, "FMWPriceCover", Value, "눌러서 보기"); t.Text(sw, "FMWPriceValue", Value, "[%cash#1]", "Person.TransferValueRange.BaseAskingPrice", "cash"); t.Done();
    }
    void Chart(Bundle b)
    {
        var t = new Template(b, "PlayerAttributesLargeBlock"); var tabs = new Template(b, "RecruitmentWorldKnowledgeTableBlock"); var place = t.Data("AttributeSpiderChartExpanded");
        var old = t.Refs.First(r => r.K[0] == "TemplateAsset" && (string)r.V["m_TemplateAlias"] == "PlayerAttributesSpiderChart" && r.V.In("m_Parent").Id == place.Id);
        place.V["m_RuleIndex"] = B.I32(-1);
        var group = t.Add(place, "SI.Bindable.TabGroup", "FMWTabs", L("flex-grow-class"), null, tabs); var bar = t.Add(group, "SI.Bindable.ButtonGroup", "FMWTabBar", L(Hide, "row-direction-normal"), null, tabs, "TabButtons");
        foreach (string i in new[] { "Chart", "Hidden" }) t.Text(t.Add(bar, "SI.Bindable.SIButton", "FMWTab" + i, L("fwn-tab"), null, tabs), "FMWTabText" + i, Value, i == "Chart" ? "능력치 그래프" : "히든 능력치");
        var pages = t.Add(group, "SI.UI.SwitchElement", "FMWPages", L("flex-grow-class", "align-self-stretch"), null, tabs, "TabsContent"); t.Move(old, pages); var box = t.Box(pages, "FMWHidden", L("column-direction-normal", "flex-grow-class")); var badges = new Template(b, "ColouredAttributeValueWithBackgroundCell");
        var donor = new Template(b, "TacticsPositionCombined"); var none = t.When(box, "FMWHiddenNone", L(), "Person.Consistency.AttributeMinValue", Template.Is_, 0, Shown(donor, "has-player"), donor); t.Text(none, "FMWHiddenWhy", Quiet(), "게임 내 에디터 사용을 허용한 커리어에서만 나옵니다");
        var top = t.Box(box, "FMWAbility", L("row-direction-normal", "align-self-stretch"));
        foreach (string i in new[] { "CA", "PA" }) { var r = t.Box(top, "FMWAbility" + i, L("column-direction-normal", "flex-grow-class", "fwn-column")); t.Text(r, "FMWName" + i, Quiet(), i == "CA" ? "현재 능력" : "잠재 능력"); t.Text(r, "FMWValue" + i, Value, Number, i == "CA" ? "Person.PlayerCurrentAbility" : "Person.PlayerPotentialAbility"); }
        var mind = t.Box(box, "FMWMind", L("row-direction-normal", "align-self-stretch"));
        for (int c = 0; c < 2; c++)
        {
            var col = t.Box(mind, "FMWMind" + c, L("column-direction-normal", "flex-grow-class", "fwn-column"));
            for (int n = c == 0 ? 0 : 7; n < (c == 0 ? 7 : Hidden.Length / 2); n++) { string i = Hidden[2 * n]; var r = t.Box(col, "FMWRow" + i, L("row-direction-normal", "justify-content-space-between", "align-self-stretch", "fwn-row")); t.Text(r, "FMWName" + i, Quiet("fwn-name"), Hidden[2 * n + 1]); t.Badge(r, "FMWValue" + i, "Person." + i + ".AttributeMinValue", badges); }
        }
        t.Done();
    }
    void Words(Bundle b)
    {
        var t = new Template(b, "PlayerAttributesLargeBlock"); var lists = new Template(b, "CoachReportBlock_8x10"); var info = t.Data("InfoBlockFrame"); var before = t.Data("InfoBlockHeaderFrame"); var box = t.Box(info, "FMWWords", L(Hide, "column-direction-normal", "align-self-stretch"), before);
        foreach (var q in new[] { new[] { "Pros", "강점", "pros-list" }, new[] { "Cons", "보완할 점", "const-list" } })
        {
            var part = t.Box(box, "FMWWords" + q[0], L("column-direction-normal", "align-self-stretch")); t.Text(part, "FMWWordsName" + q[0], Quiet("fwn-name"), q[1]);
            var e = t.Add(part, "", "FMWWordsList" + q[0], L("align-self-stretch"), null, lists, null, lists.Data(q[2])); t.Values(e).In("Binding").In("m_direct")["Path"] = Way("Person.PlayerReportForContextTeam.ScoutedProConsList." + q[0] + "List");
        }
        var facts = info.V.List("m_Children").Select(k => t.Of(((Fields)k).Id)).Single(k => (string)t.Values(k)["name"] == "Frame");
        foreach (var q in new[] { new[] { "Name", "에이전트", "Person.Agent.Name" }, new[] { "Terms", "에이전트와 나의 관계", "Person.Agent.RelationshipWithHuman.RelationshipString" } })
        {
            var c = t.Box(facts, "FMWAgent" + q[0], L(Hide, "column-direction-normal", "align-items-start", "align-self-stretch-class", "margin-bottom-global-gap-small")); t.Text(c, "FMWAgentName" + q[0], L("global-text-secondary", "body-sm", "margin-bottom-global-gap-small"), q[1]); t.Text(c, "FMWAgentValue" + q[0], Value, null, q[2]);
        }
        t.Done();
    }
    static readonly string[] Standing = { "Agreed", "약속한 출전 시간", "Person.FullContract.AgreedPlayingTime.DisplayValue", "Actual", "실제 출전 시간", "Person.ContextTeamContract.ActualPlayingTime.DisplayValue", "Rank", "팀 내 영향력", "Person.HierarchyInfluenceCategoryString",
        "Human", "나와의 관계", "Person.RelationshipWithHuman.RelationshipString", "Sale", "이적 상태", "Person.TransferStatusDetails.TransferStatusDescription.Text", "Suitors", "관심 구단 수", "Person.ActiveInterestedClubsCount", "Press", "언론 평가", "Person.MediaDescription" };
    static readonly string[] Funds = { "Transfer", "이적 자금", "club.TransferBudget", "Left", "남은 급여 예산 (주당)", "club.RemainingWageBudget", "Wages", "현재 급여 지출 (주당)", "club.CurrentWageSpending", "Balance", "구단 잔고", "club.OverallBalance", "In", "이달 수입", "club.TotalIncomeThisMonth", "Out", "이달 지출", "club.TotalExpenditureThisMonth", "LastIn", "지난달 수입", "club.TotalIncomeLastMonth", "LastOut", "지난달 지출", "club.TotalExpenditureLastMonth", "End", "시즌 말 예상 잔고", "club.ProjectionBalance.ProjectionEndOfSeasonOne.PropertyValue", "Status", "재정 상태", "club.FinancialStatus.DisplayValue" };
    void Money(Bundle b)
    {
        foreach (string page in new[] { "ClubSiteBlock", "ClubSiteBlockMidRes" })
        {
            var t = new Template(b, page); bool small = page != "ClubSiteBlock"; var line = small ? null : t.Data("ClubInfoText"); var view = small ? t.Data("TransferHistory") : t.By[line.V.In("m_Parent").Id];
            var kids = view.V.List("m_Children").Select(k => ((Fields)k).Id).ToList(); var after = t.By[kids[small ? 1 : kids.IndexOf(line.Id) + 1]];
            var box = t.Box(view, "FMWMoney", L(Hide, "column-direction-normal", "align-self-stretch", "greyed-out-background-colour", "sitiles-padding", "report-states-card-states-save-load-generic", "margin-bottom-12"), after);
            t.Text(box, "FMWMoneyTitle", L("heading-xsmall-14px"), "구단 재정", Funds[2]);
            for (int i = 0; i < Funds.Length; i += 3)
            {
                string n = Funds[i]; if (small && (n == "In" || n == "Out" || n == "LastIn" || n == "LastOut" || n == "End")) continue; var r = t.Box(box, "FMWMoney" + n, L("row-direction-normal", "align-self-stretch", "fwn-row")); t.Text(r, "FMWMoneyName" + n, Quiet("fwn-name"), Funds[i + 1], Funds[i + 2]); var w = Value; w.Add("fwn-end");
                if (n == "Status") t.Text(r, "FMWMoneyValue" + n, w, null, Funds[i + 2]); else t.Text(r, "FMWMoneyValue" + n, w, "[%cash#1]", Funds[i + 2], "cash");
            }
            t.Done();
        }
    }
    void More(Bundle b)
    {
        var t = new Template(b, "PlayerAttributesLargeBlock"); var box = t.Box(t.Data("AttributeSpiderChartExpanded"), "FMWMore", L(Hide, "column-direction-normal")); t.Text(box, "FMWMoreTitle", L("body-sm-strong", "global-text-secondary"), "팀 내 상황");
        for (int i = 0; i < Standing.Length; i += 3) { string n = Standing[i]; var r = t.Box(box, "FMWMore" + n, L("row-direction-normal", "align-self-stretch", "fwn-row")); t.Text(r, "FMWMoreName" + n, Quiet("fwn-name"), Standing[i + 1]); var w = Value; w.Add("fwn-end"); t.Text(r, "FMWMoreValue" + n, w, null, Standing[i + 2]); }
        t.Done();
    }
    void Term(Bundle b)
    {
        foreach (string name in new[] { "report-player-banner-max", "report-player-banner-mid", "report-player-banner-min" })
        {
            var t = new Template(b, name); var like = new Template(all["gameworld"], "PlayerReportFootednessBlock"); var cell = t.Refs.Single(r => r.K[0] == "TemplateAsset" && (string)r.V["m_TemplateAlias"] == "text-cell-button-medium-secondary-text");
            var box = t.Box(t.Of(cell.V.In("m_Parent").Id), "FMWPaid", L("column-direction-normal", "align-items-start"), cell); t.Text(box, "FMWTerm", L(Hide, "body-md", "global-text-primary"), "[%date#1-short] ~ [%date#2-short]", "person.FullContract.StartDate", "date", like, "person.FullContract.EndDate");
            Mark(cell, "fwn-paid"); t.Move(cell, box); t.Done();
        }
    }
    static Fields Way(string path) { return new Fields { new KV("m_path", path) }; }
    void State(Bundle b)
    {
        var t = new Template(b, "report-player-banner-max"); var like = new Template(all["gameworld"], "PlayerReportFootednessBlock"); var box = t.Box(t.Data("report-player-banner-max"), "FMWState", L(Hide, "row-direction-normal", "align-self-stretch"));
        foreach (var q in new[] { new[] { "Condition", "컨디션" }, new[] { "Sharpness", "경기력" }, new[] { "Morale", "사기" } })
        {
            var c = t.Box(box, "FMWState" + q[0], L("column-direction-normal", "flex-grow-class", "fwn-column")); t.Text(c, "FMWStateName" + q[0], Quiet(), q[1], null, null, like); t.Text(c, "FMWStateValue" + q[0], Value, Number, "person." + q[0], null, like);
        }
        t.Done();
    }
    static Ref ShirtOf(Template t) { return t.Refs.First(r => r.K[0] == "VisualElementAsset" && ((string)r.V["m_FullTypeName"]).EndsWith(".FMTacticsShirt")); }
    static Ref Shown(Template t, string path) { return t.Refs.First(r => { if (!Template.Is(r, "SI.Bindable.SIVisible")) return false; var p = t.Values(r).In("Binding").In("m_direct").In("Path"); return p.Count == 1 && p[0].N == "m_path" && (string)p[0].V == path; }); }
    void Pitch(Bundle b)
    {
        var both = new Template(b, "TacticsPositionCombined"); var faces = new Template(all["global"], "WhereAreTheyNowPlayerThumbnail"); var role = both.Data("IP"); var paint = both.Kid(role, 0);
        foreach (var t in new[] { new Template(b, "TacticsPositionDetailed"), both })
        {
            var place = t.Data("ShirtAndRoleMovements"); var shirt = ShirtOf(t); Mark(shirt, "fwn-shirt"); Mark(t.Data("tactics-draggable"), "fwn-position");
            var card = t.Add(place, "", "FMWCard", L(), null, null, null, Shown(t, "has-player")); t.Values(card)["pickingMode"] = B.I32(1); var inner = t == both ? t.Add(card, "", "FMWCardRole", L("flex-grow-class"), null, both, null, role) : card;
            var colour = t.Add(inner, "", "FMWCardColour", L("flex-grow-class"), null, both, null, paint);
            if (t != both)
            {
                var v = t.Values(colour).In("BindFunction").In("m_inputs").In("m_variable"); var x = (byte[])v["m_argumentBytes"]; var old = Template.PathArg("Position.IPPosition"); if (B.Count(x, old) != 1) throw new Bad("position");
                int at = B.Find(x, old); v["m_argumentBytes"] = B.Join(B.Cut(x, 0, at), Template.PathArg("Position.Position"), B.Cut(x, at + old.Length, x.Length - at - old.Length));
            }
            var face = t.Box(colour, "FMWCardFace", L(Hide, "row-direction-normal", "flex-grow-class")); t.Picture(face, "FMWCardPhoto", "position.Player", faces);
            var match = t.Add(face, "", "FMWCardMatch", L(), null, both, null, Shown(both, "has-player")); t.Values(match)["pickingMode"] = B.I32(1); t.Values(match).In("Binding").In("m_direct")["Path"] = Way("position.matchplayer"); t.Picture(match, "FMWCardMatchPhoto", "position.MatchPlayer.Person", faces);
            t.Text(face, "FMWCardNumber", L("body-md-strong"), null, NumberOf(t, shirt), null, both); t.Done();
        }
    }
    static string NumberOf(Template t, Ref shirt) { return (string)t.Values(shirt).In("ShirtNumberBinding")["m_path"]; }
    void Names(Bundle b)
    {
        var t = new Template(b, "PlayerNameButton"); var faces = new Template(all["global"], "WhereAreTheyNowPlayerThumbnail"); var top = t.Kid(t.Refs[1], 0); Mark(t.Picture(top, "FMWFace", "binding", faces, t.Kid(top, 0)), Hide); t.Done();
    }
    static readonly string[] InWorld = { "PlayerCell", "player", "PlayerCellInMatch", "binding.Person", "PlayerKitNameTeamSelectionCell", "person", "PlayerKitNameCell", "player", "FormationPositionFilled", "position.MatchPlayer.Person", "SquadOverviewPlayerBlock", "playerinfo.Person",
        "TacticsPositionFilledMediumForTacticsTile", "player", "TacticsPositionShirtAndAvgRatingTeamReport", "player", "TacticsPositionOppositionInstructions", "Position.Player" };
    static readonly string[] InGlobal = { "TacticsMatchPositionFilled", "position.MatchPlayer.Person", "TeamFormationSubsRow", "person", "_data_display-overview-pitch-indicator-large-teamlineup", "player", "_data_display-totw-overview-pitch-indicator-large", "player",
        "TacticsPastMatchPositionFilled", "position.Player", "data_display-tactics-kit-squad-outfield", "player" };
    void Shirts(Bundle b)
    {
        var faces = new Template(all["global"], "WhereAreTheyNowPlayerThumbnail"); var words = new Template(all["gameworld"], "PlayerCell"); var list = b == all["gameworld"] ? InWorld : InGlobal;
        for (int i = 0; i < list.Length; i += 2)
        {
            var t = new Template(b, list[i]); var shirt = ShirtOf(t); var box = t.Add(shirt, Plain, "FMWShirtFace", L(Hide), null, words); t.Picture(box, "FMWShirtPhoto", list[i + 1], faces); t.Text(list[i] == "SquadOverviewPlayerBlock" ? t.Data("title area frame") : box, "FMWShirtNumber", L(Hide, "body-xs-strong"), null, NumberOf(t, shirt), null, words); t.Done();
        }
    }
    void Pictured(Bundle b)
    {
        if (known == null) { known = new Dictionary<string, List<string>>(); foreach (var w in new[] { all["gameworld"], all["global"] }) foreach (var o in w.Objects) if (B.Has(w.Get(o), "VisualElementAsset")) known[w.Name(o)] = w.Open(o).List("m_Usings").Select(u => (string)((Fields)u)["alias"]).ToList(); }
        var name = new HashSet<string> { "PlayerNameButton" }; var image = new HashSet<string>(known.Where(k => k.Value.Any(a => a.Contains("PersonPicture") || a.Contains("person-picture"))).Select(k => k.Key)); foreach (var l in new[] { InWorld, InGlobal }) for (int i = 0; i < l.Length; i += 2) image.Add(l[i]);
        for (int i = 0; i < 3; i++) name.UnionWith(known.Where(k => k.Key.EndsWith("Cell", StringComparison.Ordinal) && !image.Contains(k.Key) && k.Value.Any(name.Contains)).Select(k => k.Key).ToList());
        foreach (var o in b.Objects)
        {
            string n = b.Name(o); List<string> uses; if (!known.TryGetValue(n, out uses) || !uses.Any(name.Contains) || !image.Contains(n) && !uses.Any(image.Contains)) continue;
            var t = new Template(b, n, o); int c = t.Refs[1].V.List("m_Children").Count; for (int i = 0; i < c; i++) { var k = t.Kid(t.Refs[1], i); if (k.K[0] == "VisualElementAsset") Mark(k, "fwn-pictured"); } t.Done();
        }
    }
    static readonly string[] Signs = { "PlayerConditionIconCell", "player.Condition", "PlayerConditionIconCellNoBorder", "player.Condition", "PlayerConditionCellInMatch", "binding.Condition", "PlayerFitnessCell", "binding.Condition", "PlayerSharpnessCell", "binding.Sharpness", "PlayerSharpnessCellNoBorder", "binding.Sharpness",
        "PlayerSharpnessCellInMatch", "binding.Sharpness", "PlayerSharpnessCellNoBorderInMatch", "binding.Sharpness", "PlayerMoraleCellNoText", "binding.Morale", "PlayerMoraleCellNoTextInMatch", "binding.Morale", "PlayerMoraleCell", "binding.Morale",
        "SquadOverviewPlayerBlock", "playerinfo.Condition", "SquadOverviewPlayerBlock-Compact", "playerinfo.Condition", "SquadOverviewPlayerBlockSmall", "playerinfo.Condition" };
    void Unplated(Bundle b)
    {
        var t = new Template(b, "data_display-player-report-header-squad number"); t.Text(t.Refs[1], "FMWSquadNumber", L(Hide, "body-md", "global-text-primary"), Number, "person.SquadNumber", null, new Template(all["gameworld"], "PlayerReportFootednessBlock")); t.Done();
    }
    void Numbers(Bundle b)
    {
        var words = new Template(b, "PlayerReportFootednessBlock");
        for (int i = 0; i < Signs.Length; i += 2)
        {
            var t = new Template(b, Signs[i]); string path = Signs[i + 1]; var sign = t.Refs.Where(r => (Template.Is(r, "SI.Bindable.SIImage") || Template.Is(r, "SI.Bindable.SIStyleSetter")) && r.V.In("m_SerializedData").Id > 0 && Inside(t.Values(r), path)).ToList();
            if (sign.Count != 1) throw new Bad(Signs[i] + ": " + sign.Count); t.Text(sign[0], "FMWNumber", L(Hide, "fwn-number"), Number, path, null, words); t.Done();
        }
    }
    static readonly int[] Team = { 1, 0, 3, 1, 4, 1, 5, 2, 6, 3, 7, 2, 8, 4, 9, 4, 10, 4, 11, 4, 12, 4, 15, 4, 16, 4, 17, 4, 18, 2, 19, 1, 20, 0, 21, 2, 22, 3, 23, 4, 24, 0, 25, 4, 26, 3, 27, 3, 29, 4, 30, 1, 100, 1 };
    static readonly int[] Person = { 0, 1, 1, 1, 2, 1, 3, 1, 4, 2, 5, 0, 6, 3, 7, 0, 8, 2, 9, 3, 10, 3, 11, 4, 12, 4, 13, 4, 14, 4, 15, 3, 16, 3 };
    void Subjects(Bundle b)
    {
        var donor = new Template(b, "TacticsPositionCombined"); var like = Shown(donor, "has-player"); var cards = new[] { "TeamInstructionTileTemplate_2x2", "TeamInstructionTileTemplate_2x1", "PlayerInstructionGroupTileBase_2x2" };
        for (int c = 0; c < 3; c++)
        {
            var t = new Template(b, cards[c]); var card = t.Data("tile-pending-state"); Mark(card, "fwn-subject"); var box = t.Add(card, Plain, "FMWSubject", L(Hide), t.Kid(card, 0), new Template(b, "PlayerCell")); t.Values(box)["pickingMode"] = B.I32(1); var which = c < 2 ? Team : Person;
            for (int i = 0; i < which.Length; i += 2) { int n = which[i]; var one = t.When(box, "FMWSubject" + n, L("fwn-ground"), c < 2 ? "instructiontypeid" : "playerinstructiongroupid", Template.Is_, n, like, donor); t.Values(t.Add(one, Plain, "FMWGround" + n, L("fwn-scene", "fwn-ground-" + which[i + 1]), null, new Template(b, "PlayerCell")))["pickingMode"] = B.I32(1); }
            t.Done();
        }
    }
    void Tired(Bundle b)
    {
        var donor = new Template(b, "TacticsPositionCombined"); var like = Shown(donor, "has-player"); var words = new Template(b, "PlayerReportFootednessBlock"); var t = new Template(b, "PlayerFatigueIconCell");
        var box = t.Add(t.Kind("SI.Bindable.SIImage"), Plain, "FMWTired", L(Hide), null, new Template(b, "PlayerCell")); t.Values(box)["pickingMode"] = B.I32(1);
        for (int n = 0; n <= 100; n += 5) t.Text(t.When(box, "FMWTiredStep" + n, L("fwn-step"), "binding", Template.AtLeast, n == 0 ? -100000 : 15 * n - 537, like, donor), "FMWTired" + n, L("fwn-number"), "" + n, "binding", null, words);
        t.Done();
    }
    static Ref Sign(Template t, Ref sign, string called, string path, Template words) { var e = t.Text(sign, called, L(Hide, "fwn-beside"), "[%number#1]", path, null, words); t.Values(e)["pickingMode"] = B.I32(1); return e; }
    void Beside(Bundle b)
    {
        var words = new Template(all["gameworld"], "PlayerReportFootednessBlock"); Template t;
        if (b == all["global"]) { t = new Template(b, "scaling-icons-condition-medium"); Sign(t, t.Data("ShowHealthCondition"), "FMWCondition", "player.Condition", words); t.Done(); return; }
        t = new Template(b, "PlayerHappinessTile_2x2_Content"); Sign(t, t.Kind("SI.Bindable.SIImage"), "FMWMood", "Player.Morale", words); t.Done();
        t = new Template(b, "TrainingOverviewTile_2x2"); var e = Sign(t, t.Data("game-concepts-trends-large-increase-positive_medium"), "FMWTrained", "Person", words); var rated = t.Refs.First(r => Template.Is(r, "SI.Bindable.SIText") && Inside(t.Values(r), "Person.PlayerTraining.TrainingRating"));
        t.Values(e)["TextBinding"] = B.Copy(t.Values(rated)["TextBinding"]); t.Done();
    }
    static bool Inside(object v, string w) { return v is string ? ((string)v).Contains(w) : v is byte[] ? B.Has((byte[])v, w) : v is Fields ? ((Fields)v).Any(k => Inside(k.V, w)) : v is List<object> && ((List<object>)v).Any(x => Inside(x, w)); }
    void Ink(Bundle b)
    {
        var o = b.Objects.First(x => b.Name(x) == "EmbeddedDataStyleSheet"); var v = b.Open(o); int done = 0;
        foreach (Fields s in v.List("m_StyleList"))
        {
            if (!s.Any(k => k.V is string && ((string)k.V == "Norml" || (string)k.V == "Hover" || (string)k.V == "Click"))) continue;
            string tag = "</color>" + (string)s["m_OpeningDefinition"]; if (tag.Any(c => c > 127)) throw new Bad("letters"); done++; s["m_OpeningDefinition"] = tag; s["m_OpeningTagArray"] = tag.Select(c => (object)B.I32(c)).ToList(); s["m_OpeningTagUnicodeArray"] = tag.Select(c => (object)B.I32(c)).ToList();
        }
        if (done != 3) throw new Bad("letters: " + done); b.Close(o, v);
    }
}
