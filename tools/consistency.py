"""Find strings whose English mentions a tower/hero/bloon/term but whose Hebrew doesn't use the canonical name.
Comparison is on the consonant skeleton (nikud stripped) so prefixes/construct forms still match when listed."""
import json, glob, re, sys, unicodedata
R = '/Users/rodikh/BLTD'
en = json.load(open(f'{R}/research/english_loc/textTable.json', encoding='utf-8'))
he = {}
src = {}
for f in sorted(glob.glob(f'{R}/mod/translations/*.json')):
    if f.split('/')[-1][0].isupper(): continue
    d = json.load(open(f, encoding='utf-8'))
    he.update(d); src.update({k: f.split('/')[-1] for k in d})
strip = lambda s: re.sub(r'[֑-ׇ]', '', s)
# English pattern -> accepted Hebrew skeletons (any match is OK)
names = {}
for key in ['DartMonkey','BoomerangMonkey','BombShooter','TackShooter','IceMonkey','GlueGunner','Desperado','SniperMonkey','MonkeySub','MonkeyBuccaneer','MonkeyAce','HeliPilot','MortarMonkey','DartlingGunner','WizardMonkey','SuperMonkey','NinjaMonkey','Alchemist','Druid','Mermonkey','BananaFarm','SpikeFactory','MonkeyVillage','EngineerMonkey','BeastHandler',
            'AdmiralBrickell','Adora','Benjamin','CaptainChurchill','Corvus','Etienne','Ezili','Geraldo','Gwendolin','ObynGreenfoot','PatFusty','Psi','Quincy','Rosalia','Sauda','Silas','StrikerJones']:
    e = en[key]
    forms = {strip(he[key])}
    if key + 's' in he: forms.add(strip(he[key + 's']))
    # first word of hero names is enough (e.g. "Obyn")
    first = e.split()[0] if key in ('ObynGreenfoot','StrikerJones','PatFusty','AdmiralBrickell','CaptainChurchill') else None
    pat = re.escape(e) + r's?'
    if first and key not in ('AdmiralBrickell','CaptainChurchill'): pat = r'\b' + re.escape(first) + r'\b'
    if key == 'AdmiralBrickell': pat = r'\bBrickell\b'
    if key == 'CaptainChurchill': pat = r'\bChurchill\b'
    hforms = set(forms)
    if first or key in ('AdmiralBrickell','CaptainChurchill'):
        hforms |= {strip(he[key]).split()[-1] if key in ('AdmiralBrickell','CaptainChurchill') else strip(he[key]).split()[0]}
    names[key] = (re.compile(pat, re.I), hforms)
problems = []
for k, h in he.items():
    e = en.get(k, '')
    hs = strip(h)
    for name, (pat, forms) in names.items():
        if k in (name, name + 's'): continue
        if pat.search(e) and not any(f in hs for f in forms):
            problems.append(dict(key=k, file=src[k], term=en[name], expected=sorted(forms), en=e, he=h))
json.dump(problems, open(f'{R}/research/consistency_issues.json', 'w', encoding='utf-8'), ensure_ascii=False, indent=1)
from collections import Counter
print(len(problems), 'issues'); print(Counter(p['term'] for p in problems).most_common(45))
