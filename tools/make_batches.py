import json,re,os,glob,collections
R='/Users/rodikh/BLTD/research'
t=json.load(open(f'{R}/english_loc/textTable.json',encoding='utf-8')); t.pop('$type',None)
cats=json.load(open(f'{R}/scope_core.json'))
os.makedirs(f'{R}/batches',exist_ok=True)
BASE=['DartMonkey','BoomerangMonkey','BombShooter','TackShooter','IceMonkey','GlueGunner','Desperado','SniperMonkey','MonkeySub','MonkeyBuccaneer','MonkeyAce','HeliPilot','MortarMonkey','DartlingGunner','WizardMonkey','SuperMonkey','NinjaMonkey','Alchemist','Druid','Mermonkey','BananaFarm','SpikeFactory','MonkeyVillage','EngineerMonkey','BeastHandler']
used=set()
def entries(keys):
    out=collections.OrderedDict()
    for k in keys:
        if k in t and k not in used and t[k].strip():
            out[k]=t[k]; used.add(k)
    return out
tower_blocks=[]
for tw in BASE:
    keys=[tw,tw+'s',tw+' Description',tw+' Short Description']
    for c in ('500','050','005'):
        p=f'{R}/towerjson/{tw}-{c}.json'
        if os.path.exists(p):
            for u in json.load(open(p))['appliedUpgrades']:
                keys+= [u,u+' Description']
    # paragon
    for k in (tw+' Paragon', tw+' Paragon Description'): keys.append(k)
    tower_blocks.append((tw,entries(keys)))
# leftover upgrades (paragons with other ids etc)
left_up=entries(cats['upgrades'])
# group towers into batches of ~ 4 towers
batches=[]
cur=collections.OrderedDict(); names=[]
for tw,e in tower_blocks:
    cur.update(e); names.append(tw)
    if len(cur)>=110:
        batches.append(('towers_'+'_'.join(n[:6] for n in names),cur)); cur=collections.OrderedDict(); names=[]
if cur: batches.append(('towers_'+'_'.join(n[:6] for n in names),cur))
heroes=entries(cats['heroes'])
hk=list(heroes)
mid=len(hk)//2
# split on hero boundary
split=next(i for i in range(mid,len(hk)) if hk[i].split(' ')[0]!=hk[i-1].split(' ')[0])
batches.append(('heroes_1',collections.OrderedDict((k,heroes[k]) for k in hk[:split])))
batches.append(('heroes_2',collections.OrderedDict((k,heroes[k]) for k in hk[split:])))
misc=collections.OrderedDict()
misc.update(left_up); misc.update(entries(cats['bloons'])); misc.update(entries(cats['maps'])); misc.update(entries(cats['powers']))
batches.append(('misc_upgrades_bloons_maps_powers',misc))
for n,e in batches:
    json.dump(e,open(f'{R}/batches/{n}.json','w',encoding='utf-8'),ensure_ascii=False,indent=1)
    print(n,len(e),sum(len(v) for v in e.values()))
json.dump(sorted(used),open(f'{R}/batches/_used_keys.json','w'))
