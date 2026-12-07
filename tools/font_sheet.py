import sys, glob
from PIL import Image, ImageOps
from hbrender import ShapedFont
import numpy as np
lines=["קוֹף חִצִּים","זוֹרֵק שְׁלוֹשָׁה חִצִּים בְּבַת אַחַת!","בָּלוֹן אָדֹם, בָּלוֹן כָּחֹל, שִׁשָּׁה קוֹפִים"]
rows=[]
for f,w in [(f,700) for f in sorted(glob.glob('../downloads/fonts/*.ttf'))]:
    try: sf=ShapedFont(f,48, w if '[' in f else None)
    except Exception as e: print(f,e); continue
    for t in lines:
        img,_,_,_=sf.render(t); rows.append(img)
    print('ok',f)
W=max(r.shape[1] for r in rows)
sheet=np.vstack([np.pad(r,((0,0),(0,W-r.shape[1]))) for r in rows])
Image.fromarray(255-sheet).save(sys.argv[1])
