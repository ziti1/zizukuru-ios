using System;
using System.Collections.Generic;
using SkiaSharp;

namespace Zizukuru.Core;

/// <summary>
/// 字体解析：优先部件的自定义字体（字体族名或导入的字体文件），否则按文字所属系统挑系统字体。
/// iOS 上没有 Windows 那种「字体族 + 后备」机制，按 Unicode 区段选最靠得住的系统字体。
/// </summary>
public static class GlyphFont
{
    public const string FallbackFamily = "PingFang SC";

    /// <summary>全局字体（设置里选的）；空 = 按文字自动挑。</summary>
    public static string Global = "";

    private static readonly Dictionary<string, SKTypeface> Cache = new Dictionary<string, SKTypeface>();

    public static string FamilyFor(string text)
    {
        if (string.IsNullOrEmpty(text)) return FallbackFamily;

        foreach (char c in text)
            if (c >= 0xAC00 && c <= 0xD7A3) return "Apple SD Gothic Neo";

        foreach (char c in text)
            if (c >= 0x3040 && c <= 0x30FF) return "Hiragino Sans";

        foreach (char c in text)
            if ((c >= 0x2E80 && c <= 0x9FFF) || (c >= 0xF900 && c <= 0xFAFF)) return FallbackFamily;

        foreach (char c in text)
            if (c >= 0x0600 && c <= 0x06FF) return "Geeza Pro";

        foreach (char c in text)
            if (c >= 0x0E00 && c <= 0x0E7F) return "Thonburi";

        return FallbackFamily;
    }

    public static SKTypeface Resolve(string text) => Resolve(text, null);

    public static SKTypeface Resolve(string text, string fontName)
    {
        string want = !string.IsNullOrEmpty(fontName) ? fontName.Trim() : (Global ?? "").Trim();

        if (want.StartsWith("file:", StringComparison.Ordinal))
        {
            string path = want.Substring(5);
            SKTypeface byFile;
            if (Cache.TryGetValue(want, out byFile)) return byFile;
            byFile = SKTypeface.FromFile(path);
            if (byFile != null) { Cache[want] = byFile; return byFile; }
            want = "";
        }

        string family = string.IsNullOrEmpty(want) ? FamilyFor(text) : want;

        SKTypeface tf;
        if (Cache.TryGetValue(family, out tf) && tf != null) return tf;

        tf = SKTypeface.FromFamilyName(family, SKFontStyle.Normal) ?? SKTypeface.FromFamilyName(FallbackFamily);
        if (tf == null) tf = SKTypeface.Default;
        Cache[family] = tf;
        return tf;
    }

    public static SKTypeface Resolve(Part p)
    {
        if (p == null) return Resolve("");
        return Resolve(p.Text, p.FontName);
    }

    public static void ClearCache() => Cache.Clear();
}
