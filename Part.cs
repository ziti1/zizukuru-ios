namespace Zizukuru.Core;

/// <summary>
/// 一个文字部件。X / Y 用 0~1 的相对坐标（相对画布边长），SizeRel 也是相对画布边长的比例。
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

    public string FontName = "";
    public string Lang = "zh";
    public string Src = "";

    public uint EffectiveInk(uint globalInk) => Ink == 0 ? globalInk : Ink;

    public Part Clone() => (Part)MemberwiseClone();
}
