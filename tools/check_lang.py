# Checks a translation against English: python tools/check_lang.py tr
# Same rules as the tests: keys English has, same {gaps}, same ~colour codes~ in order; lines.<code>.json moments and tokens.
import json, os, re, sys

root = os.path.join(os.path.dirname(os.path.abspath(__file__)), '..', 'src', 'Content')
FORMS = ('.one', '.few', '.many', '.other')
code_rx = re.compile(r'~[a-zA-Z_]+~')
gap_rx = re.compile(r'\{([^}]*)\}')


def gaps(t):
    return sorted(set(g for g in gap_rx.findall(t) if g != 'n'))


def codes(t):
    return [c for c in code_rx.findall(t) if c != '~n~']


def load(p):
    with open(p, encoding='utf-8-sig') as f:
        return json.load(f)


def main(code):
    en = load(os.path.join(root, 'lang', 'en.json'))
    path = os.path.join(root, 'lang', code + '.json')
    tr = load(path)
    bad = []
    for k, v in tr.items():
        base = k
        for f in FORMS:
            if k.endswith(f): base = k[:-len(f)] + '.other'; break
        e = en.get(k, en.get(base))
        if e is None: bad.append(k + ': not in English'); continue
        if not isinstance(v, str) or not v.strip(): bad.append(k + ': empty'); continue
        if gaps(e) != gaps(v): bad.append(k + ': gaps ' + str(gaps(e)) + ' vs ' + str(gaps(v)))
        if codes(e) != codes(v): bad.append(k + ': colour codes ' + ''.join(codes(e)) + ' vs ' + ''.join(codes(v)))
    plain = [k for k in en if not k.endswith(FORMS)]
    plural = sorted(set(k.rsplit('.', 1)[0] for k in en if k.endswith(FORMS)))
    missing = [k for k in plain if k not in tr] + [p for p in plural if not any(p + f in tr for f in FORMS)]
    lp = os.path.join(root, 'lang', 'lines.' + code + '.json')
    if os.path.exists(lp):
        en_l, tr_l = load(os.path.join(root, 'lines.json')), load(lp)
        for m, lines in tr_l.items():
            if m not in en_l: bad.append('lines ' + m + ': not an English moment'); continue
            allowed = set(g for line in en_l[m] for g in gap_rx.findall(line))
            for line in lines:
                extra = set(gap_rx.findall(line)) - allowed
                if extra: bad.append('lines ' + m + ': unknown tokens ' + str(sorted(extra)) + ' in ' + line)
        missing += ['lines ' + m for m in en_l if m not in tr_l]
    else:
        missing.append('lines.' + code + '.json (whole file)')
    for b in bad: print('BAD', b)
    for m in missing[:40]: print('MISSING', m)
    print(code + ':', len(tr), 'lines,', len(bad), 'problems,', len(missing), 'missing')
    return 1 if bad else 0


if __name__ == '__main__':
    sys.exit(main(sys.argv[1]))
