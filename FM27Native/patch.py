"""Builds the changed screen files out of those the game has. Usage: patch.py <folder with the bundles> <folder for the new ones>"""
import os
import struct
import sys
from bundle import Bundle
from template import Template, arg, field, i32, num, put, word

HIDDEN = [('Consistency', '꾸준함'), ('ImportantMatches', '중요 경기'), ('Versatility', '다재다능'), ('InjuryProneness', '부상 빈도'), ('Dirtiness', '더티 플레이'), ('AttributeControversy', '논쟁성'),
          ('AttributeProfessionalism', '프로 의식'), ('AttributeAmbition', '포부'), ('AttributePressure', '압박감 대처'), ('AttributeTemperament', '참을성'), ('AttributeLoyalty', '의리'), ('AttributeAdaptability', '적응력'), ('AttributeSportsmanship', '스포츠맨십')]
HIDE = 'unity-hidden'   # a class of the game itself: what we add stays out of sight until our skin shows it, so other skins and the plugin's look are as before
QUIET, VALUE = ['body-sm', 'global-text-secondary'], ['body-md', 'global-text-primary']


def feet(b, all):
    """In the place of the two feet: how good each is as a number, where the player counts as home-grown, and what his club asks for him (covered until pressed)."""
    t = Template(b, 'PlayerReportFootednessBlock'); big = Template(b, 'PlayerAttributesLargeBlock'); game = t.data('FootednessFrame'); put(game[2], 'm_Classes', field(game[2], 'm_Classes') + ['fwn-game'])
    box = t.box(t.data('FootednessExpect'), 'FMWFeet', [HIDE, 'column-direction-normal', 'align-self-stretch']); row = t.box(box, 'FMWFeetRow', ['row-direction-normal', 'align-self-stretch'])
    for i, n in (('Left', '왼발'), ('Right', '오른발')):
        c = t.box(row, 'FMWFoot' + i, ['row-direction-normal', 'flex-grow-class', 'fwn-row', 'fwn-column']); t.box(c, 'FMWSole' + i); t.text(c, 'FMWFootName' + i, QUIET + ['fwn-name'], form=n); t.text(c, 'FMWFootValue' + i, VALUE, form='[%number#1]', path='Person.Footedness.%sFootedness' % i)
    lists = Template(b, 'NonPlayerReportPersonalBlock'); old = 'person.SecondaryNationalityList'
    for i, n, cell, one in (('Nations', '국가 홈그로운', 'a9817bffc21ebb84e83c0b425fb2218c', 'nation'), ('Clubs', '클럽 홈그로운', '77b58603771ac3a4eba9afd076e90a8f', 'club')):
        r = t.box(box, 'FMWHome' + i, ['row-direction-normal', 'align-self-stretch', 'fwn-row']); t.text(r, 'FMWHomeName' + i, QUIET + ['fwn-name'], form=n)
        e = t.add(r, 'SI.Bindable.WrappedObjectList', 'FMWHomeList' + i, ['row-direction-normal'], like_in=lists); d = t.values(e); put(field(d, 'ItemTemplate'), 'm_AssetGUID', cell); put(d, 'ItemParamName', one)
        v = field(field(field(d, 'VisualFuncBinding'), 'm_inputs'), 'm_variable'); got = field(v, 'm_argumentBytes'); path = 'Person.HomegrownCurrentRule.HomegrownCurrentRule' + i; kind = PATH
        tail = arg(kind, b'\x01' + word(old)); assert got.endswith(tail); put(v, 'm_argumentBytes', got[:-len(tail)] + arg(kind, b'\x01' + word(path)))
    vars = t.add(box, 'SI.Bindable.BindingVariables', 'FMWPriceOpen', ['align-self-stretch'], like_in=Template(b, 'PlayerInstructionGroupAttackBoxDepthTile_2x1')); d = t.values(vars); one = field(d, 'ValueVariables')[:1]; put(one[0], 'm_name', 'fmwprice'); put(field(one[0], 'm_scopeValue'), 'm_serializedData', 'Bool|0|'); put(d, 'ValueVariables', one)
    box = t.add(vars, 'SI.Bindable.SICheckBox', 'FMWPrice', ['row-direction-normal', 'justify-content-center'], like_in=big); put(field(t.values(box), 'SelectionBinding'), 'm_path', 'fmwprice')
    t.text(box, 'FMWPriceName', QUIET, form='이적 시 요구 금액'); sw = t.add(box, 'SI.Bindable.BindableSwitchElement', 'FMWPriceSwitch', [], like_in=big); put(field(field(field(t.values(sw), 'Binding'), 'm_direct'), 'Path'), 'm_path', 'fmwprice')
    t.text(sw, 'FMWPriceCover', VALUE, form='눌러서 보기'); t.text(sw, 'FMWPriceValue', VALUE, form='[%cash#1]', path='Person.TransferValueRange.BaseAskingPrice', kind='cash'); t.done()


def chart(b, all):
    """Two tabs in the place of the chart: the chart, and ability with the attributes the game keeps to itself."""
    t = Template(b, 'PlayerAttributesLargeBlock'); tabs = Template(b, 'RecruitmentWorldKnowledgeTableBlock'); place = t.data('AttributeSpiderChartExpanded')
    old = next(r for r in t.refs if r[1][0] == 'TemplateAsset' and field(r[2], 'm_TemplateAlias') == 'PlayerAttributesSpiderChart' and num(field(field(r[2], 'm_Parent'), 'rid')) == place[0])
    group = t.add(place, 'SI.Bindable.TabGroup', 'FMWTabs', ['flex-grow-class'], like_in=tabs); bar = t.add(group, 'SI.Bindable.ButtonGroup', 'FMWTabBar', [HIDE, 'row-direction-normal'], like_in=tabs, called='TabButtons')
    for i, n in (('Chart', '능력치 그래프'), ('Hidden', '히든 능력치')): t.text(t.add(bar, 'SI.Bindable.SIButton', 'FMWTab' + i, ['fwn-tab'], like_in=tabs), 'FMWTabText' + i, VALUE, form=n)
    pages = t.add(group, 'SI.UI.SwitchElement', 'FMWPages', ['flex-grow-class', 'align-self-stretch'], like_in=tabs, called='TabsContent'); t.move(old, pages); box = t.box(pages, 'FMWHidden', ['column-direction-normal', 'flex-grow-class'])
    def line(to, name, label, path): r = t.box(to, 'FMWRow' + name, ['row-direction-normal', 'justify-content-space-between', 'align-self-stretch', 'fwn-row']); t.text(r, 'FMWName' + name, QUIET + ['fwn-name'], form=label); t.badge(r, 'FMWValue' + name, path, badges)
    badges = Template(b, 'ColouredAttributeValueWithBackgroundCell')
    def two(name, *cols):
        r = t.box(box, name, ['row-direction-normal', 'align-self-stretch'])
        for i, c in enumerate(cols):
            col = t.box(r, name + str(i), ['column-direction-normal', 'flex-grow-class', 'fwn-column'])
            for x in c: line(col, *x)
    top = t.box(box, 'FMWAbility', ['row-direction-normal', 'align-self-stretch'])
    for i, n, path in (('CA', '현재 능력', 'Person.PlayerCurrentAbility'), ('PA', '잠재 능력', 'Person.PlayerPotentialAbility')): r = t.box(top, 'FMWAbility' + i, ['column-direction-normal', 'flex-grow-class', 'fwn-column']); t.text(r, 'FMWName' + i, QUIET, form=n); t.text(r, 'FMWValue' + i, VALUE, form='[%number#1]', path=path)
    rows = [(i, n, 'Person.%s.AttributeMinValue' % i) for i, n in HIDDEN]; two('FMWMind', rows[:7], rows[7:]); t.done()


def words(b, all):
    """Between the player's traits and his bookings: what the club's own staff write down as his strong and weak points, the first lines of the two lists of their report."""
    t = Template(b, 'PlayerAttributesLargeBlock'); lists = Template(b, 'CoachReportBlock_8x10'); info = t.data('InfoBlockFrame'); before = t.data('layout-divider-solid-horizontal-7')
    box = t.box(info, 'FMWWords', [HIDE, 'column-direction-normal', 'align-self-stretch'], before)
    for i, n, own in (('Pros', '강점', 'pros-list'), ('Cons', '보완할 점', 'const-list')):
        part = t.box(box, 'FMWWords' + i, ['column-direction-normal', 'align-self-stretch']); t.text(part, 'FMWWordsName' + i, QUIET + ['fwn-name'], form=n)
        e = t.add(part, '', 'FMWWordsList' + i, ['align-self-stretch'], None, lists, like=lists.data(own)); p = field(field(t.values(e), 'Binding'), 'm_direct'); put(p, 'Path', [('m_path', 'Person.PlayerReportForContextTeam.ScoutedProConsList.%sList' % i)])
    t.done()


def state(b, all):
    """Below the player's name: condition, sharpness and morale as numbers."""
    t = Template(b, 'report-player-banner-max'); like = Template(all['gameworld'], 'PlayerReportFootednessBlock'); box = t.box(t.data('report-player-banner-max'), 'FMWState', [HIDE, 'row-direction-normal', 'align-self-stretch'])
    for i, n in (('Condition', '컨디션'), ('Sharpness', '경기력'), ('Morale', '사기')):
        c = t.box(box, 'FMWState' + i, ['column-direction-normal', 'flex-grow-class', 'fwn-column']); t.text(c, 'FMWStateName' + i, QUIET, form=n, like_in=like); t.text(c, 'FMWStateValue' + i, VALUE, form='[%number#1]', path='person.' + i, like_in=like)
    t.done()


PATH = 'SI.VisualScripting.GenericVisualArg`1[SI.Bindable.BindingPath]'


def shirt_of(t): return next(r for r in t.refs if r[1][0] == 'VisualElementAsset' and field(r[2], 'm_FullTypeName').endswith('.FMTacticsShirt'))
def mark(e, name): put(e[2], 'm_Classes', field(e[2], 'm_Classes') + [name])
def shown(t, path): return next(r for r in t.refs if r[1][0] == 'VisualElementAsset' and field(r[2], 'm_FullTypeName') == 'SI.Bindable.SIVisible' and field(field(field(t.values(r), 'Binding'), 'm_direct'), 'Path') == [('m_path', path)])


def pitch(b, all):
    """A card in place of the shirt on the pitch: the number and the photo on the colour of the position. The first of the two is the view of both phases in one, the other that of one phase."""
    both = Template(b, 'TacticsPositionCombined'); faces = Template(all['global'], 'WhereAreTheyNowPlayerThumbnail'); role = both.data('IP'); paint = both.by[num(field(field(role[2], 'm_Children')[0], 'rid'))]
    for t, where in ((Template(b, 'TacticsPositionDetailed'), 'Position.Position'), (both, None)):
        place = t.data('ShirtAndRoleMovements'); shirt = shirt_of(t); mark(shirt, 'fwn-shirt'); mark(t.data('tactics-draggable'), 'fwn-position')
        card = t.add(place, '', 'FMWCard', [], like=shown(t, 'has-player')); put(t.values(card), 'pickingMode', i32(1)); inner = t.add(card, '', 'FMWCardRole', ['flex-grow-class'], None, both, like=role) if t is both else card
        colour = t.add(inner, '', 'FMWCardColour', ['flex-grow-class'], None, both, like=paint)
        if where: v = field(field(field(t.values(colour), 'BindFunction'), 'm_inputs'), 'm_variable'); x = field(v, 'm_argumentBytes'); old = arg(PATH, b'\x01' + word('Position.IPPosition')); assert x.count(old) == 1; put(v, 'm_argumentBytes', x.replace(old, arg(PATH, b'\x01' + word(where))))
        face = t.box(colour, 'FMWCardFace', [HIDE, 'row-direction-normal', 'flex-grow-class']); t.picture(face, 'FMWCardPhoto', 'position.Player', faces)
        match = t.add(face, '', 'FMWCardMatch', [], None, both, like=shown(both, 'has-player')); put(t.values(match), 'pickingMode', i32(1)); put(field(field(t.values(match), 'Binding'), 'm_direct'), 'Path', [('m_path', 'position.matchplayer')]); t.picture(match, 'FMWCardMatchPhoto', 'position.MatchPlayer.Person', faces)
        t.text(face, 'FMWCardNumber', ['body-md-strong'], path=field(field(t.values(shirt), 'ShirtNumberBinding'), 'm_path'), like_in=both); t.done()


def names(b, all):
    """The photo before the name wherever the game has its small preview sign before it; the skin shows it in lists only."""
    t = Template(b, 'PlayerNameButton'); faces = Template(all['global'], 'WhereAreTheyNowPlayerThumbnail'); top = t.by[num(field(field(t.refs[1][2], 'm_Children')[0], 'rid'))]; first = t.by[num(field(field(top[2], 'm_Children')[0], 'rid'))]; mark(t.picture(top, 'FMWFace', 'binding', faces, first), HIDE); t.done()


SHIRTS = {'gameworld': [('PlayerCell', 'player'), ('PlayerCellInMatch', 'binding.Person'), ('PlayerKitNameTeamSelectionCell', 'person'), ('PlayerKitNameCell', 'player'), ('FormationPositionFilled', 'position.MatchPlayer.Person'), ('SquadOverviewPlayerBlock', 'playerinfo.Person'),
                        ('TacticsPositionFilledMediumForTacticsTile', 'player'), ('TacticsPositionShirtAndAvgRatingTeamReport', 'player'), ('TacticsPositionOppositionInstructions', 'Position.Player')],
          'global': [('TacticsMatchPositionFilled', 'position.MatchPlayer.Person'), ('TeamFormationSubsRow', 'person'), ('_data_display-overview-pitch-indicator-large-teamlineup', 'player'),
                     ('_data_display-totw-overview-pitch-indicator-large', 'player'), ('TacticsPastMatchPositionFilled', 'position.Player'), ('data_display-tactics-kit-squad-outfield', 'player')]}


def shirts(b, all):
    """The photo with the number over the shirt, in the lists and on the pitches before and during a match."""
    faces = Template(all['global'], 'WhereAreTheyNowPlayerThumbnail'); words = Template(all['gameworld'], 'PlayerCell')
    for name, path in SHIRTS['gameworld' if b is all['gameworld'] else 'global']:
        t = Template(b, name); shirt = shirt_of(t); box = t.add(shirt, 'UnityEngine.UIElements.VisualElement', 'FMWShirtFace', [HIDE], None, words); t.picture(box, 'FMWShirtPhoto', path, faces)
        t.text(box, 'FMWShirtNumber', ['body-xs-strong'], path=field(field(t.values(shirt), 'ShirtNumberBinding'), 'm_path'), like_in=words); t.done()


def pictured(b, all):
    """Every cell or row that has a picture of the player beside his name already (the game's, or ours on the shirt): the skin leaves the one of names() out there."""
    known = all.setdefault('usings', {b.name(o): [field(u, 'alias') for u in field(b.open(o), 'm_Usings')] for b in (all['gameworld'], all['global']) for o in b.obj if b'VisualElementAsset' in b.get(o)})
    name = {'PlayerNameButton'}; image = {k for k, v in known.items() if any(w in a for a in v for w in ('PersonPicture', 'person-picture'))} | {n for x in SHIRTS.values() for n, _ in x}
    for _ in range(3): name |= {k for k, v in known.items() if k.endswith('Cell') and k not in image and set(v) & name}
    for o in b.obj:
        n = b.name(o); uses = set(known.get(n, ()))
        if not uses & name or n not in image and not uses & image: continue
        t = Template(b, n, o); kids = [t.by[num(field(k, 'rid'))] for k in field(t.refs[1][2], 'm_Children')]
        for k in kids:
            if k[1][0] == 'VisualElementAsset': mark(k, 'fwn-pictured')
        t.done()


NUMBERS = [('PlayerConditionIconCell', 'player.Condition'), ('PlayerConditionIconCellNoBorder', 'player.Condition'), ('PlayerConditionCellInMatch', 'binding.Condition'), ('PlayerFitnessCell', 'binding.Condition')] + \
          [('PlayerSharpnessCell' + x, 'binding.Sharpness') for x in ('', 'NoBorder', 'InMatch', 'NoBorderInMatch')] + [('PlayerMoraleCellNoText', 'binding.Morale'), ('PlayerMoraleCellNoTextInMatch', 'binding.Morale'), ('PlayerMoraleCell', 'binding.Morale')] + [('SquadOverviewPlayerBlock' + x, 'playerinfo.Condition') for x in ('', '-Compact', 'Small')]


def numbers(b, all):
    """Condition, sharpness and morale as numbers. The text lies in the sign itself, so that the skin can give it the colour of the level."""
    words = Template(b, 'PlayerReportFootednessBlock')
    for name, path in NUMBERS:
        t = Template(b, name); sign = [r for r in t.refs if r[1][0] == 'VisualElementAsset' and field(r[2], 'm_FullTypeName') in ('SI.Bindable.SIImage', 'SI.Bindable.SIStyleSetter') and num(field(field(r[2], 'm_SerializedData'), 'rid')) > 0 and path.encode() in inside(t.values(r))]
        assert len(sign) == 1, (name, len(sign)); t.text(sign[0], 'FMWNumber', [HIDE, 'fwn-number'], form='[%number#1]', path=path, like_in=words); t.done()


def inside(v): return b'' if v is None else v if isinstance(v, (bytes, bytearray)) else v.encode() if isinstance(v, str) else b'|'.join(inside(x[1]) if isinstance(x, tuple) else inside(x) for x in v)


def ink(b, all):
    """The game wraps every name that can be clicked in a colour of its own, white, then a link, then this style. The style ends the colour at once, so names take the colour
    of the letters around them: dark on a light skin, pale on the others. The same for the styles below the mouse. The colours for the player's own club and players go with it;
    the plugin, where it is there, gives them back (Theme.cs, Coloured)."""
    o = next(o for o in b.obj if b.name(o) == 'EmbeddedDataStyleSheet'); v = b.open(o); done = 0
    for s in field(v, 'm_StyleList'):
        if not any(x in ('Norml', 'Hover', 'Click') for _, x in s): continue
        tag = '</color>' + field(s, 'm_OpeningDefinition'); done += 1
        put(s, 'm_OpeningDefinition', tag); put(s, 'm_OpeningTagArray', [i32(ord(c)) for c in tag]); put(s, 'm_OpeningTagUnicodeArray', [struct.pack('<I', ord(c)) for c in tag])
    assert done == 3; b.close(o, v)


FILE = 'ui-visualtreeassets_assets_%svisualtreeassetpreload.bundle'
SCREENS = {'gameworld': (feet, chart, words, pitch, shirts, pictured, numbers), 'global': (names, state, shirts, pictured)}
LIGHT = {'letters': (ink,)}; WORK = {**SCREENS, **LIGHT}   # the last not with install.py dark
def file(k): return FILE % k if k in SCREENS else 'initscene-assets_assets_all.bundle'

def build(old, new, light=True):
    all = {k: Bundle(os.path.join(old, file(k))) for k in WORK if light or k in SCREENS}
    for k, b in list(all.items()):
        work = WORK[k]; before = {o[0]: b.get(o) for o in b.obj}
        for w in work: w(b, all)
        to = os.path.join(new, file(k)); b.save(to); c = Bundle(to)
        for o in c.obj:
            if o[0] in b.new: assert c.open(o) == b.open(o)
        print(k, 'changed:', [c.name(o) for o in c.obj if c.get(o) != before[o[0]]])


if __name__ == '__main__': build(sys.argv[1], sys.argv[2], 'dark' not in sys.argv[3:])
