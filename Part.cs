namespace Zizukuru.Core;

/// <summary>
/// 一个文字部件。X / Y 用 0~1 的相对坐标（相对画布边长），SizeRel 也是相对画布边长的比例。
/// 2.4.3 对齐：补上字体、语言、颜色、裁剪半边，跟桌面端 / 安卓端字段一一对应。
/// </summary>
public sealed class Part
{
    public string Text = "";
    public float X = 0.5f;
    public float Y = 0.5f;
    public float SizeRel = 0.3f;
    public float Scale = 1f;
    public float ScaleX = 1f;
    public float ScaleY = 1f;
    public float Rot;
    public int Group;

    /// <summary>ARGB 颜色；0 表示跟随全局墨色。</summary>
    public uint Ink;

    /// <summary>字体族名；file: 开头表示导入的字体文件。</summary>
    public string FontName = "";

    public string Lang = "zh";

    /// <summary>图片部件的本地文件路径；有值时按图片绘制，忽略 Text。</summary>
    public string ImgPath = "";

    public string Src = "";

    /// <summary>裁剪：0 不裁，1 保留 A 侧，2 保留 B 侧（沿裁剪线切开后各留一半）。</summary>
    public int ClipSide;

    /// <summary>裁剪线角度（度，部件本地坐标）。</summary>
    public float ClipAngle;

    /// <summary>裁剪线到部件中心的距离（相对字号）。</summary>
    public float ClipOffset;

    public uint EffectiveInk(uint globalInk) => Ink == 0 ? globalInk : Ink;

    public Part Clone() => (Part)MemberwiseClone();
}
