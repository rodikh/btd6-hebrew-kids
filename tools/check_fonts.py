import sys, glob
from fontTools.ttLib import TTFont
need = list(range(0x05B0,0x05BD))+[0x05C1,0x05C2,0x05BF,0x05C7]
for f in sorted(glob.glob(sys.argv[1]+'/*.ttf')):
    t=TTFont(f); cmap=t.getBestCmap()
    heb=sum(1 for c in range(0x05D0,0x05EB) if c in cmap)
    nik=sum(1 for c in need if c in cmap)
    feats=set()
    if 'GPOS' in t:
        for fr in t['GPOS'].table.FeatureList.FeatureRecord: feats.add(fr.FeatureTag)
    print(f.split('/')[-1], 'letters',heb,'/27 nikud',nik,'/',len(need),'GPOS',sorted(feats))
