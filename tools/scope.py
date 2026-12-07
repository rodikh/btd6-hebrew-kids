import json,re,sys,collections,os
R='/Users/rodikh/BLTD/research'
t=json.load(open(f'{R}/english_loc/textTable.json',encoding='utf-8')); t.pop('$type',None)
files=open(f'{R}/gamedata_files.txt').read().split('\n')
towers=sorted({f.split('/')[1] for f in files if f.startswith('Towers/')})
upgrades=sorted({os.path.basename(f)[:-5] for f in files if f.startswith('Upgrades/')})
maps=sorted({os.path.basename(f)[:-5] for f in files if f.startswith('Maps/')})
powers=sorted({os.path.basename(f)[:-5] for f in files if f.startswith('Powers/')})
bloons=sorted({os.path.basename(f)[:-5] for f in files if f.startswith('Bloons/')})
print('towers',len(towers),towers)
print('maps',maps[:10]); print('powers',powers); print('bloons',bloons[:30])
hero_lvl=[u for u in upgrades if re.match(r'^\d+ ',u)]
tower_up=[u for u in upgrades if u not in hero_lvl]
print('tower upgrades',len(tower_up), tower_up[:20])

tower_up=[u for u in tower_up if not re.search(r' Upgrade \d+$',u)]
cats=collections.OrderedDict()
def add(cat,keys):
    s=cats.setdefault(cat,[])
    for k in keys:
        if k in t and t[k].strip() and k not in s: s.append(k)
BASE=['DartMonkey','BoomerangMonkey','BombShooter','TackShooter','IceMonkey','GlueGunner','Desperado','SniperMonkey','MonkeySub','MonkeyBuccaneer','MonkeyAce','HeliPilot','MortarMonkey','DartlingGunner','WizardMonkey','SuperMonkey','NinjaMonkey','Alchemist','Druid','Mermonkey','BananaFarm','SpikeFactory','MonkeyVillage','EngineerMonkey','BeastHandler']
HEROES=[h for h in towers if f'{h} Level 2 Description' in t]
print('heroes',HEROES)
for x in BASE: add('towers',[x,x+'s',x+' Description',x+' Short Description'])
add('upgrades',[k for u in tower_up for k in (u,u+' Description')])
for h in HEROES:
    add('heroes',[h,h+'s',h+' Description',h+' Short Description']+[f'{h} Level {n} Description' for n in range(1,21)])
add('bloons',[k for b in bloons for k in (b,b+'Desc',b+' Description')])
add('maps',[k for m in maps for k in (m,)])
add('powers',[k for p in powers for k in (p,p+' Description',p+'s')])
used=set(k for v in cats.values() for k in v)
skip=re.compile(r'ShortName|Avatar|Banner|Emblem|Frame|Prop|Pet|Skin|Music|Frontier|frontier|ft_|Rogue|rogue|Achievement|Quest|Dialogue|Dialog|UpdatePopup|Mailbox|Teams|Boost|Sale|sale|Bundle|Collection|Trophy|Cosmetic|Event|Odyssey|Boss|Contested|Editor|Artifact|Relic|Geraldo|Legend|Story|Insta|btd6_|Mod_|Bloonchipper|Quincy.*Skin|Hat|Poncho', re.I)
rest=[k for k in t if k not in used]
short=[k for k in rest if len(t[k])<=40 and not skip.search(k)]
tut=[k for k in rest if re.match(r'(1st|2nd|3rd)?Tutorial|Tutorial',k)]
print({c:len(v) for c,v in cats.items()}, 'short-ui candidates',len(short),'tutorial',len(tut))
print('chars per cat',{c:sum(len(t[k]) for k in v) for c,v in cats.items()})
json.dump(cats,open(f'{R}/scope_core.json','w'),indent=1)
json.dump(short,open(f'{R}/scope_ui_candidates.json','w'),indent=1)
