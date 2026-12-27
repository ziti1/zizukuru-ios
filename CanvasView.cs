using System;
using System.Collections.Generic;
using CoreGraphics;
using SkiaSharp;
using SkiaSharp.Views.iOS;
using UIKit;
using Zizukuru.Core;

namespace Zizukuru.IOS
{
    /// <summary>画布：负责渲染、点选、拖动、双指缩放与旋转。</summary>
    public class CanvasView : SKCanvasView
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

        public CanvasView()
        {
            BackgroundColor = UIColor.White;
            SetupGestures();
            PaintSurface += OnPaint;
        }

        public float Side => Math.Max(60f, (float)Math.Min((double)Bounds.Width, (double)Bounds.Height) - PadPoints * 2f);

        public CGPoint Origin => new CGPoint(((double)Bounds.Width - Side) / 2.0, ((double)Bounds.Height - Side) / 2.0);

        private void OnPaint(object sender, SKPaintSurfaceEventArgs e)
        {
            var canvas = e.Surface.Canvas;
            canvas.Clear(SKColors.White);
            var org = Origin;
            BoardRenderer.DrawBoard(canvas, Parts, Side, (float)org.X, (float)org.Y, Ink, Selected);
        }

        public void Refresh()
        {
            SetNeedsDisplay();
            Changed?.Invoke(this, EventArgs.Empty);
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
