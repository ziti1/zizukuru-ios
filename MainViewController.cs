using System;
using System.Collections.Generic;
using System.IO;
using CoreGraphics;
using Foundation;
using UIKit;
using Zizukuru.Core;

namespace Zizukuru.IOS
{
    public class MainViewController : UIViewController
    {
        private readonly UIColor _bg = UIColor.FromRGB(250, 249, 247);
        private readonly UIColor _ink = UIColor.FromRGB(28, 28, 34);
        private readonly UIColor _accent = UIColor.FromRGB(47, 111, 232);

        private CanvasView _canvas;
        private UIScrollView _catScroll;
        private UIScrollView _charScroll;
        private UILabel _codeLabel;
        private UILabel _hintLabel;

        private readonly List<UIButton> _catButtons = new List<UIButton>();
        private string _cat = Charsets.Order[0];
        private nfloat _lastLayoutWidth = -1;

        public override void ViewDidLoad()
        {
            base.ViewDidLoad();
            View.BackgroundColor = _bg;

            BuildHeader();
            BuildCanvas();
            BuildCategoryBar();
            BuildCharGrid();
            BuildCodeBar();
            BuildToolbar();

            _canvas.Changed += (s, e) => UpdateCodeLabel();
            UpdateCodeLabel();
            ReloadChars();
        }

        public override void ViewDidLayoutSubviews()
        {
            base.ViewDidLayoutSubviews();
            if (Math.Abs((double)_charScroll.Bounds.Width - (double)_lastLayoutWidth) > 0.5)
            {
                _lastLayoutWidth = _charScroll.Bounds.Width;
                ReloadChars();
            }
        }

        // ---------- 顶部 ----------

        private void BuildHeader()
        {
            var title = new UILabel
            {
                TranslatesAutoresizingMaskIntoConstraints = false,
                Text = "造字器",
                Font = UIFont.BoldSystemFontOfSize(20),
                TextColor = _ink,
            };

            var sub = new UILabel
            {
                TranslatesAutoresizingMaskIntoConstraints = false,
                Text = "iOS · 2.4.3",
                Font = UIFont.SystemFontOfSize(11),
                TextColor = UIColor.FromRGB(146, 141, 133),
            };

            var codeBtn = SmallButton("字码", ShowCodeSheet);
            var exportBtn = SmallButton("导出", ExportPng);

            View.AddSubviews(title, sub, codeBtn, exportBtn);

            var g = View.SafeAreaLayoutGuide;
            NSLayoutConstraint.ActivateConstraints(new[]
            {
                title.TopAnchor.ConstraintEqualTo(g.TopAnchor, 6f),
                title.LeadingAnchor.ConstraintEqualTo(g.LeadingAnchor, 16f),

                sub.LeadingAnchor.ConstraintEqualTo(title.TrailingAnchor, 8f),
                sub.BottomAnchor.ConstraintEqualTo(title.BottomAnchor, -2f),

                exportBtn.TrailingAnchor.ConstraintEqualTo(g.TrailingAnchor, -16f),
                exportBtn.CenterYAnchor.ConstraintEqualTo(title.CenterYAnchor),
                exportBtn.HeightAnchor.ConstraintEqualTo(30f),
                exportBtn.WidthAnchor.ConstraintEqualTo(60f),

                codeBtn.TrailingAnchor.ConstraintEqualTo(exportBtn.LeadingAnchor, -8f),
                codeBtn.CenterYAnchor.ConstraintEqualTo(title.CenterYAnchor),
                codeBtn.HeightAnchor.ConstraintEqualTo(30f),
                codeBtn.WidthAnchor.ConstraintEqualTo(60f),
            });
        }

        // ---------- 画布 ----------

        private void BuildCanvas()
        {
            _canvas = new CanvasView { TranslatesAutoresizingMaskIntoConstraints = false };
            View.AddSubview(_canvas);

            var g = View.SafeAreaLayoutGuide;
            NSLayoutConstraint.ActivateConstraints(new[]
            {
                _canvas.TopAnchor.ConstraintEqualTo(g.TopAnchor, 44f),
                _canvas.LeadingAnchor.ConstraintEqualTo(g.LeadingAnchor),
                _canvas.TrailingAnchor.ConstraintEqualTo(g.TrailingAnchor),
                _canvas.HeightAnchor.ConstraintEqualTo(_canvas.WidthAnchor),
            });
        }

        // ---------- 字符集分类 ----------

        private void BuildCategoryBar()
        {
            _catScroll = new UIScrollView
            {
                TranslatesAutoresizingMaskIntoConstraints = false,
                ShowsHorizontalScrollIndicator = false,
            };
            View.AddSubview(_catScroll);

            var stack = new UIStackView
            {
                TranslatesAutoresizingMaskIntoConstraints = false,
                Axis = UILayoutConstraintAxis.Horizontal,
                Spacing = 6,
                Alignment = UIStackViewAlignment.Center,
            };
            _catScroll.AddSubview(stack);

            foreach (var name in Charsets.Order)
            {
                var chip = Chip(name);
                chip.TouchUpInside += (s, e) =>
                {
                    _cat = ((UIButton)s).Title(UIControlState.Normal);
                    ReloadChars();
                    UpdateCategoryHighlight();
                };
                _catButtons.Add(chip);
                stack.AddArrangedSubview(chip);
            }

            NSLayoutConstraint.ActivateConstraints(new[]
            {
                _catScroll.TopAnchor.ConstraintEqualTo(_canvas.BottomAnchor, 8f),
                _catScroll.LeadingAnchor.ConstraintEqualTo(View.LeadingAnchor, 12f),
                _catScroll.TrailingAnchor.ConstraintEqualTo(View.TrailingAnchor, -12f),
                _catScroll.HeightAnchor.ConstraintEqualTo(30f),

                stack.TopAnchor.ConstraintEqualTo(_catScroll.FrameLayoutGuide.TopAnchor),
                stack.BottomAnchor.ConstraintEqualTo(_catScroll.FrameLayoutGuide.BottomAnchor),
                stack.LeadingAnchor.ConstraintEqualTo(_catScroll.ContentLayoutGuide.LeadingAnchor),
                stack.TrailingAnchor.ConstraintEqualTo(_catScroll.ContentLayoutGuide.TrailingAnchor),
            });

            UpdateCategoryHighlight();
        }

        private void UpdateCategoryHighlight()
        {
            for (int i = 0; i < _catButtons.Count; i++)
            {
                bool on = i < Charsets.Order.Length && Charsets.Order[i] == _cat;
                _catButtons[i].BackgroundColor = on ? _accent : UIColor.FromRGB(240, 238, 234);
                _catButtons[i].SetTitleColor(on ? UIColor.White : UIColor.FromRGB(72, 69, 64), UIControlState.Normal);
            }
        }

        // ---------- 字符格 ----------

        private void BuildCharGrid()
        {
            _charScroll = new UIScrollView
            {
                TranslatesAutoresizingMaskIntoConstraints = false,
                ShowsVerticalScrollIndicator = true,
            };
            View.AddSubview(_charScroll);

            NSLayoutConstraint.ActivateConstraints(new[]
            {
                _charScroll.TopAnchor.ConstraintEqualTo(_catScroll.BottomAnchor, 6f),
                _charScroll.LeadingAnchor.ConstraintEqualTo(View.LeadingAnchor, 12f),
                _charScroll.TrailingAnchor.ConstraintEqualTo(View.TrailingAnchor, -12f),
                _charScroll.HeightAnchor.ConstraintEqualTo(92f),
            });
        }

        private void ReloadChars()
        {
            if (_charScroll == null) return;

            foreach (var v in _charScroll.Subviews) v.RemoveFromSuperview();

            string chars = Charsets.Get(_cat);
            nfloat width = _charScroll.Bounds.Width;
            if (width <= 0) width = UIScreen.MainScreen.Bounds.Width - 24;

            const int cell = 40;
            const int gap = 4;
            int cols = Math.Max(4, (int)(((double)width + gap) / (cell + gap)));
            int rows = (chars.Length + cols - 1) / cols;

            for (int i = 0; i < chars.Length; i++)
            {
                int r = i / cols, c = i % cols;
                var b = new UIButton(UIButtonType.System)
                {
                    Frame = new CGRect(c * (cell + gap), r * (cell + gap), cell, cell),
                    BackgroundColor = UIColor.White,
                };
                b.TitleLabel.Font = UIFont.SystemFontOfSize(22);
                b.SetTitle(chars[i].ToString(), UIControlState.Normal);
                b.SetTitleColor(_ink, UIControlState.Normal);
                b.Layer.CornerRadius = 8;
                b.Layer.BorderWidth = 1;
                b.Layer.BorderColor = UIColor.FromRGB(232, 228, 222).CGColor;

                string ch = chars[i].ToString();
                b.TouchUpInside += (s, e) => _canvas.Add(ch);

                _charScroll.AddSubview(b);
            }

            _charScroll.ContentSize = new CGSize(width, rows * (cell + gap));
        }

        // ---------- 字码条 ----------

        private void BuildCodeBar()
        {
            _codeLabel = new UILabel
            {
                TranslatesAutoresizingMaskIntoConstraints = false,
                Font = UIFont.FromName("Menlo", 11) ?? UIFont.SystemFontOfSize(11),
                TextColor = UIColor.FromRGB(120, 116, 110),
                LineBreakMode = UILineBreakMode.TailTruncation,
                Lines = 1,
            };
            _hintLabel = new UILabel
            {
                TranslatesAutoresizingMaskIntoConstraints = false,
                Font = UIFont.SystemFontOfSize(11),
                TextColor = UIColor.FromRGB(158, 152, 144),
                Text = "点字符落到画布 · 拖动移动 · 双指缩放/旋转",
            };

            View.AddSubviews(_codeLabel, _hintLabel);

            NSLayoutConstraint.ActivateConstraints(new[]
            {
                _codeLabel.TopAnchor.ConstraintEqualTo(_charScroll.BottomAnchor, 6f),
                _codeLabel.LeadingAnchor.ConstraintEqualTo(View.LeadingAnchor, 14f),
                _codeLabel.TrailingAnchor.ConstraintEqualTo(View.TrailingAnchor, -14f),

                _hintLabel.TopAnchor.ConstraintEqualTo(_codeLabel.BottomAnchor, 2f),
                _hintLabel.LeadingAnchor.ConstraintEqualTo(View.LeadingAnchor, 14f),
                _hintLabel.TrailingAnchor.ConstraintEqualTo(View.TrailingAnchor, -14f),
            });
        }

        private void UpdateCodeLabel()
        {
            if (_canvas.Parts.Count == 0)
            {
                _codeLabel.Text = "字码：（空）";
                return;
            }
            string code = ZCode.Build(_canvas.Parts, _canvas.Ink);
            _codeLabel.Text = code.Length > 120 ? code.Substring(0, 120) + "…" : code;
        }

        // ---------- 底部工具 ----------

        private void BuildToolbar()
        {
            var stack = new UIStackView
            {
                TranslatesAutoresizingMaskIntoConstraints = false,
                Axis = UILayoutConstraintAxis.Horizontal,
                Distribution = UIStackViewDistribution.FillEqually,
                Spacing = 6,
            };

            stack.AddArrangedSubview(ToolButton("小", () => _canvas.NudgeSize(0.9f)));
            stack.AddArrangedSubview(ToolButton("大", () => _canvas.NudgeSize(1.1f)));
            stack.AddArrangedSubview(ToolButton("左转", () => _canvas.NudgeRotation(-15f)));
            stack.AddArrangedSubview(ToolButton("右转", () => _canvas.NudgeRotation(15f)));
            stack.AddArrangedSubview(ToolButton("删除", () => _canvas.DeleteSelected()));
            stack.AddArrangedSubview(ToolButton("清空", ConfirmClear));

            View.AddSubview(stack);

            var g = View.SafeAreaLayoutGuide;
            NSLayoutConstraint.ActivateConstraints(new[]
            {
                stack.TopAnchor.ConstraintEqualTo(_hintLabel.BottomAnchor, 8f),
                stack.LeadingAnchor.ConstraintEqualTo(g.LeadingAnchor, 12f),
                stack.TrailingAnchor.ConstraintEqualTo(g.TrailingAnchor, -12f),
                stack.HeightAnchor.ConstraintEqualTo(42f),
                stack.BottomAnchor.ConstraintLessThanOrEqualTo(g.BottomAnchor, -6f),
            });
        }

        private void ConfirmClear()
        {
            if (_canvas.Parts.Count == 0) return;
            var alert = UIAlertController.Create("清空画布", "这会移除全部部件，字码也会一起清掉。", UIAlertControllerStyle.Alert);
            alert.AddAction(UIAlertAction.Create("取消", UIAlertActionStyle.Cancel, null));
            alert.AddAction(UIAlertAction.Create("清空", UIAlertActionStyle.Destructive, _ => _canvas.ClearAll()));
            PresentViewController(alert, true, null);
        }

        // ---------- 字码面板 ----------

        private void ShowCodeSheet()
        {
            string code = ZCode.Build(_canvas.Parts, _canvas.Ink);
            var sheet = new CodeSheetViewController(code);
            sheet.OnImport = text =>
            {
                var parts = ZCode.Parse(text);
                if (parts.Count == 0)
                {
                    Alert("没有识别到字码", "字码要以 ZK1~ 开头，格式与桌面端一致。");
                    return;
                }
                ZCode.Fit(parts);
                _canvas.Parts.Clear();
                _canvas.Parts.AddRange(parts);
                _canvas.Selected = parts.Count > 0 ? parts[parts.Count - 1] : null;
                _canvas.Refresh();
            };
            PresentViewController(sheet, true, null);
        }

        // ---------- 导出 ----------

        private void ExportPng()
        {
            if (_canvas.Parts.Count == 0)
            {
                Alert("画布是空的", "先点几个字符上去再导出。");
                return;
            }

            byte[] png = BoardRenderer.RenderPng(_canvas.Parts, 1024, _canvas.Ink, transparent: true);
            string path = Path.Combine(Path.GetTempPath(), $"zizukuru-{DateTime.Now:yyyyMMdd-HHmmss}.png");
            File.WriteAllBytes(path, png);

            var url = NSUrl.FromFilename(path);
            var share = new UIActivityViewController(new NSObject[] { url }, null);

            if (share.PopoverPresentationController != null)
            {
                share.PopoverPresentationController.SourceView = View;
                share.PopoverPresentationController.SourceRect = new CGRect(View.Bounds.GetMidX(), View.Bounds.GetMidY(), 1, 1);
            }
            PresentViewController(share, true, null);
        }

        // ---------- 小工具 ----------

        private UIButton SmallButton(string title, Action onTap)
        {
            var b = new UIButton(UIButtonType.System) { TranslatesAutoresizingMaskIntoConstraints = false };
            b.SetTitle(title, UIControlState.Normal);
            b.SetTitleColor(UIColor.White, UIControlState.Normal);
            b.BackgroundColor = _accent;
            b.Layer.CornerRadius = 8;
            b.TitleLabel.Font = UIFont.SystemFontOfSize(13);
            b.TouchUpInside += (s, e) => onTap();
            return b;
        }

        private UIButton Chip(string title)
        {
            var b = new UIButton(UIButtonType.System);
            b.SetTitle(title, UIControlState.Normal);
            b.TitleLabel.Font = UIFont.SystemFontOfSize(13);
            b.SetTitleColor(UIColor.FromRGB(72, 69, 64), UIControlState.Normal);
            b.BackgroundColor = UIColor.FromRGB(240, 238, 234);
            b.Layer.CornerRadius = 8;
            b.WidthAnchor.ConstraintEqualTo(58f).Active = true;
            return b;
        }

        private UIButton ToolButton(string title, Action onTap)
        {
            var b = new UIButton(UIButtonType.System);
            b.SetTitle(title, UIControlState.Normal);
            b.TitleLabel.Font = UIFont.SystemFontOfSize(14);
            b.SetTitleColor(_ink, UIControlState.Normal);
            b.BackgroundColor = UIColor.FromRGB(240, 238, 234);
            b.Layer.CornerRadius = 10;
            b.TouchUpInside += (s, e) => onTap();
            return b;
        }

        private void Alert(string title, string message)
        {
            var alert = UIAlertController.Create(title, message, UIAlertControllerStyle.Alert);
            alert.AddAction(UIAlertAction.Create("好", UIAlertActionStyle.Default, null));
            PresentViewController(alert, true, null);
        }
    }

    /// <summary>字码查看 / 复制 / 导入面板。</summary>
    public class CodeSheetViewController : UIViewController
    {
        private readonly string _code;
        private UITextView _text;

        public Action<string> OnImport;

        public CodeSheetViewController(string code)
        {
            _code = code ?? "";
            ModalPresentationStyle = UIModalPresentationStyle.PageSheet;
        }

        public override void ViewDidLoad()
        {
            base.ViewDidLoad();
            View.BackgroundColor = UIColor.White;

            var title = new UILabel
            {
                TranslatesAutoresizingMaskIntoConstraints = false,
                Text = "字码（ZK1~）",
                Font = UIFont.BoldSystemFontOfSize(17),
            };

            _text = new UITextView
            {
                TranslatesAutoresizingMaskIntoConstraints = false,
                Font = UIFont.FromName("Menlo", 12) ?? UIFont.SystemFontOfSize(12),
                Text = _code,
                BackgroundColor = UIColor.FromRGB(247, 246, 243),
                Layer = { CornerRadius = 8 },
            };

            var copy = MakeButton("复制", (s, e) =>
            {
                UIPasteboard.General.String = _text.Text;
                Dismiss();
            });

            var import = MakeButton("导入到画布", (s, e) =>
            {
                var text = _text.Text;
                Dismiss();
                OnImport?.Invoke(text);
            });

            var close = MakeButton("关闭", (s, e) => Dismiss());

            View.AddSubviews(title, _text, copy, import, close);

            var g = View.SafeAreaLayoutGuide;
            NSLayoutConstraint.ActivateConstraints(new[]
            {
                title.TopAnchor.ConstraintEqualTo(g.TopAnchor, 16f),
                title.LeadingAnchor.ConstraintEqualTo(g.LeadingAnchor, 18f),

                _text.TopAnchor.ConstraintEqualTo(title.BottomAnchor, 10f),
                _text.LeadingAnchor.ConstraintEqualTo(g.LeadingAnchor, 16f),
                _text.TrailingAnchor.ConstraintEqualTo(g.TrailingAnchor, -16f),
                _text.BottomAnchor.ConstraintEqualTo(copy.TopAnchor, -12f),

                copy.LeadingAnchor.ConstraintEqualTo(g.LeadingAnchor, 16f),
                copy.HeightAnchor.ConstraintEqualTo(42f),
                copy.BottomAnchor.ConstraintEqualTo(g.BottomAnchor, -16f),

                import.LeadingAnchor.ConstraintEqualTo(copy.TrailingAnchor, 10f),
                import.TrailingAnchor.ConstraintEqualTo(close.LeadingAnchor, -10f),
                import.HeightAnchor.ConstraintEqualTo(42f),
                import.BottomAnchor.ConstraintEqualTo(copy.BottomAnchor),
                import.WidthAnchor.ConstraintEqualTo(copy.WidthAnchor),

                close.TrailingAnchor.ConstraintEqualTo(g.TrailingAnchor, -16f),
                close.HeightAnchor.ConstraintEqualTo(42f),
                close.BottomAnchor.ConstraintEqualTo(copy.BottomAnchor),
                close.WidthAnchor.ConstraintEqualTo(copy.WidthAnchor),
            });
        }

        private UIButton MakeButton(string title, EventHandler onTap)
        {
            var b = new UIButton(UIButtonType.System) { TranslatesAutoresizingMaskIntoConstraints = false };
            b.SetTitle(title, UIControlState.Normal);
            b.BackgroundColor = UIColor.FromRGB(240, 238, 234);
            b.Layer.CornerRadius = 10;
            b.SetTitleColor(UIColor.FromRGB(28, 28, 34), UIControlState.Normal);
            b.TitleLabel.Font = UIFont.SystemFontOfSize(15);
            b.TouchUpInside += onTap;
            return b;
        }

        private void Dismiss() => DismissViewController(true, null);
    }
}
