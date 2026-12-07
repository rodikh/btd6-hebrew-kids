"""
Build the Hebrew-with-nikud TextMeshPro font data for the BTD6 Hebrew mod.

Why this exists
---------------
BTD6 ships TextMeshPro 3.0.x, which cannot position combining marks (nikud) and
has no Hebrew glyphs. Instead of relying on TMP's shaping, every Hebrew
"cluster" (a letter plus its nikud marks) used in our translations is shaped
offline with HarfBuzz (proper GPOS mark anchors), rasterised, converted to a
signed distance field and stored as ONE glyph in a Private Use Area codepoint.
At runtime TMP only ever sees single, pre-composed glyphs, so nikud is always
placed correctly regardless of the TMP version.

Outputs (into --out):
  hebrew_font.json   face info + glyph metrics + atlas rects (TMP pixel units)
  hebrew_atlas.bytes raw Alpha8 SDF atlas, rows bottom-up (Unity texture order)
  translations.json  key -> render-ready string (clusters mapped to PUA)
  cluster_map.json   PUA codepoint -> original cluster (debugging / preview)
"""
import argparse, json, glob, os, unicodedata
import numpy as np
from scipy.ndimage import distance_transform_edt
from hbrender import ShapedFont

PUA_START = 0xE000
HEB_LETTERS = set(range(0x05D0, 0x05EB))
# Hebrew points / accents that combine with the preceding letter.
HEB_MARKS = set(range(0x0591, 0x05BE)) | {0x05BF, 0x05C1, 0x05C2, 0x05C4, 0x05C5, 0x05C7}
# Standalone Hebrew punctuation we also bake (maqaf, paseq, sof pasuq, geresh, gershayim)
HEB_STANDALONE = [0x05BE, 0x05C0, 0x05C3, 0x05F3, 0x05F4]
RLM = 0x200F  # marker the runtime prepends; baked as an empty zero-width glyph


def canonical(cluster):
    # Canonical (NFD) ordering of the marks so equal clusters share one glyph.
    return unicodedata.normalize('NFD', cluster)


def split_clusters(text):
    """Yield (is_cluster, text) pieces; clusters = Hebrew letter + following marks."""
    i, n = 0, len(text)
    while i < n:
        c = text[i]
        if ord(c) in HEB_LETTERS:
            j = i + 1
            while j < n and ord(text[j]) in HEB_MARKS:
                j += 1
            yield True, text[i:j]
            i = j
        elif ord(c) in HEB_MARKS:
            # stray mark without a letter: drop it (would render as a dotted circle)
            i += 1
        else:
            yield False, c
            i += 1


def collect_strings(paths):
    table = {}
    for p in paths:
        with open(p, encoding='utf-8') as f:
            data = json.load(f)
        for k, v in data.items():
            if k.startswith('_'):
                continue
            if not isinstance(v, str):
                raise SystemExit(f'{p}: value for {k!r} is not a string')
            table[k] = v
    return table


def sdf_from_alpha(alpha_hi, k, pad):
    """alpha_hi: uint8 hi-res coverage. Returns float SDF at 1/k resolution in [0,1], 0.5 = edge,
    spanning +-pad output texels (TMP convention)."""
    inside = alpha_hi >= 128
    if not inside.any():
        return None
    d_out = distance_transform_edt(~inside)      # distance to ink for outside px
    d_in = distance_transform_edt(inside)        # distance to background for inside px
    sd = (d_in - d_out) / k                       # + inside, - outside, in output texels
    h, w = sd.shape
    sd = sd[: h // k * k, : w // k * k].reshape(h // k, k, w // k, k).mean(axis=(1, 3))
    return np.clip(0.5 + sd / (2.0 * pad), 0.0, 1.0)


def main():
    ap = argparse.ArgumentParser()
    ap.add_argument('--font', required=True)
    ap.add_argument('--weight', type=float, default=600)
    ap.add_argument('--size', type=int, default=64, help='sampling point size (px)')
    ap.add_argument('--pad', type=int, default=10, help='SDF padding / spread in texels')
    ap.add_argument('--oversample', type=int, default=4)
    ap.add_argument('--translations', nargs='+', required=True, help='json files or globs')
    ap.add_argument('--out', required=True)
    args = ap.parse_args()

    files = sorted({f for g in args.translations for f in glob.glob(g)})
    table = collect_strings(files)

    # --- 1. collect clusters & assign PUA codepoints (stable: sorted) ----------
    clusters = set()
    for v in table.values():
        for is_c, piece in split_clusters(v):
            if is_c and len(piece) > 1:
                clusters.add(canonical(piece))
    clusters = sorted(clusters)
    if len(clusters) > 0x1900:
        raise SystemExit('too many clusters for the BMP private use area')
    cluster_to_cp = {c: PUA_START + i for i, c in enumerate(clusters)}

    def to_render(s):
        out = []
        for is_c, piece in split_clusters(s):
            if is_c and len(piece) > 1:
                out.append(chr(cluster_to_cp[canonical(piece)]))
            else:
                out.append(piece)
        return ''.join(out)

    rendered = {k: to_render(v) for k, v in table.items()}

    # glyphs to bake: every cluster, every bare letter, Hebrew punctuation
    bake = [(cluster_to_cp[c], c) for c in clusters]
    bake += [(cp, chr(cp)) for cp in sorted(HEB_LETTERS)]
    bake += [(cp, chr(cp)) for cp in HEB_STANDALONE]

    # --- 2. shape + rasterise each glyph at hi-res, build SDF ------------------
    k = args.oversample
    S = args.size
    pad = args.pad
    hi = ShapedFont(args.font, S * k, args.weight if '[' in os.path.basename(args.font) else None)
    lo_scale = 1.0 / k

    glyphs = []
    for cp, text in bake:
        img, base, ox, adv = hi.render(text, 'rtl', pad=S * k // 2 + pad * k)
        ys, xs = np.nonzero(img >= 1)
        if len(xs) == 0:
            glyphs.append(dict(cp=cp, text=text, adv=adv * lo_scale, sdf=None))
            continue
        # tight ink box in hi-res pixels, snapped outward to multiples of k
        x0, x1 = xs.min(), xs.max() + 1
        y0, y1 = ys.min(), ys.max() + 1
        # make the box relative to the pen origin so it aligns to the k grid
        bx0 = int(np.floor((x0 - ox) / k)) ; bx1 = int(np.ceil((x1 - ox) / k))
        by0 = int(np.floor((y0 - base) / k)); by1 = int(np.ceil((y1 - base) / k))
        # crop with padding (in output texels) around the snapped box
        cx0 = ox + (bx0 - pad) * k; cx1 = ox + (bx1 + pad) * k
        cy0 = base + (by0 - pad) * k; cy1 = base + (by1 + pad) * k
        canvas = np.zeros((cy1 - cy0, cx1 - cx0), np.uint8)
        sy0, sx0 = max(cy0, 0), max(cx0, 0)
        sy1, sx1 = min(cy1, img.shape[0]), min(cx1, img.shape[1])
        canvas[sy0 - cy0: sy1 - cy0, sx0 - cx0: sx1 - cx0] = img[sy0:sy1, sx0:sx1]
        sdf = sdf_from_alpha(canvas, k, pad)
        glyphs.append(dict(
            cp=cp, text=text, adv=adv * lo_scale, sdf=sdf,
            w=bx1 - bx0, h=by1 - by0,
            bx=bx0,              # bearing X: left edge relative to origin
            by=-by0,             # bearing Y: top edge above baseline
        ))

    # --- 3. shelf-pack into an atlas --------------------------------------------
    order = sorted([g for g in glyphs if g['sdf'] is not None], key=lambda g: -g['sdf'].shape[0])
    total = sum(g['sdf'].shape[0] * g['sdf'].shape[1] for g in order)
    W = 1024
    while W * W < total * 1.25:
        W *= 2

    def pack(W, H):
        x = y = shelf_h = 0
        pos = {}
        for g in order:
            gh, gw = g['sdf'].shape
            if x + gw > W:
                x, y, shelf_h = 0, y + shelf_h, 0
            if y + gh > H:
                return None
            pos[g['cp']] = (x, y)
            x += gw
            shelf_h = max(shelf_h, gh)
        return pos

    H = W // 2
    pos = pack(W, H)
    if pos is None:
        H = W
        pos = pack(W, H)
    if pos is None:
        W *= 2; H = W // 2
        pos = pack(W, H) or pack(W, W)
        if pos is None:
            raise SystemExit('atlas packing failed')

    atlas = np.zeros((H, W), np.uint8)  # top-down while packing
    for g in order:
        x, y = pos[g['cp']]
        gh, gw = g['sdf'].shape
        atlas[y:y + gh, x:x + gw] = np.round(g['sdf'] * 255).astype(np.uint8)

    # --- 4. metrics in TMP terms (pixels at pointSize S, rect origin bottom-left) -
    out_glyphs = []
    for idx, g in enumerate(glyphs, start=1):
        entry = dict(unicode=g['cp'], index=idx, advance=round(g['adv'], 3))
        if g['sdf'] is None:
            entry.update(width=0, height=0, bearingX=0, bearingY=0, x=0, y=0, w=0, h=0)
        else:
            x, y = pos[g['cp']]
            gh, gw = g['sdf'].shape
            # tight rect (padding excluded) in bottom-up coordinates
            rx = x + pad
            ry = H - (y + gh) + pad
            entry.update(width=g['w'], height=g['h'], bearingX=g['bx'], bearingY=g['by'],
                         x=rx, y=ry, w=g['w'], h=g['h'])
        out_glyphs.append(entry)
    # zero-width invisible marker glyph (RLM) used by the runtime for idempotency
    out_glyphs.append(dict(unicode=RLM, index=len(out_glyphs) + 1, advance=0,
                           width=0, height=0, bearingX=0, bearingY=0, x=0, y=0, w=0, h=0))

    ft = hi.ft
    upem = ft.units_per_EM
    sc = S / upem
    os2 = None
    try:
        from fontTools.ttLib import TTFont
        tt = TTFont(args.font)
        os2 = tt['OS/2']
        hhea = tt['hhea']
        ascent, descent, gap = hhea.ascent, hhea.descent, hhea.lineGap
        cap = getattr(os2, 'sCapHeight', 0) or int(upem * 0.7)
        xh = getattr(os2, 'sxHeight', 0) or int(upem * 0.5)
        ul_pos = tt['post'].underlinePosition
        ul_th = tt['post'].underlineThickness
    except Exception:
        ascent, descent, gap, cap, xh, ul_pos, ul_th = upem * .9, -upem * .25, 0, upem * .7, upem * .5, -upem * .1, upem * .05

    face = dict(
        familyName='BTD6 Hebrew Nikud', styleName='Regular', pointSize=S, scale=1.0,
        unitsPerEM=upem,
        lineHeight=round((ascent - descent + gap) * sc, 3),
        ascentLine=round(ascent * sc, 3), capLine=round(cap * sc, 3), meanLine=round(xh * sc, 3),
        baseline=0.0, descentLine=round(descent * sc, 3),
        underlineOffset=round(ul_pos * sc, 3), underlineThickness=round(ul_th * sc, 3),
        strikethroughOffset=round(xh * sc / 2, 3), strikethroughThickness=round(ul_th * sc, 3),
        superscriptOffset=round(ascent * sc * .5, 3), superscriptSize=0.5,
        subscriptOffset=round(descent * sc * .5, 3), subscriptSize=0.5,
        tabWidth=round(S * .5, 3),
    )

    os.makedirs(args.out, exist_ok=True)
    meta = dict(face=face, atlasWidth=W, atlasHeight=H, padding=pad, gradientScale=pad + 1,
                glyphs=out_glyphs, source=os.path.basename(args.font), weight=args.weight)
    with open(os.path.join(args.out, 'hebrew_font.json'), 'w', encoding='utf-8') as f:
        json.dump(meta, f, ensure_ascii=False, separators=(',', ':'))
    atlas[::-1].tofile(os.path.join(args.out, 'hebrew_atlas.bytes'))  # bottom-up rows
    with open(os.path.join(args.out, 'translations.json'), 'w', encoding='utf-8') as f:
        json.dump(rendered, f, ensure_ascii=False, indent=0, sort_keys=True)
    with open(os.path.join(args.out, 'cluster_map.json'), 'w', encoding='utf-8') as f:
        json.dump({f'{cp:04X}': c for c, cp in cluster_to_cp.items()}, f, ensure_ascii=False, indent=0)
    print(f'{len(table)} strings, {len(clusters)} nikud clusters, {len(glyphs)} glyphs, atlas {W}x{H}')


if __name__ == '__main__':
    main()
