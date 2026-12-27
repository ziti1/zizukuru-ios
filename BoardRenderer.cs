using System;
using System.Collections.Generic;
using SkiaSharp;

namespace Zizukuru.Core;

/// <summary>
/// 画布渲染：与桌面端 Board.DrawPart 同一套变换（平移 → 旋转 → 伸缩，绕部件中心绘制）。
/// 桌面端用 GDI+，这里换成 SkiaSharp；另加裁剪半边、描边、选中框与 9 个控制点。
/// </summary>
public static class BoardRenderer
{
    public const uint DefaultInk = 0xFF1C1C22;
    public const uint Accent = 0xFF2F6FE8;

    private static readonly Dictionary<string, SKBitmap> Images = new Dictionary<string, SKBitmap>();

    // ---------------- 度量 ----------------

    /// <summary>部件在当前画布上的外接尺寸（未乘 ScaleX / ScaleY）。</summary>
    public static void Measure(Part p, float side, out float w, out float h)
    {
        w = 1f; h = 1f;
        if (p == null) return;

        float size = side * p.SizeRel * p.Scale;
        if (size <= 0.01f) size = 0.01f;

        if (!string.IsNullOrEmpty(p.ImgPath))
        {
            var bmp = LoadImage(p.ImgPath);
            float aspect = 1f;
            if (bmp != null && bmp.Height > 0) aspect = (float)bmp.Width / bmp.Height;
            h = size;
            w = size * Math.Max(0.02f, aspect);
            return;
        }

        if (string.IsNullOrEmpty(p.Text)) { w = size * 0.4f; h = size * 0.4f; return; }

        using var typeface = GlyphFont.Resolve(p);
        using var paint = new SKPaint { Typeface = typeface, TextSize = size, SubpixelText = true };
        w = Math.Max(paint.MeasureText(p.Text), size * 0.2f);
        var m = paint.FontMetrics;
        h = Math.Max(m.Descent - m.Ascent, size * 0.2f);
    }

    public static SKBitmap LoadImage(string path)
    {
        if (string.IsNullOrEmpty(path)) return null;
        SKBitmap bmp;
        if (Images.TryGetValue(path, out bmp) && bmp != null) return bmp;
        try
        {
            bmp = SKBitmap.Decode(path);
            if (bmp != null) Images[path] = bmp;
        }
        catch { bmp = null; }
        return bmp;
    }

    public static void DropImage(string path)
    {
        if (!string.IsNullOrEmpty(path)) Images.Remove(path);
    }

    // ---------------- 绘制 ----------------

    public static void DrawBoard(SKCanvas canvas, IReadOnlyList<Part> parts, float side,
                                 float ox, float oy, uint globalInk, bool outline,
                                 IReadOnlyList<Part> selection = null,
                                 bool handles = false,
                                 SKPoint[] cropLine = null)
    {
        using (var border = new SKPaint
        {
            Style = SKPaintStyle.Stroke,
            StrokeWidth = 1f,
            IsAntialias = true,
            Color = new SKColor(0xE9, 0xE5, 0xDE),
        })
        {
            canvas.DrawRect(ox, oy, side, side, border);
        }

        using (var cross = new SKPaint
        {
            Style = SKPaintStyle.Stroke,
            StrokeWidth = 1f,
            IsAntialias = false,
            Color = new SKColor(0xF2, 0xEF, 0xEA),
        })
        {
            canvas.DrawLine(ox + side / 2f, oy, ox + side / 2f, oy + side, cross);
            canvas.DrawLine(ox, oy + side / 2f, ox + side, oy + side / 2f, cross);
        }

        if (parts != null)
        {
            for (int i = 0; i < parts.Count; i++)
                DrawPart(canvas, parts[i], side, ox, oy, globalInk, outline, false);
        }

        if (selection != null && selection.Count > 0)
        {
            // 先画所有选框，再只给唯一选中项画控制点
            for (int i = 0; i < selection.Count; i++)
                DrawSelection(canvas, selection[i], side, ox, oy, false);
            if (handles && selection.Count == 1)
                DrawSelection(canvas, selection[0], side, ox, oy, true);
        }

        if (cropLine != null && cropLine.Length >= 2)
        {
            using var pen = new SKPaint
            {
                Style = SKPaintStyle.Stroke,
                StrokeWidth = Math.Max(1.5f, side * 0.004f),
                IsAntialias = true,
                Color = new SKColor(0xE8, 0x5D, 0x3F),
            };
            pen.PathEffect = SKPathEffect.CreateDash(new float[] { 6f, 4f }, 0f);
            canvas.DrawLine(ox + cropLine[0].X, oy + cropLine[0].Y, ox + cropLine[1].X, oy + cropLine[1].Y, pen);
        }
    }

    public static void DrawPart(SKCanvas canvas, Part p, float side, float ox, float oy,
                                uint globalInk, bool outline, bool selected)
    {
        if (p == null) return;

        bool isImage = !string.IsNullOrEmpty(p.ImgPath);
        if (!isImage && string.IsNullOrEmpty(p.Text)) return;

        float size = side * p.SizeRel * p.Scale;
        if (size <= 0.01f) return;

        canvas.Save();
        canvas.Translate(ox + p.X * side, oy + p.Y * side);
        canvas.RotateDegrees(p.Rot);
        canvas.Scale(p.ScaleX, p.ScaleY);

        if (p.ClipSide != 0)
        {
            using var clip = ClipPath(size, p.ClipAngle, p.ClipOffset, p.ClipSide == 1);
            canvas.ClipPath(clip, SKClipOperation.Intersect, true);
        }

        uint ink = p.EffectiveInk(globalInk);

        if (isImage)
        {
            var bmp = LoadImage(p.ImgPath);
            if (bmp != null)
            {
                float aspect = bmp.Height > 0 ? (float)bmp.Width / bmp.Height : 1f;
                float w = size * Math.Max(0.02f, aspect);
                float h = size;
                using var paint = new SKPaint { IsAntialias = true, FilterQuality = SKFilterQuality.High };
                canvas.DrawBitmap(bmp, new SKRect(-w / 2f, -h / 2f, w / 2f, h / 2f), paint);
            }
        }
        else
        {
            using var typeface = GlyphFont.Resolve(p);
            using var paint = new SKPaint
            {
                IsAntialias = true,
                Style = outline ? SKPaintStyle.StrokeAndFill : SKPaintStyle.Fill,
                StrokeWidth = outline ? Math.Max(1f, size * 0.045f) : 0f,
                StrokeJoin = SKStrokeJoin.Round,
                Color = ToColor(ink),
                Typeface = typeface,
                TextSize = size,
                SubpixelText = true,
            };

            float width = paint.MeasureText(p.Text);
            var metrics = paint.FontMetrics;
            float baseline = -(metrics.Ascent + metrics.Descent) / 2f;
            canvas.DrawText(p.Text, -width / 2f, baseline, paint);
        }

        canvas.Restore();
    }

    private static SKPath ClipPath(float size, float angleDeg, float offsetUnits, bool keepA)
    {
        double a = angleDeg * Math.PI / 180.0;
        float cos = (float)Math.Cos(a), sin = (float)Math.Sin(a);
        // 线方向 t，法线 n
        float tx = cos, ty = sin;
        float nx = -sin, ny = cos;
        float off = offsetUnits * size;
        float big = Math.Max(size * 20f, 1000f);

        float cx = nx * off, cy = ny * off;
        float sign = keepA ? 1f : -1f;

        // 起点在线上，向法线正侧（或反侧）张开的巨大四边形
        float ax = cx - tx * big, ay = cy - ty * big;
        float bx = cx + tx * big, by = cy + ty * big;

        var path = new SKPath();
        path.MoveTo(ax, ay);
        path.LineTo(bx, by);
        path.LineTo(bx + nx * big * sign, by + ny * big * sign);
        path.LineTo(ax + nx * big * sign, ay + ny * big * sign);
        path.Close();
        return path;
    }

    public static void DrawSelection(SKCanvas canvas, Part p, float side, float ox, float oy, bool withHandles)
    {
        if (p == null) return;
        Measure(p, side, out float w, out float h);
        float pad = Math.Max(4f, side * 0.012f);
        float hw = w / 2f + pad, hh = h / 2f + pad;

        canvas.Save();
        canvas.Translate(ox + p.X * side, oy + p.Y * side);
        canvas.RotateDegrees(p.Rot);
        canvas.Scale(p.ScaleX, p.ScaleY);

        using (var dash = new SKPaint
        {
            Style = SKPaintStyle.Stroke,
            StrokeWidth = Math.Max(1.2f, side * 0.0032f),
            IsAntialias = true,
            Color = ToColor(Accent),
        })
        {
            dash.PathEffect = SKPathEffect.CreateDash(new float[] { 4f, 3f }, 0f);
            canvas.DrawRect(-hw, -hh, hw * 2f, hh * 2f, dash);
        }

        if (withHandles)
        {
            float r = Math.Max(3f, side * 0.011f);
            using var fill = new SKPaint { Style = SKPaintStyle.Fill, IsAntialias = true, Color = SKColors.White };
            using var stroke = new SKPaint
            {
                Style = SKPaintStyle.Stroke,
                StrokeWidth = Math.Max(1.2f, side * 0.003f),
                IsAntialias = true,
                Color = ToColor(Accent),
            };

            foreach (var pt in HandleLocals(hw, hh, side))
            {
                canvas.DrawCircle(pt.X, pt.Y, r, fill);
                canvas.DrawCircle(pt.X, pt.Y, r, stroke);
            }

            // 旋转圆点与框顶之间的连线
            float knobY = -hh - KnobDistance(side);
            canvas.DrawLine(0, -hh, 0, knobY + r, stroke);
            canvas.DrawCircle(0, knobY, r * 1.15f, fill);
            canvas.DrawCircle(0, knobY, r * 1.15f, stroke);
        }

        canvas.Restore();
    }

    private static float KnobDistance(float side) => Math.Max(22f, side * 0.055f);

    /// <summary>局部坐标里的 8 个控制点 + 旋转点（顺序：TL TR BR BL T R B L ROT）。</summary>
    private static SKPoint[] HandleLocals(float hw, float hh, float side)
    {
        float ky = -hh - KnobDistance(side);
        return new[]
        {
            new SKPoint(-hw, -hh), new SKPoint(hw, -hh), new SKPoint(hw, hh), new SKPoint(-hw, hh),
            new SKPoint(0, -hh), new SKPoint(hw, 0), new SKPoint(0, hh), new SKPoint(-hw, 0),
            new SKPoint(0, ky),
        };
    }

    /// <summary>把局部点变换成画布坐标（与绘制同一个矩阵：平移 → 旋转 → 伸缩）。</summary>
    public static SKPoint ToBoard(Part p, float side, SKPoint local)
    {
        double a = p.Rot * Math.PI / 180.0;
        float cos = (float)Math.Cos(a), sin = (float)Math.Sin(a);
        float lx = local.X * p.ScaleX;
        float ly = local.Y * p.ScaleY;
        return new SKPoint(p.X * side + lx * cos - ly * sin,
                           p.Y * side + lx * sin + ly * cos);
    }

    /// <summary>画布坐标反算回部件局部坐标（不做比例缩放的逆，方便控制点变换用）。</summary>
    public static SKPoint ToLocal(Part p, float side, float bx, float by)
    {
        double a = -p.Rot * Math.PI / 180.0;
        float cos = (float)Math.Cos(a), sin = (float)Math.Sin(a);
        float dx = bx - (float)(p.X * side);
        float dy = by - (float)(p.Y * side);
        float lx = dx * cos - dy * sin;
        float ly = dx * sin + dy * cos;
        return new SKPoint(p.ScaleX == 0 ? lx : lx / p.ScaleX, p.ScaleY == 0 ? ly : ly / p.ScaleY);
    }

    /// <summary>9 个控制点在画布坐标（未加 ox / oy）下的位置；索引 0~7 是框点，8 是旋转点。</summary>
    public static SKPoint[] Handles(Part p, float side)
    {
        Measure(p, side, out float w, out float h);
        float pad = Math.Max(4f, side * 0.012f);
        var locals = HandleLocals(w / 2f + pad, h / 2f + pad, side);
        var r = new SKPoint[locals.Length];
        for (int i = 0; i < locals.Length; i++) r[i] = ToBoard(p, side, locals[i]);
        return r;
    }

    /// <summary>命中某个控制点（容差按点数算），返回索引；没命中返回 -1。</summary>
    public static int HitHandle(Part p, float side, float bx, float by, float tolerance)
    {
        if (p == null) return -1;
        var pts = Handles(p, side);
        for (int i = 0; i < pts.Length; i++)
        {
            float dx = pts[i].X - bx, dy = pts[i].Y - by;
            if (dx * dx + dy * dy <= tolerance * tolerance) return i;
        }
        return -1;
    }

    /// <summary>命中测试：按绘制变换还原包围盒（含 ScaleX / ScaleY），极细部件至少给 20px 宽高。</summary>
    public static Part HitTest(IReadOnlyList<Part> parts, float px, float py, float side, float ox, float oy)
    {
        if (parts == null) return null;
        for (int i = parts.Count - 1; i >= 0; i--)
        {
            if (LocalRect(parts[i], side, out var r))
            {
                var local = ToLocal(parts[i], side, px, py);
                if (Math.Abs(local.X) <= r.HalfW && Math.Abs(local.Y) <= r.HalfH) return parts[i];
            }
        }
        return null;
    }

    public struct FrameRect
    {
        public float HalfW, HalfH;
    }

    /// <summary>部件在自身局部坐标里的半宽半高（含最小可点面积）。</summary>
    public static bool LocalRect(Part p, float side, out FrameRect rect)
    {
        rect = default;
        if (p == null) return false;
        if (string.IsNullOrEmpty(p.Text) && string.IsNullOrEmpty(p.ImgPath)) return false;

        Measure(p, side, out float w, out float h);
        float minHalf = Math.Max(10f, side * 0.022f);
        rect.HalfW = Math.Max(w / 2f, minHalf);
        rect.HalfH = Math.Max(h / 2f, minHalf);
        return true;
    }

    /// <summary>导出 PNG，坐标以画布边长为基准。</summary>
    public static byte[] RenderPng(IReadOnlyList<Part> parts, int px, uint globalInk, bool transparent, bool outline)
    {
        var info = new SKImageInfo(px, px, SKColorType.Rgba8888, SKAlphaType.Premul);
        using var surface = SKSurface.Create(info);
        var canvas = surface.Canvas;
        canvas.Clear(transparent ? SKColors.Transparent : SKColors.White);
        if (parts != null)
        {
            for (int i = 0; i < parts.Count; i++)
                DrawPart(canvas, parts[i], px, 0, 0, globalInk, outline, false);
        }
        canvas.Flush();

        using var image = surface.Snapshot();
        using var data = image.Encode(SKEncodedImageFormat.Png, 100);
        return data.ToArray();
    }

    public static SKColor ToColor(uint argb) => new SKColor(
        (byte)((argb >> 16) & 0xFF),
        (byte)((argb >> 8) & 0xFF),
        (byte)(argb & 0xFF),
        (byte)((argb >> 24) & 0xFF));
}
