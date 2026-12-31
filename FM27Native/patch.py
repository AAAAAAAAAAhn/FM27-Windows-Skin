"""Builds the changed screen files out of those the game has. Usage: patch.py <folder with the bundles> <folder for the new ones>"""
import copy
import os
import struct
import sys
from bundle import Bundle
from template import AT_LEAST, IS, Template, arg, field, i32, num, put, word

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
    put(place[2], 'm_RuleIndex', i32(-1))   # a least width of 456 is written into the chart's box itself, where no skin can change it: without it its card is as wide as the one below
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
    donor = Template(b, 'TacticsPositionCombined'); none = t.when(box, 'FMWHiddenNone', [], 'Person.Consistency.AttributeMinValue', IS, 0, shown(donor, 'has-player'), donor)   # the game gives none of them in a career that does not allow its editor
    t.text(none, 'FMWHiddenWhy', QUIET, form='게임 내 에디터 사용을 허용한 커리어에서만 나옵니다')
    top = t.box(box, 'FMWAbility', ['row-direction-normal', 'align-self-stretch'])
    for i, n, path in (('CA', '현재 능력', 'Person.PlayerCurrentAbility'), ('PA', '잠재 능력', 'Person.PlayerPotentialAbility')): r = t.box(top, 'FMWAbility' + i, ['column-direction-normal', 'flex-grow-class', 'fwn-column']); t.text(r, 'FMWName' + i, QUIET, form=n); t.text(r, 'FMWValue' + i, VALUE, form='[%number#1]', path=path)
    rows = [(i, n, 'Person.%s.AttributeMinValue' % i) for i, n in HIDDEN]; two('FMWMind', rows[:7], rows[7:]); t.done()


def words(b, all):
    """At the top of the card of the facts: what the club's own staff write down as his strong and weak points, the first lines of the two lists of their report. Below his height and his character: his agent."""
    t = Template(b, 'PlayerAttributesLargeBlock'); lists = Template(b, 'CoachReportBlock_8x10'); info = t.data('InfoBlockFrame'); before = t.data('InfoBlockHeaderFrame')
    box = t.box(info, 'FMWWords', [HIDE, 'column-direction-normal', 'align-self-stretch'], before)
    for i, n, own in (('Pros', '강점', 'pros-list'), ('Cons', '보완할 점', 'const-list')):
        part = t.box(box, 'FMWWords' + i, ['column-direction-normal', 'align-self-stretch']); t.text(part, 'FMWWordsName' + i, QUIET + ['fwn-name'], form=n)
        e = t.add(part, '', 'FMWWordsList' + i, ['align-self-stretch'], None, lists, like=lists.data(own)); p = field(field(t.values(e), 'Binding'), 'm_direct'); put(p, 'Path', [('m_path', 'Person.PlayerReportForContextTeam.ScoutedProConsList.%sList' % i)])
    facts = by_name(t, info, 'Frame')
    for i, n, path in AGENT: c = t.box(facts, 'FMWAgent' + i, [HIDE, 'column-direction-normal', 'align-items-start', 'align-self-stretch-class', 'margin-bottom-global-gap-small']); t.text(c, 'FMWAgentName' + i, ['global-text-secondary', 'body-sm', 'margin-bottom-global-gap-small'], form=n); t.text(c, 'FMWAgentValue' + i, VALUE, path=path)
    t.done()


AGENT = (('Name', '에이전트', 'Person.Agent.Name'), ('Terms', '에이전트와 나의 관계', 'Person.Agent.RelationshipWithHuman.RelationshipString'))
MORE = (('Agreed', '약속한 출전 시간', 'Person.FullContract.AgreedPlayingTime.DisplayValue'), ('Actual', '실제 출전 시간', 'Person.ContextTeamContract.ActualPlayingTime.DisplayValue'), ('Rank', '팀 내 영향력', 'Person.HierarchyInfluenceCategoryString'),
        ('Human', '나와의 관계', 'Person.RelationshipWithHuman.RelationshipString'), ('Sale', '이적 상태', 'Person.TransferStatusDetails.TransferStatusDescription.Text'), ('Suitors', '관심 구단 수', 'Person.ActiveInterestedClubsCount'), ('Press', '언론 평가', 'Person.MediaDescription'))


def by_name(t, parent, name):
    """The child of an element with this name, where the name is used more than once in the template."""
    kids = [t.by[num(k[0][1])] for k in field(parent[2], 'm_Children')]; f = [k for k in kids if field(t.values(k), 'name') == name]; assert len(f) == 1, (name, len(f)); return f[0]


def more(b, all):
    """Below the card of the positions: how he stands in the club, with the manager and on the market. It hangs in the box of the chart, whose place only the large form of the page has."""
    t = Template(b, 'PlayerAttributesLargeBlock'); box = t.box(t.data('AttributeSpiderChartExpanded'), 'FMWMore', [HIDE, 'column-direction-normal']); t.text(box, 'FMWMoreTitle', ['body-sm-strong', 'global-text-secondary'], form='팀 내 상황')
    for i, n, path in MORE: r = t.box(box, 'FMWMore' + i, ['row-direction-normal', 'align-self-stretch', 'fwn-row']); t.text(r, 'FMWMoreName' + i, QUIET + ['fwn-name'], form=n); t.text(r, 'FMWMoreValue' + i, VALUE + ['fwn-end'], path=path)
    t.done()


def term(b, all):
    """Above what he earns: from when until when his contract runs. The day beside the wage is then not needed."""
    for name in ('report-player-banner-max', 'report-player-banner-mid', 'report-player-banner-min'):
        t = Template(b, name); like = Template(all['gameworld'], 'PlayerReportFootednessBlock'); cell = [r for r in t.refs if r[1][0] == 'TemplateAsset' and field(r[2], 'm_TemplateAlias') == 'text-cell-button-medium-secondary-text']; assert len(cell) == 1; cell = cell[0]
        box = t.box(t.by[num(field(field(cell[2], 'm_Parent'), 'rid'))], 'FMWPaid', ['column-direction-normal', 'align-items-start'], cell); t.text(box, 'FMWTerm', [HIDE] + VALUE, form='[%date#1-short] ~ [%date#2-short]', path=['person.FullContract.StartDate', 'person.FullContract.EndDate'], kind='date', like_in=like)
        mark(cell, 'fwn-paid'); t.move(cell, box); t.done()


MONEY = (('Transfer', '이적 자금', 'club.TransferBudget'), ('Left', '남은 급여 예산 (주당)', 'club.RemainingWageBudget'), ('Wages', '현재 급여 지출 (주당)', 'club.CurrentWageSpending'), ('Balance', '구단 잔고', 'club.OverallBalance'), ('In', '이달 수입', 'club.TotalIncomeThisMonth'), ('Out', '이달 지출', 'club.TotalExpenditureThisMonth'), ('LastIn', '지난달 수입', 'club.TotalIncomeLastMonth'), ('LastOut', '지난달 지출', 'club.TotalExpenditureLastMonth'), ('End', '시즌 말 예상 잔고', 'club.ProjectionBalance.ProjectionEndOfSeasonOne.PropertyValue'), ('Status', '재정 상태', 'club.FinancialStatus.DisplayValue'))
def money(b, all):
    """On the page of a club, below the line about it: what it can spend, what it pays and what it has. Small windows have a page without that column: there it stands above the transfers."""
    for page in ('ClubSiteBlock', 'ClubSiteBlockMidRes'):
        t = Template(b, page); small = page != 'ClubSiteBlock'; view = t.data('TransferHistory') if small else t.by[num(field(field(t.data('ClubInfoText')[2], 'm_Parent'), 'rid'))]
        kids = [num(k[0][1]) for k in field(view[2], 'm_Children')]; after = t.by[kids[1 if small else kids.index(t.data('ClubInfoText')[0]) + 1]]
        box = t.box(view, 'FMWMoney', [HIDE, 'column-direction-normal', 'align-self-stretch', 'greyed-out-background-colour', 'sitiles-padding', 'report-states-card-states-save-load-generic', 'margin-bottom-12'], after)
        t.text(box, 'FMWMoneyTitle', ['heading-xsmall-14px'], form='구단 재정', path=MONEY[0][2])   # a text waits for its value, so the names go by one of the club
        for i, n, path in MONEY:
            if small and i in ('In', 'Out', 'LastIn', 'LastOut', 'End'): continue   # there it takes the room of the transfers
            r = t.box(box, 'FMWMoney' + i, ['row-direction-normal', 'align-self-stretch', 'fwn-row']); t.text(r, 'FMWMoneyName' + i, QUIET + ['fwn-name'], form=n, path=path); w = VALUE + ['fwn-end']
            if i == 'Status': t.text(r, 'FMWMoneyValue' + i, w, path=path)
            else: t.text(r, 'FMWMoneyValue' + i, w, form='[%cash#1]', path=path, kind='cash')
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
    """The photo with the number over the shirt, in the lists and on the pitches before and during a match. On the cards below a match the number lies in the coloured head itself:
    other mods move the shirt about, and a number hung on it was cut off then."""
    faces = Template(all['global'], 'WhereAreTheyNowPlayerThumbnail'); words = Template(all['gameworld'], 'PlayerCell')
    for name, path in SHIRTS['gameworld' if b is all['gameworld'] else 'global']:
        t = Template(b, name); shirt = shirt_of(t); box = t.add(shirt, 'UnityEngine.UIElements.VisualElement', 'FMWShirtFace', [HIDE], None, words); t.picture(box, 'FMWShirtPhoto', path, faces)
        t.text(t.data('title area frame') if name == 'SquadOverviewPlayerBlock' else box, 'FMWShirtNumber', [HIDE, 'body-xs-strong'], path=field(field(t.values(shirt), 'ShirtNumberBinding'), 'm_path'), like_in=words); t.done()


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


# The subject of each instruction, by the game's number for it: 0 passing, 1 running and space, 2 tempo and freedom, 3 shots, box and set pieces, 4 defending and goalkeeper.
TEAM = {1: 0, 3: 1, 4: 1, 5: 2, 6: 3, 7: 2, 8: 4, 9: 4, 10: 4, 11: 4, 12: 4, 15: 4, 16: 4, 17: 4, 18: 2, 19: 1, 20: 0, 21: 2, 22: 3, 23: 4, 24: 0, 25: 4, 26: 3, 27: 3, 29: 4, 30: 1, 100: 1}
OWN = {0: 1, 1: 1, 2: 1, 3: 1, 4: 2, 5: 0, 6: 3, 7: 0, 8: 2, 9: 3, 10: 3, 11: 4, 12: 4, 13: 4, 14: 4, 15: 3, 16: 3}


def subjects(b, all):
    """Behind each card of an instruction a ground in the colour of its subject: one for every number, of which only the right one shows."""
    donor = Template(b, 'TacticsPositionCombined'); like = shown(donor, 'has-player')
    for name, path, which in (('TeamInstructionTileTemplate_2x2', 'instructiontypeid', TEAM), ('TeamInstructionTileTemplate_2x1', 'instructiontypeid', TEAM), ('PlayerInstructionGroupTileBase_2x2', 'playerinstructiongroupid', OWN)):
        t = Template(b, name); card = t.data('tile-pending-state'); mark(card, 'fwn-subject'); box = t.add(card, 'UnityEngine.UIElements.VisualElement', 'FMWSubject', [HIDE], t.by[num(field(field(card[2], 'm_Children')[0], 'rid'))], Template(b, 'PlayerCell')); put(t.values(box), 'pickingMode', i32(1))
        for n, k in which.items(): put(t.values(t.add(t.when(box, 'FMWSubject%d' % n, ['fwn-ground'], path, IS, n, like, donor), 'UnityEngine.UIElements.VisualElement', 'FMWGround%d' % n, ['fwn-scene', 'fwn-ground-%d' % k], None, Template(b, 'PlayerCell'))), 'pickingMode', i32(1))
        t.done()


def tired(b, all):
    """Fatigue as a number. The game counts it from -500 (rested) to 1000 and cannot do sums in a screen, so the steps of five stand below each other in a window one line high:
    those that are reached show, and the last of them is the one to be seen."""
    donor = Template(b, 'TacticsPositionCombined'); like = shown(donor, 'has-player'); words = Template(b, 'PlayerReportFootednessBlock'); t = Template(b, 'PlayerFatigueIconCell')
    box = t.add(t.kind('SI.Bindable.SIImage'), 'UnityEngine.UIElements.VisualElement', 'FMWTired', [HIDE], None, Template(b, 'PlayerCell')); put(t.values(box), 'pickingMode', i32(1))
    for n in range(0, 101, 5): t.text(t.when(box, 'FMWTiredStep%d' % n, ['fwn-step'], 'binding', AT_LEAST, -100000 if n == 0 else 15 * n - 537, like, donor), 'FMWTired%d' % n, ['fwn-number'], form=str(n), path='binding', like_in=words)
    t.done()


def beside(b, all):
    """On the player's page, beside the signs of the cards for happiness, condition and training: the number the sign stands for."""
    words = Template(all['gameworld'], 'PlayerReportFootednessBlock'); own = ['fwn-beside']
    def one(t, sign, name, path): e = t.text(sign, name, [HIDE] + own, form='[%number#1]', path=path, like_in=words); put(t.values(e), 'pickingMode', i32(1)); return e
    if b is all['global']: t = Template(b, 'scaling-icons-condition-medium'); one(t, t.data('ShowHealthCondition'), 'FMWCondition', 'player.Condition'); t.done(); return
    t = Template(b, 'PlayerHappinessTile_2x2_Content'); one(t, t.kind('SI.Bindable.SIImage'), 'FMWMood', 'Player.Morale'); t.done()
    t = Template(b, 'TrainingOverviewTile_2x2'); e = one(t, t.data('game-concepts-trends-large-increase-positive_medium'), 'FMWTrained', 'Person'); rated = next(r for r in t.refs if r[1][0] == 'VisualElementAsset' and b'Person.PlayerTraining.TrainingRating' in inside(t.values(r)) and field(r[2], 'm_FullTypeName') == 'SI.Bindable.SIText')
    put(t.values(e), 'TextBinding', copy.deepcopy(field(t.values(rated), 'TextBinding'))); t.done()


def plain(b, all):
    """The shirt number without the plate in the colours of the kit, which no skin can change."""
    t = Template(b, 'data_display-player-report-header-squad number'); t.text(t.refs[1], 'FMWSquadNumber', [HIDE] + VALUE, form='[%number#1]', path='person.SquadNumber', like_in=Template(all['gameworld'], 'PlayerReportFootednessBlock')); t.done()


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


def still(b, all):
    """The game makes the tiles below the attributes wider to fill the page, another one with every shape of the window, and a rule cannot ask which. So they keep their least width
    here, and stand at the same place in every window; the skins lay them out from there. Their height grows by one step at most, and not at all in small windows. In the smallest
    arrangement the season and the career change places, so that the season is where it is in the others."""
    for n in STILL:
        o = next(o for o in b.obj if b.name(o) == n); v = b.open(o)
        for c in field(v, 'm_gridComponents'):
            if field(c, 'm_elementID') != 'PlayerAttributesBlock': put(field(c, 'm_maxSize'), 'x', field(field(c, 'm_minSize'), 'x')); put(field(c, 'm_maxSize'), 'y', i32(3 if n == STILL[0] else 2))
            if n == STILL[2] and field(c, 'm_elementID') in MOVED: put(field(c, 'm_location'), 'x', i32(MOVED[field(c, 'm_elementID')]))
        b.close(o, v)
MOVED = {'PlayerSeasonStats': 8, 'CareerStats': 6}
STILL = ['PlayerReportOverviewComposition-' + n for n in ('Large', 'Standard', 'Small')]
def stands(b): return any(num(field(field(c, 'm_maxSize'), 'x')) == 2 for o in b.obj if b.name(o) == STILL[0] for c in field(b.open(o), 'm_gridComponents'))


FILE = 'ui-visualtreeassets_assets_%svisualtreeassetpreload.bundle'
SCREENS = {'gameworld': (feet, chart, words, more, money, pitch, shirts, pictured, numbers, subjects, tired, beside), 'global': (names, state, term, shirts, pictured, beside, plain), 'tiles': (still,)}
LIGHT = {'letters': (ink,)}; WORK = {**SCREENS, **LIGHT}   # the last not with install.py dark
def file(k): return 'ui-tileslayouts_assets_all.bundle' if k == 'tiles' else FILE % k if k in SCREENS else 'initscene-assets_assets_all.bundle'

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
