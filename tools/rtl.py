"""
Python reference implementation of the runtime RTL fix-up that the C# mod applies
(HebrewText.Prepare). Kept in sync by hand; used by preview.py and tests.

TMP's isRightToLeftText lays characters out right-to-left in *logical* order and
wraps lines correctly, but it has no bidi algorithm: digits / Latin words come
out reversed and brackets are not mirrored. We therefore reverse every LTR run
(so TMP's reversal restores it) and swap paired brackets outside LTR runs.
"""
MARKER = '‏'
MIRROR = {'(': ')', ')': '(', '[': ']', ']': '[', '{': '}', '}': '{', '«': '»', '»': '«'}


def is_hebrew(ch):
    o = ord(ch)
    return 0x0590 <= o <= 0x05FF or 0xFB1D <= o <= 0xFB4F or 0xE000 <= o <= 0xF8FF


def is_ltr_strong(ch):
    o = ord(ch)
    return ch.isdigit() or ('A' <= ch <= 'Z') or ('a' <= ch <= 'z') or (0x00C0 <= o <= 0x024F)


LTR_INNER = set(".,:%/'×_-+$&!?")   # may continue a run when followed by more LTR
LTR_PREFIX = set('+-−$#')            # sign glued in front of a number
LTR_SUFFIX = set('%$')               # glued after a number


def contains_hebrew(s):
    return any(is_hebrew(c) for c in s)


def _fix_segment(seg):
    out = []
    i, n = 0, len(seg)
    while i < n:
        c = seg[i]
        start_run = is_ltr_strong(c) or (c in LTR_PREFIX and i + 1 < n and seg[i + 1].isdigit())
        if start_run:
            j = i + 1
            last_strong = i if is_ltr_strong(c) else i  # index of last strong char
            while j < n:
                d = seg[j]
                if is_ltr_strong(d):
                    last_strong = j; j += 1; continue
                if d in LTR_INNER or d == ' ':
                    k = j
                    while k < n and (seg[k] in LTR_INNER or seg[k] == ' '):
                        k += 1
                    if k < n and is_ltr_strong(seg[k]):
                        j = k; continue
                break
            end = last_strong + 1
            if end < n and seg[end] in LTR_SUFFIX:
                end += 1
            out.append(seg[i:end][::-1])
            i = end
            continue
        out.append(MIRROR.get(c, c))
        i += 1
    return ''.join(out)


def split_tags(s):
    """Split into (is_tag, text) using TMP rich-text tag syntax."""
    parts, i, n = [], 0, len(s)
    buf = []
    while i < n:
        if s[i] == '<':
            j = s.find('>', i + 1)
            if j != -1 and j - i <= 128 and j > i + 1 and (s[i + 1].isalpha() or s[i + 1] in '/#'):
                if buf:
                    parts.append((False, ''.join(buf))); buf = []
                parts.append((True, s[i:j + 1]))
                i = j + 1
                continue
        buf.append(s[i]); i += 1
    if buf:
        parts.append((False, ''.join(buf)))
    return parts


def prepare(s):
    """Return (text, rtl). Idempotent thanks to the leading MARKER."""
    if not s or s.startswith(MARKER) or not contains_hebrew(s):
        return s, (bool(s) and s.startswith(MARKER))
    return MARKER + ''.join(t if is_tag else _fix_segment(t) for is_tag, t in split_tags(s)), True
