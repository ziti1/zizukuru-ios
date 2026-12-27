using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;

namespace Zizukuru.Core;

/// <summary>
/// 造字器字码 ZK1~ 格式，与桌面端 / 安卓端完全一致，可互相复制粘贴。
///   一条记录 = 一个部件：
///   ZK1~&lt;字符十六进制&gt;,&lt;组合号&gt;,0,&lt;字号&gt;,&lt;横向拉伸&gt;,&lt;纵向拉伸&gt;,&lt;旋转&gt;,&lt;ARGB&gt;,&lt;中心x&gt;,&lt;中心y&gt;[,&lt;字体&gt;[,&lt;语言&gt;]]
///   多个部件用「;」分隔；中心坐标以 1000×1000 参考画布计。
/// </summary>
public static class ZCode
{
    public const string Prefix = "ZK1~";
    public const float Ref = 1000f;

    public static string Build(IEnumerable<Part> parts, uint globalInk)
    {
        if (parts == null) return "";
        var sb = new StringBuilder();
        int n = 0;
        foreach (var p in parts)
        {
            if (p == null || string.IsNullOrEmpty(p.Text)) continue;
            if (n > 0) sb.Append(';');
            sb.Append(EncodeText(p.Text)).Append(',')
              .Append(p.Group).Append(",0,")
              .Append(Num(p.SizeRel * p.Scale)).Append(',')
              .Append(Num(p.ScaleX)).Append(',')
              .Append(Num(p.ScaleY)).Append(',')
              .Append(Num(p.Rot)).Append(',')
              .Append(Hex8(p.EffectiveInk(globalInk))).Append(',')
              .Append(Num(p.X * Ref)).Append(',')
              .Append(Num(p.Y * Ref)).Append(',')
              .Append(Field(FontOf(p), "default"));
            n++;
        }
        return n == 0 ? "" : Prefix + sb;
    }

    public static List<Part> Parse(string raw)
    {
        var list = new List<Part>();
        if (string.IsNullOrEmpty(raw)) return list;

        string text = raw.Trim();
        int at = text.IndexOf(Prefix, StringComparison.Ordinal);
        if (at < 0) return list;

        text = text.Substring(at + Prefix.Length).Replace(Prefix, ";");
        text = text.Replace('\r', ';').Replace('\n', ';').Replace(' ', ';')
                   .Replace('~', ';').Replace('|', ';');

        foreach (var chunk in text.Split(';'))
        {
            string item = chunk.Trim();
            if (item.Length == 0) continue;

            string[] f = item.Split(',');
            if (f.Length < 10) continue;

            string t = DecodeText(f[0].Trim());
            if (t.Length == 0) continue;

            var p = new Part
            {
                Text = t,
                Group = ParseInt(f[1], -1),
                SizeRel = ParseFloat(f[3], 0.3f),
                Scale = 1f,
                ScaleX = ParseFloat(f[4], 1f),
                ScaleY = ParseFloat(f[5], 1f),
                Rot = ParseFloat(f[6], 0f),
                Ink = ParseColor(f[7]),
                X = ParseFloat(f[8], Ref / 2f) / Ref,
                Y = ParseFloat(f[9], Ref / 2f) / Ref,
            };
            if (f.Length > 10)
            {
                string font = f[10].Trim();
                p.FontName = (font.Length == 0 || font == "default" || font == "0" || font == "默认") ? "" : font;
            }
            if (f.Length > 11) p.Lang = f[11].Trim();
            list.Add(p);
        }
        return list;
    }

    /// <summary>导入后把整组部件摆到画布中央，过小或越界时按比例放大。</summary>
    public static void Fit(List<Part> list)
    {
        if (list == null || list.Count == 0) return;

        float minX = float.MaxValue, minY = float.MaxValue;
        float maxX = float.MinValue, maxY = float.MinValue;

        foreach (var p in list)
        {
            float size = Math.Abs(p.SizeRel * p.Scale) * Ref;
            float len = Math.Max(1, p.Text == null ? 1 : p.Text.Length);
            float pw = Math.Max(1f, size * Math.Abs(p.ScaleX) * len * 0.7f);
            float ph = Math.Max(1f, size * Math.Abs(p.ScaleY));
            float cx = p.X * Ref, cy = p.Y * Ref;
            minX = Math.Min(minX, cx - pw / 2f);
            maxX = Math.Max(maxX, cx + pw / 2f);
            minY = Math.Min(minY, cy - ph / 2f);
            maxY = Math.Max(maxY, cy + ph / 2f);
        }

        float bw = Math.Max(1f, maxX - minX);
        float bh = Math.Max(1f, maxY - minY);
        float bcx = (minX + maxX) / 2f, bcy = (minY + maxY) / 2f;
        bool outside = bcx < 0f || bcx > Ref || bcy < 0f || bcy > Ref;

        float k = Math.Min(0.86f * Ref / bw, 0.86f * Ref / bh);
        if (!outside && bw <= Ref && bh <= Ref)
        {
            float smallest = Math.Min(bw / Ref, bh / Ref);
            if (smallest >= 0.22f) return;
            k = 0.5f * Math.Min(Ref / bw, Ref / bh);
        }
        if (k <= 0f) return;

        k = Math.Max(0.02f, Math.Min(8f, k));
        foreach (var p in list)
        {
            p.X = (Ref / 2f + (p.X * Ref - bcx) * k) / Ref;
            p.Y = (Ref / 2f + (p.Y * Ref - bcy) * k) / Ref;
            p.Scale *= k;
        }
    }

    public static string FontOf(Part p) =>
        p == null ? "default" : Field((p.FontName ?? "").Trim(), "default");

    public static string LangOf(Part p)
    {
        string t = p?.Lang?.Trim() ?? "";
        return t.Length > 0 ? Field(t, "zh") : "zh";
    }

    public static string Num(float f)
    {
        if (Math.Abs(f - (float)Math.Round(f)) < 0.0005f)
            return ((int)Math.Round(f)).ToString(CultureInfo.InvariantCulture);
        return f.ToString("0.###", CultureInfo.InvariantCulture);
    }

    public static string EncodeText(string text)
    {
        if (string.IsNullOrEmpty(text)) return "0000";
        var sb = new StringBuilder();
        foreach (char c in text) sb.Append(((int)c).ToString("X4", CultureInfo.InvariantCulture));
        return sb.ToString();
    }

    public static string DecodeText(string hex)
    {
        if (string.IsNullOrEmpty(hex) || hex.Length < 4) return "";
        var sb = new StringBuilder();
        for (int i = 0; i + 3 < hex.Length; i += 4)
        {
            int v;
            if (!int.TryParse(hex.Substring(i, 4), NumberStyles.HexNumber, CultureInfo.InvariantCulture, out v)) continue;
            if (v != 0) sb.Append((char)v);
        }
        return sb.ToString();
    }

    // ---- 进制显示模式（2.3.x 起的「特殊语言」） ----

    private const string RadixChars = "0123456789ABCDEFGHIJKLMNOPQRSTUVWXYZabcdefghijklmnopqrstuvwxyz";
    private const string RadixChars67 = RadixChars + "!-_.^";

    private static string Alphabet(int radix) => radix >= 67 ? RadixChars67 : RadixChars;

    private static int DigitIndex(char ch)
    {
        int i = RadixChars67.IndexOf(ch);
        if (i < 0) i = RadixChars67.IndexOf(char.ToUpperInvariant(ch));
        return i;
    }

    public static string EncodeRadix(string text, int radix, string prefix, int width)
    {
        if (radix < 2) radix = 2;
        var sb = new StringBuilder(prefix);
        string alphabet = Alphabet(radix);
        foreach (char c in text)
        {
            int v = c & 0xFFFF;
            var d = new StringBuilder();
            if (v == 0) d.Append('0');
            while (v > 0) { d.Append(alphabet[v % radix]); v /= radix; }
            var arr = d.ToString().ToCharArray();
            Array.Reverse(arr);
            string r = new string(arr);
            while (r.Length < width) r = "0" + r;
            sb.Append(r);
        }
        return sb.ToString();
    }

    public static string DecodeRadix(string s, string prefix, int radix, int width)
    {
        if (string.IsNullOrEmpty(s) || !s.StartsWith(prefix, StringComparison.Ordinal)) return s;
        if (radix < 2) radix = 2;
        string h = s.Substring(prefix.Length);
        var sb = new StringBuilder();
        for (int i = 0; i + width <= h.Length; i += width)
        {
            int v = 0;
            for (int j = 0; j < width; j++)
            {
                int d = DigitIndex(h[i + j]);
                if (d >= 0) v = v * radix + d;
            }
            sb.Append((char)v);
        }
        return sb.ToString();
    }

    public static string EncodeUnary(string text)
    {
        var sb = new StringBuilder("U1~");
        foreach (char c in text)
        {
            int n = Math.Min(c & 0xFFFF, 12);
            for (int k = 0; k < n; k++) sb.Append('1');
            sb.Append(',');
        }
        if (sb.Length > 0 && sb[sb.Length - 1] == ',') sb.Remove(sb.Length - 1, 1);
        return sb.ToString();
    }

    private static readonly Random Rnd = new Random();

    public static string EncodeRandom(string text)
    {
        var sb = new StringBuilder("RND~");
        foreach (char c in text) sb.Append(RandomChar());
        return sb.ToString();
    }

    private static char RandomChar()
    {
        switch (Rnd.Next(6))
        {
            case 0: return (char)('A' + Rnd.Next(26));
            case 1: return (char)('a' + Rnd.Next(26));
            case 2: return (char)('0' + Rnd.Next(10));
            case 3: return (char)('가' + Rnd.Next(11172));
            case 4: return (char)('α' + Rnd.Next(24));
            default: return (char)('一' + Rnd.Next(20000));
        }
    }

    private static string Hex8(uint argb) => argb.ToString("X8", CultureInfo.InvariantCulture);

    private static string Field(string s, string fallback)
    {
        string t = (s ?? "").Replace(',', ' ').Replace(';', ' ').Trim();
        return t.Length == 0 ? fallback : t;
    }

    private static float ParseFloat(string s, float def) =>
        float.TryParse(s, NumberStyles.Float, CultureInfo.InvariantCulture, out var v) ? v : def;

    private static int ParseInt(string s, int def) =>
        int.TryParse(s, NumberStyles.Integer, CultureInfo.InvariantCulture, out var v) ? v : def;

    private static uint ParseColor(string s)
    {
        try
        {
            string t = s.Trim().TrimStart('#');
            uint v = uint.Parse(t, NumberStyles.HexNumber, CultureInfo.InvariantCulture);
            if (t.Length <= 6) v |= 0xFF000000u;
            return v;
        }
        catch { return 0; }
    }
}
