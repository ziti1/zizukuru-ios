using System;
using System.Collections.Generic;

namespace Zizukuru.Core;

/// <summary>
/// 画板数据 + 编辑操作 + 撤销栈。UI 只调这里，不直接改 List，保证撤销 / 重做可靠。
/// </summary>
public sealed class BoardModel
{
    public readonly List<Part> Parts = new List<Part>();
    public readonly List<Part> Sel = new List<Part>();

    public uint Ink = BoardRenderer.DefaultInk;
    public bool Outline;
    public LangMode Mode = LangMode.Zh;

    public event EventHandler Changed;

    private sealed class Snapshot
    {
        public List<Part> Parts = new List<Part>();
        public List<int> SelIndex = new List<int>();
    }

    private readonly List<Snapshot> _undo = new List<Snapshot>();
    private readonly List<Snapshot> _redo = new List<Snapshot>();
    private readonly List<Part> _clip = new List<Part>();
    private const int MaxHistory = 60;

    public Part Selected
    {
        get
        {
            if (Sel.Count == 0) return null;
            return Sel[Sel.Count - 1];
        }
    }

    public void Touch(EventArgs e = null)
    {
        var h = Changed;
        if (h != null) h(this, e ?? EventArgs.Empty);
    }

    // ---------------- 撤销 / 重做 ----------------

    private Snapshot Capture()
    {
        var s = new Snapshot();
        for (int i = 0; i < Parts.Count; i++)
        {
            s.Parts.Add(Parts[i].Clone());
            if (Sel.Contains(Parts[i])) s.SelIndex.Add(i);
        }
        return s;
    }

    private void Restore(Snapshot s)
    {
        Parts.Clear();
        Sel.Clear();
        for (int i = 0; i < s.Parts.Count; i++) Parts.Add(s.Parts[i].Clone());
        foreach (int idx in s.SelIndex)
            if (idx >= 0 && idx < Parts.Count) Sel.Add(Parts[idx]);
    }

    public void Push()
    {
        _undo.Add(Capture());
        if (_undo.Count > MaxHistory) _undo.RemoveAt(0);
        _redo.Clear();
    }

    public bool CanUndo => _undo.Count > 0;
    public bool CanRedo => _redo.Count > 0;

    public void Undo()
    {
        if (_undo.Count == 0) return;
        var cur = Capture();
        var s = _undo[_undo.Count - 1];
        _undo.RemoveAt(_undo.Count - 1);
        _redo.Add(cur);
        Restore(s);
        Touch();
    }

    public void Redo()
    {
        if (_redo.Count == 0) return;
        var cur = Capture();
        var s = _redo[_redo.Count - 1];
        _redo.RemoveAt(_redo.Count - 1);
        _undo.Add(cur);
        Restore(s);
        Touch();
    }

    // ---------------- 选择 ----------------

    public void SelectOnly(Part p)
    {
        Sel.Clear();
        if (p != null) Sel.Add(p);
        Touch();
    }

    public void Toggle(Part p)
    {
        if (p == null) return;
        if (Sel.Contains(p)) Sel.Remove(p);
        else Sel.Add(p);
        Touch();
    }

    public void SelectAll()
    {
        Sel.Clear();
        Sel.AddRange(Parts);
        Touch();
    }

    public void ClearSel()
    {
        Sel.Clear();
        Touch();
    }

    // ---------------- 增删 ----------------

    public Part Add(string text, float x, float y, float sizeRel, bool push = true)
    {
        if (string.IsNullOrEmpty(text)) return null;
        if (push) Push();
        var p = new Part
        {
            Text = text,
            X = x,
            Y = y,
            SizeRel = sizeRel,
            Lang = Lang.Code(Mode),
        };
        Parts.Add(p);
        Sel.Clear();
        Sel.Add(p);
        Touch();
        return p;
    }

    /// <summary>按一行字依次添加（自动排布在画布中间）。</summary>
    public void AddRow(string text, float sizeRel, float centerY, bool push = true)
    {
        if (string.IsNullOrEmpty(text)) return;
        if (push) Push();

        var chars = new List<string>();
        var en = System.Globalization.StringInfo.GetTextElementEnumerator(text);
        while (en.MoveNext()) chars.Add(en.GetTextElement());
        if (chars.Count == 0) return;

        float step = Math.Min(0.22f, 0.8f / Math.Max(chars.Count, 1));
        float start = 0.5f - step * (chars.Count - 1) / 2f;
        Sel.Clear();
        for (int i = 0; i < chars.Count; i++)
        {
            var p = new Part
            {
                Text = chars[i],
                X = start + step * i,
                Y = centerY,
                SizeRel = sizeRel,
                Lang = Lang.Code(Mode),
            };
            Parts.Add(p);
            Sel.Add(p);
        }
        Touch();
    }

    public Part AddImage(string path, float sizeRel)
    {
        if (string.IsNullOrEmpty(path)) return null;
        Push();
        var p = new Part { ImgPath = path, X = 0.5f, Y = 0.5f, SizeRel = sizeRel };
        Parts.Add(p);
        Sel.Clear();
        Sel.Add(p);
        Touch();
        return p;
    }

    public void DeleteSelected()
    {
        if (Sel.Count == 0) return;
        Push();
        foreach (var p in Sel) Parts.Remove(p);
        Sel.Clear();
        Touch();
    }

    public void ClearAll()
    {
        if (Parts.Count == 0) return;
        Push();
        Parts.Clear();
        Sel.Clear();
        Touch();
    }

    // ---------------- 复制粘贴 / 层级 ----------------

    public void CopySelected()
    {
        _clip.Clear();
        foreach (var p in Sel) _clip.Add(p.Clone());
    }

    public bool CanPaste => _clip.Count > 0;

    public void Paste()
    {
        if (_clip.Count == 0) return;
        Push();
        Sel.Clear();
        foreach (var c in _clip)
        {
            var p = c.Clone();
            p.X = Math.Min(1.3f, p.X + 0.04f);
            p.Y = Math.Min(1.3f, p.Y + 0.04f);
            Parts.Add(p);
            Sel.Add(p);
        }
        Touch();
    }

    public void BringToFront()
    {
        if (Sel.Count == 0) return;
        Push();
        var list = new List<Part>(Sel);
        foreach (var p in list) { Parts.Remove(p); Parts.Add(p); }
        Touch();
    }

    public void SendToBack()
    {
        if (Sel.Count == 0) return;
        Push();
        var list = new List<Part>(Sel);
        list.Reverse();
        foreach (var p in list) { Parts.Remove(p); Parts.Insert(0, p); }
        Touch();
    }

    // ---------------- 变换 ----------------

    public void FlipH()
    {
        if (Parts.Count == 0) return;
        Push();
        var targets = Sel.Count > 0 ? new List<Part>(Sel) : new List<Part>(Parts);
        float cx = 0f;
        foreach (var p in targets) cx += p.X;
        cx /= Math.Max(1, targets.Count);
        foreach (var p in targets)
        {
            p.ScaleX = -p.ScaleX;
            p.Rot = -p.Rot;
            if (Sel.Count > 1) p.X = 2f * cx - p.X;
        }
        Touch();
    }

    public void FlipV()
    {
        if (Parts.Count == 0) return;
        Push();
        var targets = Sel.Count > 0 ? new List<Part>(Sel) : new List<Part>(Parts);
        float cy = 0f;
        foreach (var p in targets) cy += p.Y;
        cy /= Math.Max(1, targets.Count);
        foreach (var p in targets)
        {
            p.ScaleY = -p.ScaleY;
            p.Rot = -p.Rot;
            if (Sel.Count > 1) p.Y = 2f * cy - p.Y;
        }
        Touch();
    }

    public void ResetSelected()
    {
        if (Sel.Count == 0) return;
        Push();
        foreach (var p in Sel)
        {
            p.Scale = 1f;
            p.ScaleX = 1f;
            p.ScaleY = 1f;
            p.Rot = 0f;
            if (p.ClipSide != 0) { p.ClipSide = 0; p.ClipAngle = 0; p.ClipOffset = 0; }
        }
        Touch();
    }

    public void SetInk(uint ink)
    {
        if (Sel.Count == 0) return;
        Push();
        foreach (var p in Sel) p.Ink = ink;
        Touch();
    }

    public void SetFont(string family)
    {
        if (Sel.Count == 0) return;
        Push();
        foreach (var p in Sel) p.FontName = family ?? "";
        Touch();
    }

    // ---------------- 裁剪（拖线切开） ----------------

    /// <summary>用一条线把穿过的部件切成两半，返回切开数量。坐标是画布坐标（0~side）。</summary>
    public int Crop(float x1, float y1, float x2, float y2, float side)
    {
        float dx = x2 - x1, dy = y2 - y1;
        if (Math.Abs(dx) < 1f && Math.Abs(dy) < 1f) return 0;

        var snapshot = new List<Part>(Parts);
        var hits = new List<float[]>();
        var targets = new List<Part>();

        foreach (var p in snapshot)
        {
            if (string.IsNullOrEmpty(p.Text) && string.IsNullOrEmpty(p.ImgPath)) continue;

            var l1 = BoardRenderer.ToLocal(p, side, x1, y1);
            var l2 = BoardRenderer.ToLocal(p, side, x2, y2);
            float ldx = l2.X - l1.X, ldy = l2.Y - l1.Y;
            float len = (float)Math.Sqrt(ldx * ldx + ldy * ldy);
            if (len < 0.5f) continue;

            float ang = (float)(Math.Atan2(ldy, ldx) * 180.0 / Math.PI);
            double rad = ang * Math.PI / 180.0;
            float nx = -(float)Math.Sin(rad), ny = (float)Math.Cos(rad);

            BoardRenderer.LocalRect(p, side, out var frame);
            float mx = (l1.X + l2.X) / 2f, my = (l1.Y + l2.Y) / 2f;
            float off = mx * nx + my * ny;

            // 判断线是否真的穿过这个部件的外框
            float scaleRatio = Math.Abs(p.ScaleX) < 0.001f ? 0.001f : Math.Abs(p.ScaleX);
            float hw = frame.HalfW / scaleRatio;
            float hh = frame.HalfH;
            bool anyPos = false, anyNeg = false;
            for (int i = 0; i < 4; i++)
            {
                float sx = (i == 0 || i == 3) ? -hw : hw;
                float sy = (i < 2) ? -hh : hh;
                float d = sx * nx + sy * ny - off;
                if (d > 0) anyPos = true; else if (d < 0) anyNeg = true;
            }
            if (!(anyPos && anyNeg)) continue;

            float size = side * p.SizeRel * p.Scale;
            if (size <= 0.01f) continue;

            targets.Add(p);
            hits.Add(new[] { ang, off / size });
        }

        if (targets.Count == 0) return 0;

        Push();
        for (int i = 0; i < targets.Count; i++)
        {
            var p = targets[i];
            float ang = hits[i][0];
            float offUnits = hits[i][1];

            var other = p.Clone();
            p.ClipSide = 1;
            p.ClipAngle = ang;
            p.ClipOffset = offUnits;
            other.ClipSide = 2;
            other.ClipAngle = ang;
            other.ClipOffset = offUnits;

            // 沿线的法线把两半各推开一点，切开后肉眼能看出缝
            float size = side * p.SizeRel * p.Scale;
            double boardRad = ((p.Rot + ang) * Math.PI) / 180.0;
            float bnx = -(float)Math.Sin(boardRad), bny = (float)Math.Cos(boardRad);
            float gap = Math.Max(0.002f, size * 0.018f / side);
            p.X += bnx * gap;
            p.Y += bny * gap;
            other.X -= bnx * gap;
            other.Y -= bny * gap;

            Parts.Add(other);
            if (Sel.Contains(p)) Sel.Add(other);
        }

        Touch();
        return targets.Count;
    }

    // ---------------- 导出 ----------------

    public byte[] RenderPng(int px, bool transparent)
    {
        return BoardRenderer.RenderPng(Parts, px, Ink, transparent, Outline);
    }

    public string BuildCode() => ZCode.Build(Parts, Ink);

    public int ImportCode(string raw)
    {
        var list = ZCode.Parse(raw);
        if (list.Count == 0) return 0;
        Push();
        Parts.Clear();
        Sel.Clear();
        foreach (var p in list)
        {
            Parts.Add(p);
            Sel.Add(p);
        }
        ZCode.Fit(Parts);
        Touch();
        return list.Count;
    }
}
