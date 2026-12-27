using SkiaSharp;

namespace Zizukuru.Core;

/// <summary>
/// 按字符所属文字系统挑系统字体。iOS 上没有 Windows 那种「字体族 + 后备」机制，
/// 直接按 Unicode 区段选最靠得住的系统字体。
/// </summary>
public static class GlyphFont
{
    public const string FallbackFamily = "PingFang SC";

    public static string FamilyFor(string text)
    {
        if (string.IsNullOrEmpty(text)) return FallbackFamily;

        // 韩文
        foreach (char c in text)
            if (c >= 0xAC00 && c <= 0xD7A3) return "Apple SD Gothic Neo";

        // 假名
        foreach (char c in text)
            if (c >= 0x3040 && c <= 0x30FF) return "Hiragino Sans";

        // 汉字 / 部首 / CJK 兼容
        foreach (char c in text)
            if ((c >= 0x2E80 && c <= 0x9FFF) || (c >= 0xF900 && c <= 0xFAFF)) return FallbackFamily;

        // 阿拉伯文
        foreach (char c in text)
            if (c >= 0x0600 && c <= 0x06FF) return "Geeza Pro";

        // 泰文
        foreach (char c in text)
            if (c >= 0x0E00 && c <= 0x0E7F) return "Thonburi";

        return FallbackFamily;
    }

    public static SKTypeface Resolve(string text)
    {
        var tf = SKTypeface.FromFamilyName(FamilyFor(text), SKFontStyle.Normal);
        return tf ?? SKTypeface.Default;
    }
}
