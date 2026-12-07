"""Check that the C# HebrewText.Prepare matches tools/rtl.py on every translation + edge cases."""
import json, subprocess, sys, os
sys.path.insert(0, os.path.dirname(__file__))
from rtl import prepare
HERE = os.path.dirname(os.path.abspath(__file__))
tr = json.load(open(os.path.join(HERE, '../mod/Resources/translations.json'), encoding='utf-8'))
cases = list(tr.values()) + [
    'עוֹלֶה 500 כֶּסֶף', 'יוֹרֶה 50% יוֹתֵר מַהֵר!', '+3 חִצִּים', 'סִבּוּב {0} מִתּוֹךְ {1}',
    '<color=#FFD700>1,250</color> כֶּסֶף', 'קוֹף (מְיֻחָד)', 'MOAB גָּדוֹל', 'x2 מַהֵר', 'abc', '', '‏כְּבָר',
    'רָמָה 20: Dart Monkey חָזָק', 'שְׁאֵלָה?', 'line1\nשׁוּרָה 2', '<b>מוּדְגָּשׁ</b> 3.5 שְׁנִיּוֹת',
]
inp, out = '/tmp/rtl_in.json', '/tmp/rtl_out.json'
json.dump(cases, open(inp, 'w', encoding='utf-8'), ensure_ascii=False)
subprocess.run(['dotnet', 'run', '--project', os.path.join(HERE, 'rtltest'), '--', inp, out], check=True, capture_output=True)
cs = json.load(open(out, encoding='utf-8'))
bad = [(c, p, q) for c, q in zip(cases, cs) for p in [prepare(c)[0]] if p != q]
for c, p, q in bad[:10]:
    print('MISMATCH', repr(c), '\n  py', repr(p), '\n  cs', repr(q))
print(f'{len(cases)} cases, {len(bad)} mismatches')
sys.exit(1 if bad else 0)
