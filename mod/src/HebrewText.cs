using System.Text;

namespace HebrewKids;

/// <summary>
/// Prepares a string for TextMeshPro's right-to-left mode.
///
/// TMP's <c>isRightToLeftText</c> lays characters out from right to left in logical order and
/// wraps lines correctly, but it has no bidi algorithm: numbers and Latin words would come out
/// reversed and brackets would face the wrong way. So we reverse every left-to-right run
/// (TMP's reversal restores it) and mirror paired brackets everywhere else.
///
/// The result starts with an RLM marker (U+200F, baked into our font as an invisible glyph),
/// which makes the transformation idempotent when the game sets the same text again.
///
/// Reference implementation + tests: tools/rtl.py (keep in sync).
/// </summary>
public static class HebrewText
{
    public const char Marker = '‏';

    public static bool IsHebrew(char c) =>
        (c >= '֐' && c <= '׿') || (c >= 'יִ' && c <= 'ﭏ') || (c >= '' && c <= '');

    public static bool ContainsHebrew(string s)
    {
        foreach (var c in s)
            if (IsHebrew(c)) return true;
        return false;
    }

    private static bool IsLtrStrong(char c) =>
        char.IsDigit(c) || (c >= 'A' && c <= 'Z') || (c >= 'a' && c <= 'z') || (c >= 'À' && c <= 'ɏ');

    private static bool IsLtrInner(char c) => ".,:%/'×_-+$&!? ".IndexOf(c) >= 0;
    private static bool IsLtrPrefix(char c) => c == '+' || c == '-' || c == '−' || c == '$' || c == '#';
    private static bool IsLtrSuffix(char c) => c == '%' || c == '$';

    private static char Mirror(char c) => c switch
    {
        '(' => ')', ')' => '(',
        '[' => ']', ']' => '[',
        '{' => '}', '}' => '{',
        '«' => '»', '»' => '«',
        _ => c
    };

    /// <summary>Returns the RTL-ready text, or null if the string has no Hebrew (leave it alone).</summary>
    public static string Prepare(string s)
    {
        if (string.IsNullOrEmpty(s)) return null;
        if (s[0] == Marker) return s;
        if (!ContainsHebrew(s)) return null;

        var sb = new StringBuilder(s.Length + 1);
        sb.Append(Marker);
        var i = 0;
        var segStart = 0;
        while (i < s.Length)
        {
            if (s[i] == '<' && TryTag(s, i, out var tagEnd))
            {
                FixSegment(s, segStart, i, sb);
                sb.Append(s, i, tagEnd + 1 - i);
                i = tagEnd + 1;
                segStart = i;
                continue;
            }
            i++;
        }
        FixSegment(s, segStart, s.Length, sb);
        return sb.ToString();
    }

    /// <summary>TMP rich-text tag: '&lt;' + letter, '/' or '#' ... '&gt;' within 128 chars.</summary>
    private static bool TryTag(string s, int i, out int end)
    {
        end = -1;
        if (i + 1 >= s.Length) return false;
        var c = s[i + 1];
        if (!(char.IsLetter(c) || c == '/' || c == '#')) return false;
        var j = s.IndexOf('>', i + 1);
        if (j == -1 || j - i > 128) return false;
        end = j;
        return true;
    }

    private static void FixSegment(string s, int start, int end, StringBuilder sb)
    {
        var i = start;
        while (i < end)
        {
            var c = s[i];
            var startRun = IsLtrStrong(c) || (IsLtrPrefix(c) && i + 1 < end && char.IsDigit(s[i + 1]));
            if (startRun)
            {
                var lastStrong = i;
                var j = i + 1;
                while (j < end)
                {
                    var d = s[j];
                    if (IsLtrStrong(d)) { lastStrong = j; j++; continue; }
                    if (IsLtrInner(d))
                    {
                        var k = j;
                        while (k < end && IsLtrInner(s[k])) k++;
                        if (k < end && IsLtrStrong(s[k])) { j = k; continue; }
                    }
                    break;
                }
                var runEnd = lastStrong + 1;
                if (runEnd < end && IsLtrSuffix(s[runEnd])) runEnd++;
                for (var k = runEnd - 1; k >= i; k--) sb.Append(s[k]);
                i = runEnd;
                continue;
            }
            sb.Append(Mirror(c));
            i++;
        }
    }
}
