"""
Simulate how TextMeshPro (RTL mode, our fallback font) will draw translated
strings, using the baked atlas + metrics — an end-to-end check of the font data,
the PUA mapping and the RTL fix-up without needing the game.

usage: preview.py --data ../mod/Resources --font Rubik.ttf --keys k1 k2 ... --out preview.png
       preview.py --data ... --sample 40 --out preview.png     (random keys)
"""
import argparse, json, os, random
import numpy as np
from PIL import Image
import freetype
from rtl import prepare


class TmpSim:
    def __init__(self, data_dir, latin_font, size):
        meta = json.load(open(os.path.join(data_dir, 'hebrew_font.json'), encoding='utf-8'))
        self.meta = meta
        W, H = meta['atlasWidth'], meta['atlasHeight']
        raw = np.fromfile(os.path.join(data_dir, 'hebrew_atlas.bytes'), np.uint8).reshape(H, W)
        self.atlas = raw[::-1]  # back to top-down
        self.H = H
        self.pad = meta['padding']
        self.glyphs = {g['unicode']: g for g in meta['glyphs']}
        self.S = meta['face']['pointSize']
        self.size = size
        self.scale = size / self.S
        self.ft = freetype.Face(latin_font)
        self.ft.set_pixel_sizes(0, size)

    def heb_bitmap(self, g):
        p = self.pad
        x0 = g['x'] - p; w = g['w'] + 2 * p
        ybot = g['y'] - p; h = g['h'] + 2 * p
        top = self.H - (ybot + h)
        sdf = self.atlas[top:top + h, x0:x0 + w].astype(np.float32) / 255.0
        # smooth threshold at 0.5, ~1px wide at the output scale
        img = Image.fromarray((sdf * 255).astype(np.uint8)).resize(
            (max(1, round(w * self.scale)), max(1, round(h * self.scale))), Image.BILINEAR)
        a = np.asarray(img).astype(np.float32) / 255.0
        edge = 1.0 / (2 * p * self.scale)
        return np.clip((a - 0.5) / edge + 0.5, 0, 1)

    def char_info(self, ch):
        cp = ord(ch)
        if cp in self.glyphs:
            g = self.glyphs[cp]
            return g['advance'] * self.scale, ('heb', g)
        self.ft.load_char(ch, freetype.FT_LOAD_RENDER)
        gl = self.ft.glyph
        return gl.advance.x / 64.0, ('ft', gl)

    def layout(self, text, width):
        """Greedy word wrap in logical order like TMP; returns list of lines (strings)."""
        lines = []
        for para in text.split('\n'):
            words = para.split(' ')
            cur, cur_w = '', 0.0
            sp = self.char_info(' ')[0]
            for w in words:
                ww = sum(self.char_info(c)[0] for c in w)
                if cur and cur_w + sp + ww > width:
                    lines.append(cur); cur, cur_w = w, ww
                else:
                    cur = (cur + ' ' + w) if cur else w
                    cur_w += (sp if cur != w else 0) + ww
            lines.append(cur)
        return lines

    def draw(self, text, rtl=True, width=700):
        lh = int(self.size * 1.6)
        lines = self.layout(text, width)
        canvas = np.zeros((lh * len(lines) + self.size, width + 2 * self.size), np.float32)
        for li, line in enumerate(lines):
            base = int(self.size * 1.2) + li * lh
            pen = width + self.size if rtl else self.size  # right-aligned in RTL
            for ch in line:
                adv, (kind, g) = self.char_info(ch)
                if rtl:
                    pen -= adv
                if kind == 'heb':
                    if g['w']:
                        bm = self.heb_bitmap(g)
                        x = int(round(pen + (g['bearingX'] - self.pad) * self.scale))
                        y = int(round(base - (g['bearingY'] + self.pad) * self.scale))
                        self._blit(canvas, bm, x, y)
                else:
                    bm = g.bitmap
                    if bm.rows:
                        a = np.array(bm.buffer, np.float32).reshape(bm.rows, bm.width) / 255.0
                        self._blit(canvas, a, int(round(pen + g.bitmap_left)), base - g.bitmap_top)
                if not rtl:
                    pen += adv
        return canvas

    @staticmethod
    def _blit(c, a, x, y):
        h, w = a.shape
        ys, xs = max(0, y), max(0, x)
        ye, xe = min(c.shape[0], y + h), min(c.shape[1], x + w)
        if ye <= ys or xe <= xs:
            return
        np.maximum(c[ys:ye, xs:xe], a[ys - y:ye - y, xs - x:xe - x], out=c[ys:ye, xs:xe])


def main():
    ap = argparse.ArgumentParser()
    ap.add_argument('--data', required=True)
    ap.add_argument('--font', required=True, help='stand-in for the game Latin font')
    ap.add_argument('--keys', nargs='*')
    ap.add_argument('--sample', type=int, default=0)
    ap.add_argument('--size', type=int, default=36)
    ap.add_argument('--width', type=int, default=700)
    ap.add_argument('--out', required=True)
    args = ap.parse_args()
    tr = json.load(open(os.path.join(args.data, 'translations.json'), encoding='utf-8'))
    keys = args.keys or []
    if args.sample:
        random.seed(1)
        keys += random.sample(sorted(tr), min(args.sample, len(tr)))
    sim = TmpSim(args.data, args.font, args.size)
    blocks = []
    for k in keys:
        text, rtl = prepare(tr[k])
        blocks.append(sim.draw(text, rtl, args.width))
        blocks.append(np.full((3, blocks[-1].shape[1]), 0.25, np.float32))
    W = max(b.shape[1] for b in blocks)
    img = np.vstack([np.pad(b, ((0, 0), (0, W - b.shape[1]))) for b in blocks])
    Image.fromarray(((1 - img) * 255).astype(np.uint8)).save(args.out)
    print('wrote', args.out, len(keys), 'strings')


if __name__ == '__main__':
    main()
