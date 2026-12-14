"""Fronts & Rivals: builds the gang wardrobe extras (hats, glasses, chains, ties, watches, attack masks) into
src/Content/outfits.json from the game's own clothing names (github.com/root-cause/v-clothingnames).

Every piece is picked by its exact in-game name ("Dark Green Wool Beanie", "Gold Chain"...), never by a guessed number,
so the file can be rebuilt any time:

    python tools/OutfitBuilder/build_extras.py <folder with the v-clothingnames json files>

Missing files are downloaded into that folder first. In the game, every piece is still checked against the player's
copy before anyone wears it (Wardrobe.SelfCheck), so a piece a game version lacks is simply skipped.
"""
import io, json, os, sys, urllib.request

SRC = 'https://raw.githubusercontent.com/root-cause/v-clothingnames/master/'
FILES = {
    ('hat', 'm'): 'props_male_hats', ('hat', 'f'): 'props_female_hats',
    ('glasses', 'm'): 'props_male_glasses', ('glasses', 'f'): 'props_female_glasses',
    ('watch', 'm'): 'props_male_watches', ('watch', 'f'): 'props_female_watches',
    ('neck', 'm'): 'male_accessories', ('neck', 'f'): 'female_accessories',
    ('mask', 'm'): 'masks_male', ('mask', 'f'): 'masks_female',
}

# The mod's colour keys and the words the game's clothing names use for them, best match first.
# Includes GTA Online's 26-colour shop palette names (Ice, Scarlet, Tangerine, Lemon, Emerald, Hot Pink, Amber, Azure).
COLOUR_WORDS = {
    'white': ['White', 'Ice'], 'red': ['Red', 'Scarlet'], 'orange': ['Orange', 'Tangerine'], 'yellow': ['Yellow', 'Lemon'],
    'green': ['Green', 'Emerald'], 'forest': ['Dark Green', 'Forest', 'Green'], 'teal': ['Teal'],
    'lightblue': ['Sky Blue', 'Light Blue', 'Baby Blue'], 'blue': ['Royal Blue', 'Blue'], 'purple': ['Purple'],
    'pink': ['Pink', 'Hot Pink'], 'burgundy': ['Burgundy', 'Maroon'], 'gold': ['Gold', 'Amber'], 'cyan': ['Cyan'],
    'lime': ['Lime', 'Lime Green'], 'lavender': ['Lavender'], 'brightblue': ['Blue', 'Azure', 'Royal Blue'],
    'black': ['Black'], 'grey': ['Gray', 'Grey'],
}


def load(folder, name):
    path = os.path.join(folder, name + '.json')
    if not os.path.exists(path):
        urllib.request.urlretrieve(SRC + name + '.json', path)
    return json.load(io.open(path, encoding='utf-8'))


def by_name(data, exact):
    """(drawable, texture) of the piece with exactly this name, or None."""
    for d, tex in data.items():
        for t, v in tex.items():
            if (v.get('Localized') or '') == exact:
                return int(d), int(t)
    return None


def coloured(data, type_name, fallback=None):
    """One drawable of '<colour> <type_name>' with a texture per colour key; the drawable with the most colours wins.
    fallback: a colour key whose texture stands in for colours the piece doesn't come in (e.g. black masks)."""
    best = None
    for d, tex in data.items():
        found = {}
        for key, words in COLOUR_WORDS.items():
            for w in words:
                hit = [int(t) for t, v in tex.items() if (v.get('Localized') or '') == w + ' ' + type_name]
                if hit:
                    found[key] = hit[0]
                    break
        if found and (best is None or len(found) > len(best[1])):
            best = (int(d), found)
    if best is None:
        return None
    piece = {'d': best[0], 't': best[1]}
    if fallback and fallback in best[1]:
        piece['t0'] = best[1][fallback]
        piece['fallback'] = True
    return piece


def fixed(data, *names):
    out = []
    for n in names:
        hit = by_name(data, n)
        if hit:
            out.append({'d': hit[0], 't0': hit[1]})
    return out


# What the Full Test's pictures showed in the game (2026-12-12): the clothes data gives the best arms for a top, but not
# what fits under it. (gender, top) -> (under-layer, arms or None to keep them)
SEEN_IN_GAME = {
    ('m', 510): ('none', 112),    # fleece gilet: the data's arms are hands only, the biker gilet's are whole
    ('f', 550): ('none', 132),
    ('m', 424): ('none', None),   # a tank pokes through the belt
    ('m', 244): ('none', None),   # ...and out at the waist
    ('m', 428): ('plain', None),  # worn open: with nothing under it the chest is a black hole
    ('m', 508): ('shirt', None),  # ...and over a tank there's a black hole at the neck
    ('f', 458): ('plain', None),  # worn open: needs a shirt
    ('f', 548): ('plain', None),
    ('f', 451): ('plain', None),  # the blouse pokes through the cardigan and stops at the ribs
    ('f', 137): ('suit', None),   # the only white shirt that stays inside the double-breasted jacket
}


def seen_in_game(data):
    data['neutral']['f']['under']['suit'] = {'d': 216, 't': 0}
    for looks in data['styles'].values():
        for look in looks:
            top = [p['d'] for p in look['parts'] if p['c'] == 11]
            fix = SEEN_IN_GAME.get((look['g'], top[0])) if top else None
            if not fix: continue
            look['under'] = fix[0]
            if fix[1] is not None:
                for p in look['parts']:
                    if p['c'] == 3: p['d'], p['t0'] = fix[1], 0
    # No chain over the buttoned shirt the open collar is worn with now.
    for pieces in data['extras'].values():
        for piece in pieces:
            if piece.get('tops'): piece['tops']['f'] = [t for t in piece['tops']['f'] if t not in (458, 459)]


def main():
    folder = sys.argv[1] if len(sys.argv) > 1 else os.path.join(os.path.dirname(__file__), 'cache')
    os.makedirs(folder, exist_ok=True)
    D = {k: load(folder, v) for k, v in FILES.items()}

    def both(fn):
        return {'m': fn('m'), 'f': fn('f')}

    beanie = both(lambda g: [coloured(D[('hat', g)], 'Wool Beanie')])
    trucker_fwd = both(lambda g: [coloured(D[('hat', g)], 'Trucker Forwards')])
    trucker_back = both(lambda g: [coloured(D[('hat', g)], 'Trucker Backwards')])
    hats_street = both(lambda g: beanie[g] + trucker_fwd[g] + trucker_back[g])
    shades_biker = both(lambda g: fixed(D[('glasses', g)], 'Black Wraparounds', 'Black Winter Shades') if g == 'm'
                        else fixed(D[('glasses', g)], 'Black Aviators'))
    shades_smart = both(lambda g: fixed(D[('glasses', g)], 'Gold Aviators', 'Black Summer Shades') if g == 'm'
                        else fixed(D[('glasses', g)], 'Gold Aviators', 'Black Aviators'))
    chain = both(lambda g: fixed(D[('neck', g)], 'Gold Chain', 'Silver Chain') if g == 'm'
                 else fixed(D[('neck', g)], 'Gold Necklace', 'Silver Necklace',
                            'Gold Loose Link Chain', 'Platinum Loose Link Chain',
                            'Gold Belcher Chain', 'Platinum Belcher Chain',
                            'Gold Pretzel Chain', 'Platinum Pretzel Chain',
                            'Gold Curb Chain', 'Platinum Curb Chain'))
    gold_chain = both(lambda g: fixed(D[('neck', g)], 'Gold Chain') if g == 'm'
                      else fixed(D[('neck', g)], 'Gold Necklace', 'Gold Loose Link Chain', 'Gold Belcher Chain', 'Gold Curb Chain'))
    watch = both(lambda g: fixed(D[('watch', g)], 'Gold Watch') if g == 'm' else fixed(D[('watch', g)], 'Gold Fashion'))
    tie = both(lambda g: [coloured(D[('neck', g)], 'Tie')] if g == 'm' else [coloured(D[('neck', g)], 'Skinny Tie')])
    mask_colour = both(lambda g: [coloured(D[('mask', g)], 'Face Bandana', fallback='black')])
    mask_skull = both(lambda g: fixed(D[('mask', g)], 'Skull Face Bandana'))
    skull_cap = both(lambda g: fixed(D[('hat', g)], 'Skull Cap'))
    trilby = both(lambda g: [coloured(D[('hat', g)], 'Trilby')] if g == 'm' else [])

    def clean(items):
        return {g: [x for x in v if x] for g, v in items.items()}

    open_collar = {'m': [], 'f': []}
    for g, f in (('m', 'male_tops'), ('f', 'female_tops')):
        tops = load(folder, f)
        suffixes = ('Revere Collar',) if g == 'm' else ('Revere Collar', 'Dotted Tank')
        open_collar[g] = sorted(int(k) for k, tex in tops.items()
                                if any((v.get('Localized') or '').endswith(suffixes) for v in tex.values()))

    def piece(slot, chance, items, only=None, when=None, tops=None):
        p = {'slot': slot, 'chance': chance}
        if tops: p['tops'] = tops    # only with these tops (a chain shows on an open collar, clips through a hoodie)
        if only: p['only'] = only    # under-layer the look needs (a tie needs a shirt collar)
        if when: p['when'] = when    # 'attack': only on people hitting your fronts
        p.update(clean(items))
        return p

    extras = {
        # Each crew looks like nobody else:
        # Dead Kings: street. A green beanie, chains, and a plain green face bandana pulled up for a hit.
        'CK': [piece('hat', 0.45, beanie), piece('neck', 0.8, chain, tops=open_collar), piece('mask', 1.0, mask_colour, when='attack')],
        # Hellfire MC: bikers. A biker skull cap (half helmet), black wraparounds, and a skull-print bandana for a hit.
        'IR': [piece('hat', 0.4, skull_cap), piece('glasses', 0.55, shades_biker), piece('mask', 1.0, mask_skull, when='attack')],
        # Vinewood Elite: money. A royal blue trilby on some of the men, a blue tie with every shirt, aviators.
        # No masks: they don't hide their faces.
        'VS': [piece('hat', 0.35, trilby), piece('neck', 1.0, tie, only='shirt'), piece('glasses', 0.5, shades_smart)],
        # Your crew, in your colour.
        'player_street': [piece('hat', 0.45, hats_street), piece('neck', 0.8, chain, tops=open_collar)],
        'player_biker': [piece('hat', 0.35, skull_cap), piece('glasses', 0.5, shades_biker)],
        'player_smart': [piece('hat', 0.3, trilby), piece('neck', 1.0, tie, only='shirt'), piece('glasses', 0.4, shades_smart)],
        'player_club': [piece('neck', 0.75, chain, tops=open_collar), piece('glasses', 0.4, shades_smart), piece('watch', 0.35, watch)],
        'player_tactical': [piece('hat', 1.0, hats_street), piece('glasses', 0.4, shades_biker)],
        # Bosses and lieutenants: a step up, so you can pick them out in a fight.
        'lead': [piece('neck', 1.0, gold_chain, tops=open_collar), piece('watch', 1.0, watch), piece('glasses', 1.0, shades_smart)],
    }

    path = os.path.join(os.path.dirname(__file__), '..', '..', 'src', 'Content', 'outfits.json')
    data = json.load(io.open(path, encoding='utf-8'))
    data['extras'] = extras

    # Hair: a wide range of real cuts by their game names (first drawable with that name), and short cuts for anyone
    # under a hat or helmet, so long hair never pokes through.
    hair_m = load(folder, 'male_hair'); hair_f = load(folder, 'female_hair')
    def hair_ids(d, names):
        out = []
        for n in names:
            for k, tex in d.items():
                if any((v.get('Localized') or '').startswith(n) for v in tex.values()):
                    out.append(int(k)); break
        return sorted(set(out))
    data['hair'] = {
        'm': hair_ids(hair_m, ['Buzzcut', 'Faux Hawk', 'Hipster Shaved', 'Side Parting Spiked', 'Shorter Cut', 'Biker',
                               'Ponytail', 'Cornrows', 'Slicked', 'Short Brushed', 'Spikey', 'Caesar', 'Chopped', 'Dreads',
                               'Long Hair', 'Shaggy Curls', 'Surfer Dude', 'Short Side Part', 'High Slicked Sides',
                               'Long Slicked', 'Hipster Youth', 'Mullet', 'Classic Cornrows', 'Palm Cornrows', 'Hightop',
                               'Loose Swept Back', 'Undercut Swept Back', 'Undercut Swept Side', 'Mod', 'Flattop',
                               'Military Buzzcut', 'Afro Faded', 'Two Block', 'Short Curls Fade']),
        'f': hair_ids(hair_f, ['Short', 'Layered Bob', 'Pigtails', 'Ponytail', 'Braided Mohawk', 'Braids', 'Bob',
                               'Faux Hawk', 'French Twist', 'Long Bob', 'Loose Tied', 'Pixie', 'Shaved Bangs', 'Top Knot',
                               'Wavy Bob', 'Messy Bun', 'Tight Bun', 'Twisted Bob', 'Big Bangs', 'Pinched Cornrows',
                               'Leaf Cornrows', 'Wave Braids', 'Coil Braids', 'Rolled Quiff', 'Loose Swept Back',
                               'Undercut Swept Back', 'Neat Bun', 'Short Bob', 'Afro']),
    }
    # Uniforms: each crew wears one outfit, the same item in the same named colour for everyone, with the same
    # trousers and shoes; faces, hair, beards and the odd hat or shades make them individuals. Your crew has uniforms
    # of its own (looks marked "uniform"), each in all 19 colours, and never wears a rival crew's.
    UNIFORM = {'CK': {'m': 384, 'f': 407}, 'IR': {'m': 424, 'f': 452}, 'VS': {'m': 140, 'f': 137}}
    PLAYER_STYLES = {'player_street': 'CK', 'player_biker': 'IR', 'player_smart': 'VS'}
    # Street a baseball jacket, Biker a fleece gilet over a tank, Smart a cardigan with a shirt and tie.
    PLAYER_UNIFORM = {'player_street': {'m': 499, 'f': 538}, 'player_biker': {'m': 510, 'f': 550}, 'player_smart': {'m': 423, 'f': 451}}
    def top_of(look):
        return next((p['d'] for p in look['parts'] if p['c'] == 11), None)
    styles = data['styles']
    for crew, tops in UNIFORM.items():
        kept, seen = [], set()
        for look in styles[crew]:
            if top_of(look) == tops[look['g']] and look['g'] not in seen:
                seen.add(look['g'])
                look['uniform'] = True
                look['legs'] = (look.get('legs') and crew.lower()) or look.get('legs')
                look['shoes'] = crew.lower()
                # Seen in the game: these don't look like their names (the "blue" and "light blue" vests are grey, the
                # "green" one is the forest green one, the sky blue hoodie is nearly white).
                for p in look['parts']:
                    if not p.get('t'): continue
                    for key in {'IR': ('blue', 'lightblue', 'green'), 'CK': ('lightblue',)}.get(crew, ()): p['t'].pop(key, None)
                    if crew == 'CK': p['t'].update(purple=24, pink=7)  # Dark Purple and Hot Pink: "Purple" is magenta, "Pink" nearly white
                kept.append(look)
        assert len(kept) == 2, (crew, len(kept))
        styles[crew] = kept
    # Vinewood Elite: a black long suit jacket for everyone, the colour in the trousers (blue chinos for men, the blue
    # suit trousers for women), a shirt and a tie in the colour.
    tops_m = load(folder, 'male_tops'); tops_f = load(folder, 'female_tops')
    legs_m = load(folder, 'male_legs'); legs_f = load(folder, 'female_legs')
    for look in styles['VS']:
        g = look['g']
        jacket = by_name(tops_m if g == 'm' else tops_f, 'Black Long Suit')
        trousers = coloured(legs_m, 'Chinos') if g == 'm' else coloured(legs_f, 'Suit')
        assert jacket and trousers and 'blue' in trousers['t'], (g, jacket, trousers)
        trousers['t'].pop('lightblue', None)  # pale mint on men, teal on women
        parts = [p for p in look['parts'] if p['c'] not in (11, 4)]
        parts.insert(0, {'c': 11, 'd': jacket[0], 't0': jacket[1]})
        parts.append({'c': 4, 'd': trousers['d'], 't': trousers['t']})
        look['parts'] = parts
        look['legs'] = None   # the coloured trousers are part of the look
        if g == 'f': look['under'] = 'plain'  # the plain White Shirt: the White Blouse's collar flares out of this jacket
    styles.pop('player_mixed', None)   # ticking several styles does this now
    data['femaleChance'].pop('player_mixed', None)
    uni_cat = {'player_street': ('str_uni', 'street', 'street'), 'player_biker': ('bik_uni', 'biker', 'boots'), 'player_smart': ('smt_uni', 'suit', 'formal')}
    for pstyle, crew in PLAYER_STYLES.items():
        out = []
        for look in styles[pstyle]:
            g = look['g']
            if top_of(look) == UNIFORM[crew][g]: continue   # the rival's own uniform
            look.pop('uniform', None)
            if top_of(look) == PLAYER_UNIFORM[pstyle][g]:
                plain = json.loads(json.dumps(look))        # the same top on Varied keeps the mix of trousers and shoes
                if plain['legs'] == uni_cat[pstyle][0]: plain['legs'], plain['shoes'] = uni_cat[pstyle][1:]
                uni = json.loads(json.dumps(plain))
                uni['uniform'] = True; uni['legs'] = uni['shoes'] = uni_cat[pstyle][0]
                if not any(o.get('uniform') and o['g'] == g for o in out): out.append(uni)
                continue
            out.append(look)
        styles[pstyle] = out
        assert [o['g'] for o in out if o.get('uniform')] == ['m', 'f'] or sorted(o['g'] for o in out if o.get('uniform')) == ['f', 'm'], pstyle
    for g in ('m', 'f'):
        n = data['neutral'][g]
        for key, legs_cat, shoes_cat in uni_cat.values():
            n['legs'][key] = n['legs'][legs_cat][:1]; n['shoes'][key] = n['shoes'][shoes_cat][:1]
    # one pair of trousers and shoes per crew (the first of the style's own neutral lists)
    base = {'CK': 'street', 'IR': 'biker', 'VS': 'suit'}
    base_shoes = {'CK': 'street', 'IR': 'boots', 'VS': 'formal'}
    for g in ('m', 'f'):
        n = data['neutral'][g]
        for crew, cat in base.items():
            n['legs'][crew.lower()] = n['legs'][cat][:1]
            n['shoes'][crew.lower()] = n['shoes'][base_shoes[crew]][:1]

    # ---- 3.5: Club and Tactical styles (built from the verified v-clothingnames + v-besttorso datasets) ----
    bt_m = load(folder, 'besttorso_male'); bt_f = load(folder, 'besttorso_female')
    shoes_m = load(folder, 'male_shoes'); shoes_f = load(folder, 'female_shoes')

    def torso_part(bt, drawable):
        entry = bt.get(str(drawable), {}).get('0', {})
        assert 'BestTorsoDrawable' in entry, ('missing besttorso', drawable)
        return {'c': 3, 'd': int(entry['BestTorsoDrawable']), 't0': int(entry.get('BestTorsoTexture', 0))}

    def coloured_top(tops, drawable):
        tex = tops[str(drawable)]
        found = {}
        for key, words in COLOUR_WORDS.items():
            for w in words:
                hit = [int(t) for t, v in tex.items() if (v.get('Localized') or '').startswith(w + ' ')]
                if hit:
                    found[key] = hit[0]
                    break
        assert len(found) == 19, (drawable, len(found), set(COLOUR_WORDS) - set(found))
        return {'c': 11, 'd': drawable, 't': found}

    def fixed_top(tops, exact_name):
        hit = by_name(tops, exact_name)
        assert hit is not None, ('missing top', exact_name)
        return {'c': 11, 'd': hit[0], 't0': hit[1]}, hit[0]

    def piece_list(pool_data, *names):
        out = []
        for nm in names:
            hit = by_name(pool_data, nm)
            assert hit is not None, ('missing neutral piece', nm)
            out.append({'d': hit[0], 't': hit[1]})
        return out

    # Neutral legs and shoes for Club and Tactical.
    data['neutral']['m']['legs']['club'] = data['neutral']['m']['legs']['suit'] + data['neutral']['m']['legs']['street'][:2]
    data['neutral']['f']['legs']['club'] = piece_list(legs_f, 'Black Skinny', 'Black Leggings', 'Dark Slacks')
    data['neutral']['f']['legs'].pop('club_dress', None)
    data['neutral']['m']['legs']['tactical'] = piece_list(legs_m, 'Black Combat Pants', 'Charcoal Combat Pants', 'Gray Combat Pants', 'Black Cargo', 'Olive Cargo')
    data['neutral']['m']['legs']['tac_uni'] = piece_list(legs_m, 'Black Combat Pants')
    data['neutral']['f']['legs']['tactical'] = piece_list(legs_f, 'Black Combat Pants', 'Charcoal Combat Pants', 'Gray Combat Pants', 'Black Cargos', 'Olive Cargos')
    data['neutral']['f']['legs']['tac_uni'] = piece_list(legs_f, 'Black Combat Pants')
    data['neutral']['m']['shoes']['tactical'] = piece_list(shoes_m, 'Black Tactical Boots', 'Charcoal Tactical Boots', 'Sage Tactical Boots')
    data['neutral']['m']['shoes']['tac_uni'] = piece_list(shoes_m, 'Black Tactical Boots')
    data['neutral']['f']['shoes']['tactical'] = piece_list(shoes_f, 'Black Tactical Boots', 'Charcoal Tactical Boots', 'Sage Tactical Boots')
    data['neutral']['f']['shoes']['tac_uni'] = piece_list(shoes_f, 'Black Tactical Boots')

    # Club: 19 colours, both genders. Matching uniform = Revere Collar (405 m / 429 f). Clothes you can fight in: no
    # dresses, and not the open baseball jacket (500/539) with nothing under it.
    club_looks = []
    for d, under, legs_cat, shoes_cat, uni in [
        (405, 'none', 'club_uni', 'club_uni', True),
        (405, 'none', 'club', 'formal', False),
        (428, 'none', 'club', 'formal', False),
        (423, 'shirt', 'suit', 'formal', False),
        (499, 'none', 'street', 'street', False),
        (510, 'plain', 'street', 'street', False),
    ]:
        look = {'g': 'm', 'parts': [coloured_top(tops_m, d), torso_part(bt_m, d)], 'under': under, 'legs': legs_cat, 'shoes': shoes_cat}
        if uni: look['uniform'] = True
        club_looks.append(look)
    for d, under, legs_cat, shoes_cat, uni in [
        (429, 'none', 'club_uni', 'club_uni', True),
        (429, 'none', 'club', 'formal', False),
        (458, 'none', 'club', 'formal', False),
        (451, 'shirt', 'club', 'formal', False),
        (538, 'none', 'street', 'street', False),
        (575, 'none', 'club', 'formal', False),
    ]:
        look = {'g': 'f', 'parts': [coloured_top(tops_f, d), torso_part(bt_f, d)], 'under': under, 'legs': legs_cat, 'shoes': shoes_cat}
        if uni: look['uniform'] = True
        club_looks.append(look)
    styles['player_club'] = club_looks
    for g in ('m', 'f'):
        n = data['neutral'][g]
        n['legs']['club_uni'] = n['legs']['club'][:1]; n['shoes']['club_uni'] = n['shoes']['formal'][:1]

    # Street, Varied: a black hoodie with joggers in your colour (the Dead Kings wear theirs the other way round).
    styles['player_street'] = [l for l in styles['player_street'] if not any(p['c'] == 4 for p in l['parts'])]
    for g, tops, legs, bt, joggers in (('m', tops_m, legs_m, bt_m, 173), ('f', tops_f, legs_f, bt_f, 185)):
        hoodie, d = fixed_top(tops, 'Black Pullover Hoodie')
        jog = dict(coloured_top(legs, joggers), c=4)
        styles['player_street'].append({'g': g, 'parts': [hoodie, torso_part(bt, d), jog], 'under': 'none', 'legs': None, 'shoes': 'street'})

    # Tactical: neutral combat gear with hatColour=True (guaranteed 19-colour beanie or trucker cap carries crew colour).
    tac_looks = []
    for exact, under, legs_cat, shoes_cat, uni in [
        ('Black Combat Top', 'none', 'tac_uni', 'tac_uni', True),
        ('Charcoal Combat Top', 'none', 'tactical', 'tactical', False),
        ('Black Combat Sweater', 'none', 'tactical', 'tactical', False),
        ('Black Tactical Blouson', 'plain', 'tactical', 'tactical', False),
        ('Black Closed Field', 'none', 'tactical', 'tactical', False),
        ('Black Open Field', 'plain', 'tactical', 'tactical', False),
    ]:
        top_m, dm = fixed_top(tops_m, exact)
        look_m = {'g': 'm', 'parts': [top_m, torso_part(bt_m, dm)], 'under': under, 'legs': legs_cat, 'shoes': shoes_cat, 'hatColour': True}
        if uni: look_m['uniform'] = True
        tac_looks.append(look_m)

        top_f, df = fixed_top(tops_f, exact)
        look_f = {'g': 'f', 'parts': [top_f, torso_part(bt_f, df)], 'under': under, 'legs': legs_cat, 'shoes': shoes_cat, 'hatColour': True}
        if uni: look_f['uniform'] = True
        tac_looks.append(look_f)
    styles['player_tactical'] = tac_looks

    data.setdefault('femaleChance', {})
    data['femaleChance']['player_club'] = 0.45
    data['femaleChance']['player_tactical'] = 0.35

    data['hatHair'] = {
        'm': hair_ids(hair_m, ['Buzzcut', 'Shorter Cut', 'Short Brushed', 'Caesar', 'Short Side Part', 'Military Buzzcut', 'Cornrows']),
        'f': hair_ids(hair_f, ['Short', 'Pixie', 'Tight Bun', 'Pinched Cornrows', 'Short Bob']),
    }
    seen_in_game(data)
    io.open(path, 'w', encoding='utf-8', newline='').write(json.dumps(data, indent=1, ensure_ascii=False) + '\n')
    for style, pieces in extras.items():
        print(style, [(p['slot'], {g: [(x['d'], len(x.get('t', {})) or 'fixed') for x in p[g]] for g in ('m', 'f')}) for p in pieces])


if __name__ == '__main__':
    main()
