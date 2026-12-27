using System;
using System.Collections.Generic;
using CoreGraphics;
using SkiaSharp;
using UIKit;
using Zizukuru.Core;

namespace Zizukuru.IOS
{
    /// <summary>
    /// 画布：SkiaSharp 离屏渲染成位图，再交给 UIView 上屏（不依赖 SkiaSharp.Views.iOS）。
    /// 手势：单指拖动 / 拖角拉伸 / 拖边单向拉 / 拖圆点旋转 / 双指缩放旋转 / 拖线裁剪。
    /// </summary>
    public class CanvasView : UIView
    {
        public const float PadPoints = 14f;

        public BoardModel Model;

        /// <summary>裁剪工具：一次性拖出一条线，把线穿过的部件切成两半。</summary>
        public bool CropMode;

        /// <summary>多选模式：点选累加。</summary>
        public bool MultiSelect;

        public event EventHandler Edited;

        private enum DragMode { None, Move, Corner, Edge, Rotate, Crop }

        private DragMode _mode;
        private int _handle = -1;
        private CGPoint _lastPan;
        private nfloat _lastScale = 1f;
        private nfloat _lastRotation;
        private float _startSize = 0.3f;
        private readonly List<float> _startX = new List<float>();
        private readonly List<float> _startY = new List<float>();
        private CGPoint _cropA, _cropB;
        private bool _cropping;

        private SKBitmap _bitmap;
        private CGBitmapContext _bitmapContext;

        public CanvasView()
        {
            BackgroundColor = UIColor.White;
            Opaque = true;
            MultipleTouchEnabled = true;
            SetupGestures();
        }

        public float Side => Math.Max(60f, (float)Math.Min((double)Bounds.Width, (double)Bounds.Height) - PadPoints * 2f);

        public CGPoint Origin => new CGPoint(((double)Bounds.Width - Side) / 2.0, ((double)Bounds.Height - Side) / 2.0);

        public override void Draw(CGRect rect)
        {
            var ctx = UIGraphics.GetCurrentContext();
            if (ctx == null || Model == null) return;

            var image = RenderImage();
            if (image == null) return;

            // UIKit 绘制坐标系 y 向下，CGImage 直接画会上下颠倒，这里翻转回来。
            ctx.SaveState();
            ctx.TranslateCTM(0, Bounds.Height);
            ctx.ScaleCTM(1f, -1f);
            ctx.DrawImage(new CGRect(0, 0, Bounds.Width, Bounds.Height), image);
            ctx.RestoreState();
        }

        private CGImage RenderImage()
        {
            int w = (int)Math.Max(1, Math.Round((double)Bounds.Width));
            int h = (int)Math.Max(1, Math.Round((double)Bounds.Height));
            if (w <= 1 || h <= 1) return null;

            if (_bitmap == null || _bitmap.Width != w || _bitmap.Height != h)
            {
                if (_bitmapContext != null) { _bitmapContext.Dispose(); _bitmapContext = null; }
                if (_bitmap != null) { _bitmap.Dispose(); _bitmap = null; }

                _bitmap = new SKBitmap(new SKImageInfo(w, h, SKColorType.Bgra8888, SKAlphaType.Premul));
                _bitmapContext = new CGBitmapContext(
                    _bitmap.GetPixels(), w, h, 8, _bitmap.RowBytes,
                    CGColorSpace.CreateDeviceRGB(),
                    CGBitmapFlags.PremultipliedFirst | CGBitmapFlags.ByteOrder32Little);
            }

            using (var canvas = new SKCanvas(_bitmap))
            {
                canvas.Clear(SKColors.White);
                var org = Origin;
                SKPoint[] cropLine = null;
                if (_cropping)
                    cropLine = new[] { new SKPoint((float)(_cropA.X - org.X), (float)(_cropA.Y - org.Y)),
                                       new SKPoint((float)(_cropB.X - org.X), (float)(_cropB.Y - org.Y)) };

                BoardRenderer.DrawBoard(canvas, Model.Parts, Side, (float)org.X, (float)org.Y,
                                        Model.Ink, Model.Outline, Model.Sel, !CropMode, cropLine);
                canvas.Flush();
            }

            return _bitmapContext.ToImage();
        }

        public void Refresh()
        {
            SetNeedsDisplay();
            var handler = Edited;
            if (handler != null) handler(this, EventArgs.Empty);
        }

        public Part HitTest(CGPoint pointInView)
        {
            if (Model == null) return null;
            var org = Origin;
            return BoardRenderer.HitTest(Model.Parts, (float)(pointInView.X - org.X), (float)(pointInView.Y - org.Y), Side, 0, 0);
        }

        private void SetupGestures()
        {
            var tap = new UITapGestureRecognizer(OnTap);
            var pan = new UIPanGestureRecognizer(OnPan);
            var pinch = new UIPinchGestureRecognizer(OnPinch);
            var rotate = new UIRotationGestureRecognizer(OnRotate);

            pan.MaximumNumberOfTouches = 1;
            pan.ShouldRecognizeSimultaneously = (a, b) => true;
            pinch.ShouldRecognizeSimultaneously = (a, b) => true;
            rotate.ShouldRecognizeSimultaneously = (a, b) => true;

            AddGestureRecognizer(tap);
            AddGestureRecognizer(pan);
            AddGestureRecognizer(pinch);
            AddGestureRecognizer(rotate);
        }

        private void OnTap(UITapGestureRecognizer g)
        {
            if (Model == null || CropMode) return;
            var hit = HitTest(g.LocationInView(this));
            if (hit == null) { Model.ClearSel(); Refresh(); return; }
            if (MultiSelect) Model.Toggle(hit); else Model.SelectOnly(hit);
            Refresh();
        }

        private void OnPan(UIPanGestureRecognizer g)
        {
            if (Model == null) return;
            var point = g.LocationInView(this);

            if (g.State == UIGestureRecognizerState.Began)
            {
                _lastPan = point;

                if (CropMode)
                {
                    _mode = DragMode.Crop;
                    _cropA = point;
                    _cropB = point;
                    _cropping = true;
                    Refresh();
                    return;
                }

                var org = Origin;
                float bx = (float)(point.X - org.X), by = (float)(point.Y - org.Y);

                if (Model.Sel.Count == 1)
                {
                    int h = BoardRenderer.HitHandle(Model.Sel[0], Side, bx, by, 26f);
                    if (h >= 0)
                    {
                        _handle = h;
                        _mode = h == 8 ? DragMode.Rotate : (h >= 4 ? DragMode.Edge : DragMode.Corner);
                        _startSize = Model.Sel[0].SizeRel;
                        Model.Push();
                        return;
                    }
                }

                var hit = HitTest(point);
                if (hit != null)
                {
                    if (MultiSelect) Model.Toggle(hit);
                    else if (!Model.Sel.Contains(hit)) Model.SelectOnly(hit);
                }
                else if (!MultiSelect)
                {
                    Model.ClearSel();
                }

                if (Model.Sel.Count > 0)
                {
                    Model.Push();
                    _startX.Clear();
                    _startY.Clear();
                    foreach (var p in Model.Sel) { _startX.Add(p.X); _startY.Add(p.Y); }
                    _mode = DragMode.Move;
                }
                else
                {
                    _mode = DragMode.None;
                }
                Refresh();
                return;
            }

            if (g.State == UIGestureRecognizerState.Changed)
            {
                float side = Side;

                if (_mode == DragMode.Crop)
                {
                    _cropB = point;
                    Refresh();
                    return;
                }

                if (_mode == DragMode.Move)
                {
                    var delta = g.TranslationInView(this);
                    for (int i = 0; i < Model.Sel.Count && i < _startX.Count; i++)
                    {
                        var p = Model.Sel[i];
                        p.X = Math.Max(-0.4f, Math.Min(1.4f, _startX[i] + (float)(delta.X / side)));
                        p.Y = Math.Max(-0.4f, Math.Min(1.4f, _startY[i] + (float)(delta.Y / side)));
                    }
                    Refresh();
                    return;
                }

                if (_mode == DragMode.Corner || _mode == DragMode.Edge)
                {
                    var p = Model.Sel[0];
                    var org = Origin;
                    float bx = (float)(point.X - org.X), by = (float)(point.Y - org.Y);
                    var local = BoardRenderer.ToLocal(p, side, bx, by);

                    BoardRenderer.Measure(p, side, out float w0, out float h0);
                    float hw = Math.Max(4f, w0 / 2f), hh = Math.Max(4f, h0 / 2f);

                    bool doX = _mode == DragMode.Corner || _handle == 5 || _handle == 7;
                    bool doY = _mode == DragMode.Corner || _handle == 4 || _handle == 6;

                    if (doX)
                    {
                        float nx = Math.Abs(local.X) / hw;
                        nx = Math.Max(0.05f, Math.Min(20f, nx));
                        p.ScaleX = (p.ScaleX < 0 ? -1f : 1f) * nx;
                    }
                    if (doY)
                    {
                        float ny = Math.Abs(local.Y) / hh;
                        ny = Math.Max(0.05f, Math.Min(20f, ny));
                        p.ScaleY = (p.ScaleY < 0 ? -1f : 1f) * ny;
                    }
                    Refresh();
                    return;
                }

                if (_mode == DragMode.Rotate)
                {
                    var p = Model.Sel[0];
                    var org = Origin;
                    float dx = (float)(point.X - org.X) - p.X * side;
                    float dy = (float)(point.Y - org.Y) - p.Y * side;
                    double deg = Math.Atan2(dy, dx) * 180.0 / Math.PI + 90.0;
                    p.Rot = (float)((deg % 360.0 + 360.0) % 360.0);
                    Refresh();
                    return;
                }
            }

            if (g.State == UIGestureRecognizerState.Ended ||
                g.State == UIGestureRecognizerState.Cancelled ||
                g.State == UIGestureRecognizerState.Failed)
            {
                if (_mode == DragMode.Crop && _cropping)
                {
                    _cropping = false;
                    var org = Origin;
                    Model.Crop((float)(_cropA.X - org.X), (float)(_cropA.Y - org.Y),
                               (float)(_cropB.X - org.X), (float)(_cropB.Y - org.Y), Side);
                    Refresh();
                }
                _mode = DragMode.None;
                _handle = -1;
                _lastPan = point;
            }
        }

        private void OnPinch(UIPinchGestureRecognizer g)
        {
            if (Model == null || Model.Sel.Count == 0 || CropMode) return;

            if (g.State == UIGestureRecognizerState.Began)
            {
                _lastScale = g.Scale;
                Model.Push();
                return;
            }
            if (g.State != UIGestureRecognizerState.Changed) return;

            float ratio = (float)(g.Scale / _lastScale);
            _lastScale = g.Scale;
            foreach (var p in Model.Sel)
                p.SizeRel = Math.Max(0.02f, Math.Min(2f, p.SizeRel * ratio));
            Refresh();
        }

        private void OnRotate(UIRotationGestureRecognizer g)
        {
            if (Model == null || Model.Sel.Count == 0 || CropMode) return;

            if (g.State == UIGestureRecognizerState.Began)
            {
                _lastRotation = g.Rotation;
                Model.Push();
                return;
            }
            if (g.State != UIGestureRecognizerState.Changed) return;

            float deltaDeg = (float)((g.Rotation - _lastRotation) * 180.0 / Math.PI);
            _lastRotation = g.Rotation;
            foreach (var p in Model.Sel)
                p.Rot = ((p.Rot + deltaDeg) % 360f + 360f) % 360f;
            Refresh();
        }

        // ---- 供工具条调用 ----

        public void NudgeSize(float factor)
        {
            if (Model == null || Model.Sel.Count == 0) return;
            Model.Push();
            foreach (var p in Model.Sel)
                p.SizeRel = Math.Max(0.02f, Math.Min(2f, p.SizeRel * factor));
            Refresh();
        }

        public void NudgeRotation(float degrees)
        {
            if (Model == null || Model.Sel.Count == 0) return;
            Model.Push();
            foreach (var p in Model.Sel)
                p.Rot = ((p.Rot + degrees) % 360f + 360f) % 360f;
            Refresh();
        }
    }
}
