using System;
using System.Collections.Generic;
using System.IO;
using CoreGraphics;
using Foundation;
using UIKit;
using Zizukuru.Core;

namespace Zizukuru.IOS
{
    /// <summary>
    /// 主界面：顶部（设置 / 字码 / 导出）、画布、部件库（搜索输入 + 10 类字符集 + 字符网格）、底部工具栏。
    /// 布局全部手写 frame，避免 Auto Layout 在中文长文案切换语言时炸约束。
    /// </summary>
    public class MainViewController : UIViewController
    {
        private static readonly UIColor Bg = UIColor.FromRGB(250, 249, 247);
        private static readonly UIColor Ink = UIColor.FromRGB(28, 28, 34);
        private static readonly UIColor Accent = UIColor.FromRGB(47, 111, 232);
        private static readonly UIColor Line = UIColor.FromRGB(233, 229, 222);

        private readonly BoardModel _model = new BoardModel();

        private CanvasView _canvas;
        private UILabel _title;
        private UILabel _status;
        private UIButton _settingsBtn, _codeBtn, _exportBtn;
        private UITextField _input;
        private UIButton _addBtn;
        private UIScrollView _catScroll, _charScroll, _toolScroll;

        private readonly List<UIButton> _catButtons = new List<UIButton>();
        private readonly List<UIButton> _charButtons = new List<UIButton>();
        private readonly List<string> _charItems = new List<string>();
        private int _catIndex = 0;

        private UIButton _toolSelect, _toolCrop, _toolFlipH, _toolFlipV, _toolColor, _toolOutline;
        private UIButton _toolUndo, _toolRedo, _toolCopy, _toolPaste, _toolDelete, _toolClear, _toolMulti, _toolImage;

        private UIImagePickerController _picker;

        public override void ViewDidLoad()
        {
            base.ViewDidLoad();
            View.BackgroundColor = Bg;

            LoadPrefs();
            BuildHeader();
            BuildCanvas();
            BuildPalette();
            BuildToolbar();

            ApplyLang();
            ReloadChars();
            _canvas.Refresh();
        }

        public override UIStatusBarStyle PreferredStatusBarStyle() => UIStatusBarStyle.DarkContent;

        // ---------------- 偏好 ----------------

        private void LoadPrefs()
        {
            var d = NSUserDefaults.StandardUserDefaults;
            string lang = d.StringForKey("lang");
            if (!string.IsNullOrEmpty(lang)) Lang.Mode = Lang.FromCode(lang);
            string font = d.StringForKey("font");
            if (!string.IsNullOrEmpty(font)) GlyphFont.Global = font;
            _model.Mode = Lang.Mode;
            _model.Outline = d.BoolForKey("outline");
        }

        private void SavePrefs()
        {
            var d = NSUserDefaults.StandardUserDefaults;
            d.SetString(Lang.Code(Lang.Mode), "lang");
            d.SetString(GlyphFont.Global ?? "", "font");
            d.SetBool(_model.Outline, "outline");
        }

        // ---------------- 顶部 ----------------

        private void BuildHeader()
        {
            _title = new UILabel
            {
                Font = UIFont.BoldSystemFontOfSize(20),
                TextColor = Ink,
                Lines = 1,
            };

            _status = new UILabel
            {
                Font = UIFont.SystemFontOfSize(10),
                TextColor = UIColor.FromRGB(146, 141, 133),
                Lines = 1,
            };

            _settingsBtn = SmallButton("设置", OpenSettings);
            _codeBtn = SmallButton("字码", ShowCodeSheet);
            _exportBtn = SmallButton("导出", ShowExport);

            View.AddSubviews(_title, _status, _settingsBtn, _codeBtn, _exportBtn);
        }

        private UIButton SmallButton(string title, Action onTap)
        {
            var b = UIButton.FromType(UIButtonType.System);
            b.SetTitle(title, UIControlState.Normal);
            b.SetTitleColor(Accent, UIControlState.Normal);
            b.TitleLabel.Font = UIFont.SystemFontOfSize(14, UIFontWeight.Medium);
            b.BackgroundColor = UIColor.White;
            b.Layer.CornerRadius = 8f;
            b.Layer.BorderWidth = 1f;
            b.Layer.BorderColor = Line.CGColor;
            b.ContentEdgeInsets = new UIEdgeInsets(6, 12, 6, 12);
            if (onTap != null) b.TouchUpInside += (s, e) => onTap();
            return b;
        }

        // ---------------- 画布 ----------------

        private void BuildCanvas()
        {
            _canvas = new CanvasView { Model = _model };
            _canvas.Edited += (s, e) => UpdateStatus();
            _model.Changed += (s, e) =>
            {
                _canvas.Refresh();
                UpdateStatus();
            };
            View.AddSubview(_canvas);
        }

        // ---------------- 部件库 ----------------

        private void BuildPalette()
        {
            _input = new UITextField
            {
                BorderStyle = UITextBorderStyle.RoundedRect,
                BackgroundColor = UIColor.White,
                Font = UIFont.SystemFontOfSize(14),
                LeftView = new UIView(new CGRect(0, 0, 8, 10)),
                LeftViewMode = UITextFieldViewMode.Always,
            };
            _input.ReturnKeyType = UIReturnKeyType.Done;
            _input.EditingDidEndOnExit += (s, e) => AddFromInput();

            _addBtn = SmallButton("添加", AddFromInput);

            _catScroll = new UIScrollView { ShowsHorizontalScrollIndicator = false, BackgroundColor = UIColor.Clear };
            _charScroll = new UIScrollView { ShowsHorizontalScrollIndicator = false, BackgroundColor = UIColor.Clear };

            View.AddSubviews(_input, _addBtn, _catScroll, _charScroll);

            for (int i = 0; i < Charsets.Order.Length; i++)
            {
                int idx = i;
                var b = ChipButton(Charsets.Order[i]);
                b.TouchUpInside += (s, e) => { _catIndex = idx; ReloadChars(); UpdateCategoryHighlight(); };
                _catButtons.Add(b);
                _catScroll.AddSubview(b);
            }
            UpdateCategoryHighlight();
        }

        private UIButton ChipButton(string title)
        {
            var b = UIButton.FromType(UIButtonType.System);
            b.SetTitle(title, UIControlState.Normal);
            b.SetTitleColor(Ink, UIControlState.Normal);
            b.TitleLabel.Font = UIFont.SystemFontOfSize(13);
            b.BackgroundColor = UIColor.White;
            b.Layer.CornerRadius = 9f;
            b.Layer.BorderWidth = 1f;
            b.Layer.BorderColor = Line.CGColor;
            return b;
        }

        private void UpdateCategoryHighlight()
        {
            for (int i = 0; i < _catButtons.Count; i++)
            {
                var b = _catButtons[i];
                bool on = i == _catIndex;
                b.BackgroundColor = on ? Accent : UIColor.White;
                b.SetTitleColor(on ? UIColor.White : Ink, UIControlState.Normal);
                b.Layer.BorderColor = (on ? Accent : Line).CGColor;
            }
        }

        private void ReloadChars()
        {
            foreach (var b in _charButtons) b.RemoveFromSuperview();
            _charButtons.Clear();
            _charItems.Clear();

            string set = Charsets.Get(Charsets.Order[_catIndex]);
            var en = System.Globalization.StringInfo.GetTextElementEnumerator(set);
            int n = 0;
            while (en.MoveNext() && n < 400)
            {
                _charItems.Add((string)en.Current);
                n++;
            }

            float x = 0;
            const float cell = 42f;
            for (int i = 0; i < _charItems.Count; i++)
            {
                var b = UIButton.FromType(UIButtonType.System);
                b.SetTitle(_charItems[i], UIControlState.Normal);
                b.SetTitleColor(Ink, UIControlState.Normal);
                b.TitleLabel.Font = UIFont.SystemFontOfSize(20);
                b.BackgroundColor = UIColor.White;
                b.Layer.CornerRadius = 8f;
                b.Layer.BorderWidth = 1f;
                b.Layer.BorderColor = Line.CGColor;
                b.Frame = new CGRect(x, 0, cell - 4, cell - 4);

                string ch = _charItems[i];
                b.TouchUpInside += (s, e) => AddParts(ch);

                _charScroll.AddSubview(b);
                _charButtons.Add(b);
                x += cell;
            }

            _charScroll.ContentSize = new CGSize(Math.Max(x, 1), cell);
            _charScroll.ContentOffset = CGPoint.Empty;
        }

        // ---------------- 工具栏 ----------------

        private void BuildToolbar()
        {
            _toolScroll = new UIScrollView { ShowsHorizontalScrollIndicator = false };
            View.AddSubview(_toolScroll);

            _toolSelect = Tool("选择", () => SetCrop(false));
            _toolCrop = Tool("裁剪", () => SetCrop(true));
            _toolFlipH = Tool("左右翻转", () => { _model.FlipH(); _canvas.Refresh(); });
            _toolFlipV = Tool("上下翻转", () => { _model.FlipV(); _canvas.Refresh(); });
            _toolColor = Tool("调色", ShowColors);
            _toolOutline = Tool("描边", () => { _model.Outline = !_model.Outline; SavePrefs(); _canvas.Refresh(); UpdateToolState(); });
            _toolUndo = Tool("撤销", () => { _model.Undo(); _canvas.Refresh(); });
            _toolRedo = Tool("重做", () => { _model.Redo(); _canvas.Refresh(); });
            _toolCopy = Tool("复制", () => { _model.CopySelected(); UpdateStatus(); });
            _toolPaste = Tool("粘贴", () => { _model.Paste(); _canvas.Refresh(); });
            _toolDelete = Tool("删除", () => { _model.DeleteSelected(); _canvas.Refresh(); });
            _toolClear = Tool("清除", ConfirmClear);
            _toolMulti = Tool("多选", () => { _canvas.MultiSelect = !_canvas.MultiSelect; UpdateToolState(); });
            _toolImage = Tool("图片", PickImage);

            var all = new[] { _toolSelect, _toolCrop, _toolFlipH, _toolFlipV, _toolColor, _toolOutline,
                              _toolUndo, _toolRedo, _toolCopy, _toolPaste, _toolDelete, _toolClear, _toolMulti, _toolImage };
            float x = 0;
            foreach (var b in all)
            {
                float bw0 = (float)b.IntrinsicContentSize.Width + 20;
                b.Frame = new CGRect(x, 0, Math.Max(58f, bw0), 36);
                _toolScroll.AddSubview(b);
                x += (float)b.Frame.Width + 8;
            }
            _toolScroll.ContentSize = new CGSize(x, 36);
            UpdateToolState();
        }

        private UIButton Tool(string title, Action onTap)
        {
            var b = UIButton.FromType(UIButtonType.System);
            b.SetTitle(title, UIControlState.Normal);
            b.SetTitleColor(Ink, UIControlState.Normal);
            b.TitleLabel.Font = UIFont.SystemFontOfSize(13);
            b.BackgroundColor = UIColor.White;
            b.Layer.CornerRadius = 9f;
            b.Layer.BorderWidth = 1f;
            b.Layer.BorderColor = Line.CGColor;
            b.TouchUpInside += (s, e) => onTap();
            return b;
        }

        private void SetCrop(bool on)
        {
            _canvas.CropMode = on;
            UpdateToolState();
            _canvas.Refresh();
        }

        private void UpdateToolState()
        {
            if (_canvas == null) return;

            Highlight(_toolSelect, !_canvas.CropMode);
            Highlight(_toolCrop, _canvas.CropMode);
            Highlight(_toolOutline, _model.Outline);
            Highlight(_toolMulti, _canvas.MultiSelect);
        }

        private static void Highlight(UIButton b, bool on)
        {
            if (b == null) return;
            b.BackgroundColor = on ? Accent : UIColor.White;
            b.SetTitleColor(on ? UIColor.White : Ink, UIControlState.Normal);
            b.Layer.BorderColor = (on ? Accent : Line).CGColor;
        }

        // ---------------- 语言 / 文案 ----------------

        public void ApplyLang()
        {
            _title.Text = Lang.T("造字器");
            _settingsBtn.SetTitle(Lang.T("设置"), UIControlState.Normal);
            _codeBtn.SetTitle(Lang.T("字码"), UIControlState.Normal);
            _exportBtn.SetTitle(Lang.T("导出"), UIControlState.Normal);
            _addBtn.SetTitle(Lang.T("添加"), UIControlState.Normal);
            _input.Placeholder = Lang.T("搜索") + " / " + Lang.T("部件");

            string[] catZh = Charsets.Order;
            for (int i = 0; i < _catButtons.Count; i++)
                _catButtons[i].SetTitle(Lang.T(catZh[i]), UIControlState.Normal);

            SetToolTitle(_toolSelect, "选择");
            SetToolTitle(_toolCrop, "裁剪");
            SetToolTitle(_toolFlipH, "左右翻转");
            SetToolTitle(_toolFlipV, "上下翻转");
            SetToolTitle(_toolColor, "调色");
            SetToolTitle(_toolOutline, "描边");
            SetToolTitle(_toolUndo, "撤销");
            SetToolTitle(_toolRedo, "重做");
            SetToolTitle(_toolCopy, "复制");
            SetToolTitle(_toolPaste, "粘贴");
            SetToolTitle(_toolDelete, "删除");
            SetToolTitle(_toolClear, "清除");
            SetToolTitle(_toolMulti, "多选");
            SetToolTitle(_toolImage, "图片");

            UpdateStatus();
            UpdateToolState();
            RelayoutToolbar();
        }

        private static void SetToolTitle(UIButton b, string zh)
        {
            if (b == null) return;
            b.SetTitle(Lang.T(zh), UIControlState.Normal);
        }

        private void RelayoutToolbar()
        {
            if (_toolScroll == null) return;
            float x = 0;
            foreach (var v in _toolScroll.Subviews)
            {
                var b = v as UIButton;
                if (b == null) continue;
                float w = (float)Math.Max(58, (float)b.IntrinsicContentSize.Width + 20);
                b.Frame = new CGRect(x, 0, w, 36);
                x += w + 8;
            }
            _toolScroll.ContentSize = new CGSize(x, 36);
        }

        private void UpdateStatus()
        {
            if (_status == null) return;
            string s = Lang.T("部件") + " " + _model.Parts.Count;
            if (_model.Sel.Count > 0) s += " · " + Lang.T("已选") + " " + _model.Sel.Count;
            _status.Text = s;
            Highlight(_toolUndo, _model.CanUndo);
            Highlight(_toolRedo, _model.CanRedo);
        }

        // ---------------- 添加部件 ----------------

        private void AddFromInput()
        {
            string t = (_input.Text ?? "").Trim();
            if (t.Length == 0) return;
            AddParts(t);
            _input.Text = "";
            _input.ResignFirstResponder();
        }

        private void AddParts(string text)
        {
            if (string.IsNullOrEmpty(text)) return;
            // 输入多个字时按行排布，单个字放画布中心
            var info = new System.Globalization.StringInfo(text);
            int n = 0;
            var en = System.Globalization.StringInfo.GetTextElementEnumerator(text);
            while (en.MoveNext()) n++;

            if (n <= 1) _model.Add(text, 0.5f, 0.5f, 0.3f);
            else _model.AddRow(text, 0.22f, 0.5f);

            _canvas.Refresh();
        }

        private void ConfirmClear()
        {
            var alert = UIAlertController.Create(Lang.T("清除"), Lang.T("清除") + "?", UIAlertControllerStyle.Alert);
            alert.AddAction(UIAlertAction.Create(Lang.T("取消"), UIAlertActionStyle.Cancel, null));
            alert.AddAction(UIAlertAction.Create(Lang.T("确定"), UIAlertActionStyle.Destructive, a =>
            {
                _model.ClearAll();
                _canvas.Refresh();
            }));
            PresentViewController(alert, true, null);
        }

        // ---------------- 调色 ----------------

        private void ShowColors()
        {
            var sheet = new ColorSheetViewController(_model.Ink, ink =>
            {
                if (_model.Sel.Count > 0) _model.SetInk(ink);
                _canvas.Refresh();
            });
            sheet.ModalPresentationStyle = UIModalPresentationStyle.PageSheet;
            PresentViewController(sheet, true, null);
        }

        // ---------------- 字码 ----------------

        private void ShowCodeSheet()
        {
            var sheet = new CodeSheetViewController(_model.BuildCode());
            sheet.OnImport = raw =>
            {
                int n = _model.ImportCode(raw);
                _canvas.Refresh();
                if (n == 0) Toast("ZK1~ 解析失败");
            };
            var nav = new UINavigationController(sheet);
            PresentViewController(nav, true, null);
        }

        // ---------------- 导出 ----------------

        private void ShowExport()
        {
            if (_model.Parts.Count == 0) { Toast(Lang.T("无部件")); return; }

            var menu = UIAlertController.Create(Lang.T("导出"), null, UIAlertControllerStyle.ActionSheet);
            menu.AddAction(UIAlertAction.Create(Lang.T("保存") + " PNG → " + Lang.T("相册"), UIAlertActionStyle.Default, a => ExportPng(false)));
            menu.AddAction(UIAlertAction.Create(Lang.T("导出") + " 透明 PNG", UIAlertActionStyle.Default, a => ExportPng(true)));
            menu.AddAction(UIAlertAction.Create(Lang.T("分享"), UIAlertActionStyle.Default, a => SharePng()));
            menu.AddAction(UIAlertAction.Create(Lang.T("取消"), UIAlertActionStyle.Cancel, null));
            if (menu.PopoverPresentationController != null)
                menu.PopoverPresentationController.SourceView = _exportBtn;
            PresentViewController(menu, true, null);
        }

        private UIImage RenderImage(bool transparent)
        {
            var bytes = _model.RenderPng(1024, transparent);
            using var data = NSData.FromArray(bytes);
            return UIImage.LoadFromData(data);
        }

        private void ExportPng(bool transparent)
        {
            var img = RenderImage(transparent);
            if (img == null) { Toast(Lang.T("无部件")); return; }
            img.SaveToPhotosAlbum((image, error) =>
            {
                BeginInvokeOnMainThread(() =>
                {
                    if (error == null) Toast(Lang.T("已存到相册"));
                    else Toast(error.LocalizedDescription);
                });
            });
        }

        private void SharePng()
        {
            var img = RenderImage(true);
            if (img == null) return;
            var act = new UIActivityViewController(new NSObject[] { img }, null);
            if (act.PopoverPresentationController != null)
                act.PopoverPresentationController.SourceView = _exportBtn;
            PresentViewController(act, true, null);
        }

        // ---------------- 图片部件 ----------------

        private void PickImage()
        {
            if (!UIImagePickerController.IsSourceTypeAvailable(UIImagePickerControllerSourceType.PhotoLibrary))
            {
                Toast("PhotoLibrary unavailable");
                return;
            }
            _picker = new UIImagePickerController
            {
                SourceType = UIImagePickerControllerSourceType.PhotoLibrary,
            };
            _picker.FinishedPickingMedia += OnPickedImage;
            _picker.Canceled += (s, e) => _picker.DismissViewController(true, null);
            PresentViewController(_picker, true, null);
        }

        private void OnPickedImage(object sender, UIImagePickerMediaPickedEventArgs e)
        {
            var img = e.Info[UIImagePickerController.OriginalImage] as UIImage;
            _picker.DismissViewController(true, null);
            if (img == null) return;

            string dir = Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments);
            string path = Path.Combine(dir, "img_" + DateTime.Now.Ticks + ".png");
            using (var data = img.AsPNG()) data.Save(path, true);

            _model.AddImage(path, 0.4f);
            _canvas.Refresh();
        }

        // ---------------- 设置 ----------------

        private void OpenSettings()
        {
            var vc = new SettingsViewController(_model, () =>
            {
                ApplyLang();
                _canvas.Refresh();
            });
            var nav = new UINavigationController(vc);
            PresentViewController(nav, true, null);
        }

        private void Toast(string text)
        {
            var alert = UIAlertController.Create(null, text, UIAlertControllerStyle.Alert);
            alert.AddAction(UIAlertAction.Create(Lang.T("确定"), UIAlertActionStyle.Default, null));
            PresentViewController(alert, true, null);
        }

        // ---------------- 布局 ----------------

        public override void ViewDidLayoutSubviews()
        {
            base.ViewDidLayoutSubviews();

            var b = View.Bounds;
            nfloat top = View.SafeAreaInsets.Top;
            nfloat bottom = View.SafeAreaInsets.Bottom;

            const float headerH = 46f;
            const float inputH = 38f;
            const float catH = 34f;
            const float charH = 46f;
            const float toolH = 44f;

            nfloat y = top + 6;

            float bw = 68f;
            _settingsBtn.Frame = new CGRect((float)b.Width - bw * 3 - 12 - 24, y, bw, 32);
            _codeBtn.Frame = new CGRect((float)b.Width - bw * 2 - 8 - 16, y, bw, 32);
            _exportBtn.Frame = new CGRect((float)b.Width - bw - 12, y, bw, 32);

            _title.Frame = new CGRect(16, y - 2, _settingsBtn.Frame.X - 24, 24);
            _status.Frame = new CGRect(16, y + 20, _settingsBtn.Frame.X - 24, 14);

            y += 40;

            nfloat paletteTop = b.Height - bottom - toolH - 10 - charH - catH - inputH - 10;

            _canvas.Frame = new CGRect(0, y, b.Width, paletteTop - y - 8);

            nfloat py = paletteTop;
            _input.Frame = new CGRect(12, py, b.Width - 12 - 80, inputH);
            _addBtn.Frame = new CGRect(b.Width - 74, py, 62, inputH);
            py += inputH + 6;

            _catScroll.Frame = new CGRect(0, py, b.Width, catH);
            float cx = 12;
            foreach (var chip in _catButtons)
            {
                float w = (float)chip.IntrinsicContentSize.Width + 22;
                chip.Frame = new CGRect(cx, 0, w, catH - 2);
                cx += w + 6;
            }
            _catScroll.ContentSize = new CGSize(cx, catH);

            py += catH + 6;
            _charScroll.Frame = new CGRect(0, py, b.Width, charH);

            _toolScroll.Frame = new CGRect(12, b.Height - bottom - toolH + 2, b.Width - 24, toolH - 4);
            RelayoutToolbar();
            _canvas.Refresh();
        }
    }

    /// <summary>字码查看 / 复制 / 导入。</summary>
    public class CodeSheetViewController : UIViewController
    {
        private readonly string _code;
        public Action<string> OnImport;

        private UITextView _text;
        private UIButton _copy, _import;

        public CodeSheetViewController(string code)
        {
            _code = code ?? "";
        }

        public override void ViewDidLoad()
        {
            base.ViewDidLoad();
            View.BackgroundColor = UIColor.FromRGB(250, 249, 247);
            Title = Lang.T("字码");

            _text = new UITextView
            {
                BackgroundColor = UIColor.White,
                Font = UIFont.FromName("Menlo", 11) ?? UIFont.SystemFontOfSize(11),
                Text = string.IsNullOrEmpty(_code) ? Lang.T("无部件") : _code,
                Editable = true,
                TextContainerInset = new UIEdgeInsets(10, 10, 10, 10),
            };
            _text.Layer.CornerRadius = 10f;
            _text.Layer.BorderWidth = 1f;
            _text.Layer.BorderColor = UIColor.FromRGB(233, 229, 222).CGColor;
            View.AddSubview(_text);

            _copy = ActionButton(Lang.T("复制") + " " + Lang.T("字码"), UIColor.FromRGB(47, 111, 232));
            _copy.TouchUpInside += (s, e) =>
            {
                UIPasteboard.General.String = _text.Text ?? "";
                Close();
            };
            View.AddSubview(_copy);

            _import = ActionButton(Lang.T("导入"), UIColor.FromRGB(28, 28, 34));
            _import.TouchUpInside += (s, e) =>
            {
                var cb = OnImport;
                string raw = _text.Text;
                Close();
                if (cb != null) cb(raw);
            };
            View.AddSubview(_import);

            NavigationItem.RightBarButtonItem = new UIBarButtonItem(Lang.T("取消"), UIBarButtonItemStyle.Plain, (s, e) => Close());
        }

        public override void ViewDidLayoutSubviews()
        {
            base.ViewDidLayoutSubviews();
            nfloat top = View.SafeAreaInsets.Top + 8;
            nfloat w = View.Bounds.Width;
            nfloat h = View.Bounds.Height - View.SafeAreaInsets.Bottom;
            _text.Frame = new CGRect(16, top, w - 32, Math.Max(120, h - top - 130));
            _copy.Frame = new CGRect(16, _text.Frame.Bottom + 12, w - 32, 44);
            _import.Frame = new CGRect(16, _copy.Frame.Bottom + 8, w - 32, 44);
        }

        private static UIButton ActionButton(string title, UIColor bg)
        {
            var b = UIButton.FromType(UIButtonType.System);
            b.SetTitle(title, UIControlState.Normal);
            b.SetTitleColor(UIColor.White, UIControlState.Normal);
            b.BackgroundColor = bg;
            b.Layer.CornerRadius = 10f;
            b.TitleLabel.Font = UIFont.SystemFontOfSize(15, UIFontWeight.Medium);
            return b;
        }

        private void Close() => DismissViewController(true, null);
    }
}
