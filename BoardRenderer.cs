using System;
using System.Collections.Generic;
using SkiaSharp;

namespace Zizukuru.Core;

/// <summary>
/// 画布渲染：与桌面端 Board.DrawPart 同一套变换（平移 → 旋转 → 伸缩，绕部件中心绘制）。
/// 桌面端用 GDI+，这里换成 SkiaSharp，坐标约定完全一致。
/// </summary>
public static class BoardRenderer
{
    public const uint DefaultInk = 0xFF1C1C22;
    public const uint Accent = 0xFF2F6FE8;

    /// <summary>画布边框 + 十字中轴 + 全部部件。</summary>
    public static void DrawBoard(SKCanvas canvas, IReadOnlyList<Part> parts, float side,
                                 float ox, float oy, uint globalInk, Part selected = null)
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

        DrawParts(canvas, parts, side, ox, oy, globalInk, selected);
    }

    public static void DrawParts(SKCanvas canvas, IReadOnlyList<Part> parts, float side,
                                 float ox, float oy, uint globalInk, Part selected = null)
    {
        if (parts == null) return;
        for (int i = 0; i < parts.Count; i++)
            DrawPart(canvas, parts[i], side, ox, oy, globalInk, parts[i] == selected);
    }

    public static void DrawPart(SKCanvas canvas, Part p, float side, float ox, float oy,
                                uint globalInk, bool selected)
    {
        if (p == null || string.IsNullOrEmpty(p.Text)) return;

        float size = side * p.SizeRel * p.Scale;
        if (size <= 0.01f) return;

        canvas.Save();
        canvas.Translate(ox + p.X * side, oy + p.Y * side);
        canvas.RotateDegrees(p.Rot);
        canvas.Scale(p.ScaleX, p.ScaleY);

        using var typeface = GlyphFont.Resolve(p.Text);
        using var paint = new SKPaint
        {
            IsAntialias = true,
            Style = SKPaintStyle.Fill,
            Color = ToColor(p.EffectiveInk(globalInk)),
            Typeface = typeface,
            TextSize = size,
            SubpixelText = true,
        };

        float width = paint.MeasureText(p.Text);
        var metrics = paint.FontMetrics;
        float baseline = -(metrics.Ascent + metrics.Descent) / 2f;

        canvas.DrawText(p.Text, -width / 2f, baseline, paint);

        if (selected)
        {
            float pad = size * 0.07f;
            var box = new SKRect(
                -width / 2f - pad,
                baseline + metrics.Ascent - pad,
                width / 2f + pad,
                baseline + metrics.Descent + pad);

            using var dash = new SKPaint
            {
                Style = SKPaintStyle.Stroke,
                StrokeWidth = Math.Max(1.2f, side * 0.0035f),
                IsAntialias = true,
                Color = ToColor(Accent),
            };
            dash.PathEffect = SKPathEffect.CreateDash(new float[] { 4f, 3f }, 0f);
            canvas.DrawRect(box, dash);
        }

        canvas.Restore();
    }

    /// <summary>命中测试：按绘制变换还原包围盒，极细部件至少给 20px 宽高。</summary>
    public static Part HitTest(IReadOnlyList<Part> parts, float px, float py,
                               float side, float ox, float oy)
    {
        if (parts == null) return null;
        for (int i = parts.Count - 1; i >= 0; i--)
        {
            if (LocalRect(parts[i], side, out var r) && r.Contains(px, py)) return parts[i];
        }
        return null;
    }

    /// <summary>部件在画布坐标系（相对 ox/oy 之前）里的外接矩形，已含旋转与伸缩。</summary>
    public static bool LocalRect(Part p, float side, out SKRect rect)
    {
        rect = SKRect.Empty;
        if (p == null || string.IsNullOrEmpty(p.Text)) return false;

        float size = side * p.SizeRel * p.Scale;
        if (size <= 0.01f) return false;

        using var typeface = GlyphFont.Resolve(p.Text);
        using var paint = new SKPaint { Typeface = typeface, TextSize = size };
        float w = Math.Max(paint.MeasureText(p.Text), 1f);
        var m = paint.FontMetrics;
        float h = Math.Max(m.Descent - m.Ascent, 1f);

        float halfW = Math.Max(w * Math.Abs(p.ScaleX) / 2f, Math.Max(10f, side * 0.022f));
        float halfH = Math.Max(h * Math.Abs(p.ScaleY) / 2f, Math.Max(10f, side * 0.022f));

        double rad = p.Rot * Math.PI / 180.0;
        float cos = (float)Math.Cos(rad), sin = (float)Math.Sin(rad);
        float cx = p.X * side, cy = p.Y * side;

        float ex = Math.Abs(halfW * cos) + Math.Abs(halfH * sin);
        float ey = Math.Abs(halfW * sin) + Math.Abs(halfH * cos);

        rect = new SKRect(cx - ex - 2f, cy - ey - 2f, cx + ex + 2f, cy + ey + 2f);
        return true;
    }

    /// <summary>导出 1024×1024 PNG，坐标以画布边长为基准。</summary>
    public static byte[] RenderPng(IReadOnlyList<Part> parts, int px, uint globalInk, bool transparent)
    {
        var info = new SKImageInfo(px, px, SKColorType.Rgba8888, SKAlphaType.Premul);
        using var surface = SKSurface.Create(info);
        var canvas = surface.Canvas;
        canvas.Clear(transparent ? SKColors.Transparent : SKColors.White);
        DrawParts(canvas, parts, px, 0, 0, globalInk);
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
