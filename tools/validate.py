"""
Validate translation JSON files against the English source table.

usage: validate.py FILE.json [FILE.json ...]     (exit 1 on errors)

Checks per entry:
  * key exists in the English table
  * formatting tokens ({0}, \n, <tags>, [Key] refs, %s) preserved (same multiset)
  * text is Hebrew, no stray Latin words (except tokens)
  * nikud: every Hebrew word of 2+ letters carries vowel marks
"""
import json, re, sys, collections, unicodedata

import os, urllib.request
ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
SRC = os.path.join(ROOT, 'research', 'english_loc', 'textTable.json')
# English text table of BTD6 v58.1 as exported by BTD Mod Helper (not redistributed in this repo)
SRC_URL = ('https://raw.githubusercontent.com/Btd6ModHelper/btd6-game-data/'
           'ecbe17b39eea7218afee4963bc4129abc6da0df2/textTable.json')


def ensure_source():
    if not os.path.exists(SRC):
        os.makedirs(os.path.dirname(SRC), exist_ok=True)
        print('downloading English text table ->', SRC)
        urllib.request.urlretrieve(SRC_URL, SRC)
TAGS = r'(?:b|i|u|s|color|size|sprite|br|link|font|mark|sup|sub|align|cspace|indent|line-height|lowercase|uppercase|smallcaps|allcaps|nobr|noparse|style|voffset|width|margin|pos|rotate|space|gradient|alpha|material|mspace|page)'
TOKEN = re.compile(r'\{\d+\}|%[sd]|\n|\\n|</?' + TAGS + r'\b[^<>]{0,80}>|<#[0-9a-fA-F]{3,8}>|\[[A-Za-z][A-Za-z0-9 _-]*\]')
HEB_LETTER = re.compile(r'[א-ת]')
WORD = re.compile(r'[א-ת֑-ׇ]+')
MARK = re.compile(r'[ְ-ׇּׁׂ]')
# brand-ish tokens that may stay Latin
ALLOWED_LATIN = re.compile(r'^(MOAB|BFB|ZOMG|DDT|BAD|XP|MK|CHIMPS|x\d+|\d+x)$', re.I)


def check_value(key, he, en):
    errs, warns = [], []
    if not isinstance(he, str) or not he.strip():
        return ['empty value'], warns
    a = collections.Counter(t.replace('\\n', '\n') for t in TOKEN.findall(en))
    b = collections.Counter(t.replace('\\n', '\n') for t in TOKEN.findall(he))
    # line breaks may be dropped/added freely; only check other tokens
    for c in (a, b):
        c.pop('\n', None)
    if a != b:
        errs.append(f'tokens differ: en={dict(a)} he={dict(b)}')
    stripped = TOKEN.sub(' ', he)
    if not HEB_LETTER.search(stripped) and HEB_LETTER.search(stripped) is None and re.search('[A-Za-z]', en):
        if re.search('[A-Za-z]{2,}', stripped):
            errs.append('no Hebrew text')
    for w in re.findall(r'[A-Za-z][A-Za-z0-9\-]*', stripped):
        if not ALLOWED_LATIN.match(w):
            warns.append(f'latin word {w!r}')
    for w in WORD.findall(stripped):
        letters = len(HEB_LETTER.findall(w))
        marks = len(MARK.findall(w))
        if letters >= 2 and marks == 0:
            errs.append(f'no nikud: {w}')
        elif letters >= 4 and marks < letters // 3:
            warns.append(f'sparse nikud: {w}')
    if re.search(r'[֑-֯]', he):
        errs.append('contains cantillation marks')
    if '־' in he:
        warns.append('maqaf used')
    return errs, warns


def main(paths):
    ensure_source()
    en = json.load(open(SRC, encoding='utf-8'))
    total_e = total_w = n = 0
    for p in paths:
        try:
            data = json.load(open(p, encoding='utf-8'))
        except Exception as e:
            print(f'{p}: JSON ERROR {e}'); total_e += 1; continue
        for k, v in data.items():
            if k.startswith('_'):
                continue
            n += 1
            if k not in en:
                print(f'{p}: [{k}] ERROR unknown key'); total_e += 1; continue
            errs, warns = check_value(k, v, en[k])
            for e in errs:
                print(f'{p}: [{k}] ERROR {e}'); total_e += 1
            for w in warns:
                print(f'{p}: [{k}] warn {w}'); total_w += 1
    print(f'checked {n} entries: {total_e} errors, {total_w} warnings')
    return 1 if total_e else 0


if __name__ == '__main__':
    sys.exit(main(sys.argv[1:]))
