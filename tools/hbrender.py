"""Shape text with HarfBuzz and rasterize with FreeType. Shared helper."""
import uharfbuzz as hb, freetype, numpy as np

class ShapedFont:
    def __init__(self, path, size_px, wght=None):
        self.path=path; self.size=size_px
        blob=hb.Blob.from_file_path(path); face=hb.Face(blob)
        self.hbfont=hb.Font(face); self.upem=face.upem
        self.ft=freetype.Face(path)
        if wght is not None:
            self.hbfont.set_variations({'wght':wght})
            axes=[a for a in self.ft.get_variation_info().axes]
            coords=[(wght if a.tag=='wght' else a.default) for a in axes]
            self.ft.set_var_design_coords(coords)
        self.ft.set_pixel_sizes(0,size_px)
        self.scale=size_px/self.upem
    def shape(self, text, direction='rtl'):
        buf=hb.Buffer(); buf.add_str(text); buf.guess_segment_properties()
        buf.direction=direction
        hb.shape(self.hbfont, buf, {'kern':True,'mark':True,'mkmk':True})
        return buf.glyph_infos, buf.glyph_positions
    def render(self, text, direction='rtl', pad=None):
        """Returns (alpha uint8 array HxW, baseline_y, origin_x, advance_px)."""
        infos,pos=self.shape(text,direction)
        pad = pad if pad is not None else self.size
        pen=0; items=[]
        for i,p in zip(infos,pos):
            self.ft.load_glyph(i.codepoint, freetype.FT_LOAD_RENDER|freetype.FT_LOAD_NO_HINTING)
            g=self.ft.glyph; bm=g.bitmap
            arr=np.array(bm.buffer,dtype=np.uint8).reshape(bm.rows,bm.width) if bm.rows*bm.width else np.zeros((0,0),np.uint8)
            x=(pen+p.x_offset)*self.scale+g.bitmap_left
            y=-(p.y_offset*self.scale)-g.bitmap_top   # top relative to baseline (y down)
            items.append((arr,x,y)); pen+=p.x_advance
        adv=pen*self.scale
        W=int(adv+2*pad)+1; H=int(self.size*2+2*pad)
        base=int(pad+self.size*1.1); ox=pad
        img=np.zeros((H,W),np.float32)
        for arr,x,y in items:
            if arr.size==0: continue
            x0=int(round(x+ox)); y0=int(round(y+base))
            h,w=arr.shape
            sub=img[max(0,y0):y0+h, max(0,x0):x0+w]
            a=arr[max(0,-y0):max(0,-y0)+sub.shape[0], max(0,-x0):max(0,-x0)+sub.shape[1]]
            np.maximum(sub, a, out=sub)
        return img.astype(np.uint8), base, ox, adv
