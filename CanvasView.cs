using System;
using System.Collections.Generic;
using CoreGraphics;
using SkiaSharp;
using UIKit;
using Zizukuru.Core;

namespace Zizukuru.IOS
{
    /// <summary>画布：SkiaSharp 离屏渲染成位图，再交给 UIView 上屏。不依赖 SkiaSharp.Views.iOS。</summary>
    public class CanvasView : UIView
    {
        public const float PadPoints = 14f;

        public List<Part> Parts { get; } = new List<Part>();
        public Part Selected { get; set; }
        public uint Ink { get; set; } = BoardRenderer.DefaultInk;

        /// <summary>选中项或部件集合变化时触发（刷新字码显示）。</summary>
        public event EventHandler Changed;

        private Part _drag;
        private CGPoint _lastPan;
        private nfloat _lastScale = 1f;
        private nfloat _lastRotation;

        private SKBitmap _bitmap;
        private CGBitmapContext _bitmapContext;

        public CanvasView()
        {
            BackgroundColor = UIColor.White;
            Opaque = true;
            SetupGestures();
        }

        public float Side => Math.Max(60f, (float)Math.Min((double)Bounds.Width, (double)Bounds.Height) - PadPoints * 2f);

        public CGPoint Origin => new CGPoint(((double)Bounds.Width - Side) / 2.0, ((double)Bounds.Height - Side) / 2.0);

        public override void Draw(CGRect rect)
        {
            var ctx = UIGraphics.GetCurrentContext();
            if (ctx == null) return;

            var image = RenderImage();
            if (image == null) return;

            // UIKit 的绘制坐标系是 y 向下，CGImage 直接画会上下颠倒，这里翻转回来。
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
                BoardRenderer.DrawBoard(canvas, Parts, Side, (float)org.X, (float)org.Y, Ink, Selected);
                canvas.Flush();
            }

            return _bitmapContext.ToImage();
        }

        public void Refresh()
        {
            SetNeedsDisplay();
            var handler = Changed;
            if (handler != null) handler(this, EventArgs.Empty);
        }

        public Part HitTest(CGPoint pointInView)
        {
            var org = Origin;
            return BoardRenderer.HitTest(Parts, (float)(pointInView.X - org.X), (float)(pointInView.Y - org.Y), Side, 0, 0);
        }

        private void SetupGestures()
        {
            var tap = new UITapGestureRecognizer(OnTap);
            var pan = new UIPanGestureRecognizer(OnPan);
            var pinch = new UIPinchGestureRecognizer(OnPinch);
            var rotate = new UIRotationGestureRecognizer(OnRotate);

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
            Selected = HitTest(g.LocationInView(this));
            Refresh();
        }

        private void OnPan(UIPanGestureRecognizer g)
        {
            var point = g.LocationInView(this);

            if (g.State == UIGestureRecognizerState.Began)
            {
                var hit = HitTest(point);
                if (hit != null) Selected = hit;
                _drag = hit ?? Selected;
                _lastPan = point;
                Refresh();
                return;
            }

            if (g.State == UIGestureRecognizerState.Changed && _drag != null)
            {
                float side = Side;
                var delta = g.TranslationInView(this);
                _drag.X += (float)(delta.X / side);
                _drag.Y += (float)(delta.Y / side);
                _drag.X = Math.Max(-0.4f, Math.Min(1.4f, _drag.X));
                _drag.Y = Math.Max(-0.4f, Math.Min(1.4f, _drag.Y));
                g.SetTranslation(CGPoint.Empty, this);
                Refresh();
            }

            if (g.State == UIGestureRecognizerState.Ended ||
                g.State == UIGestureRecognizerState.Cancelled ||
                g.State == UIGestureRecognizerState.Failed)
            {
                _drag = null;
            }
        }

        private void OnPinch(UIPinchGestureRecognizer g)
        {
            if (Selected == null) return;

            if (g.State == UIGestureRecognizerState.Began)
            {
                _lastScale = g.Scale;
                return;
            }
            if (g.State != UIGestureRecognizerState.Changed) return;

            float ratio = (float)(g.Scale / _lastScale);
            _lastScale = g.Scale;
            Selected.SizeRel = Math.Max(0.02f, Math.Min(2f, Selected.SizeRel * ratio));
            Refresh();
        }

        private void OnRotate(UIRotationGestureRecognizer g)
        {
            if (Selected == null) return;

            if (g.State == UIGestureRecognizerState.Began)
            {
                _lastRotation = g.Rotation;
                return;
            }
            if (g.State != UIGestureRecognizerState.Changed) return;

            float deltaDeg = (float)((g.Rotation - _lastRotation) * 180.0 / Math.PI);
            _lastRotation = g.Rotation;
            Selected.Rot = ((Selected.Rot + deltaDeg) % 360f + 360f) % 360f;
            Refresh();
        }

        // ---- 供底部工具条调用 ----

        public void DeleteSelected()
        {
            if (Selected == null) return;
            Parts.Remove(Selected);
            Selected = Parts.Count > 0 ? Parts[Parts.Count - 1] : null;
            Refresh();
        }

        public void ClearAll()
        {
            Parts.Clear();
            Selected = null;
            Refresh();
        }

        public void NudgeSize(float factor)
        {
            if (Selected == null) return;
            Selected.SizeRel = Math.Max(0.02f, Math.Min(2f, Selected.SizeRel * factor));
            Refresh();
        }

        public void NudgeRotation(float degrees)
        {
            if (Selected == null) return;
            Selected.Rot = ((Selected.Rot + degrees) % 360f + 360f) % 360f;
            Refresh();
        }

        public Part Add(string text, float sizeRel = 0.3f)
        {
            var p = new Part { Text = text, X = 0.5f, Y = 0.5f, SizeRel = sizeRel };
            Parts.Add(p);
            Selected = p;
            Refresh();
            return p;
        }
    }
}
