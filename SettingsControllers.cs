using System;
using System.Collections.Generic;
using System.IO;
using CoreGraphics;
using Foundation;
using UIKit;
using Zizukuru.Core;

namespace Zizukuru.IOS
{
    /// <summary>设置首页：字体 / 语言 两个入口（和 2.4.3 设置页一致）。</summary>
    public class SettingsViewController : UIViewController
    {
        private readonly BoardModel _model;
        private readonly Action _onChanged;
        private UITableView _table;

        public SettingsViewController(BoardModel model, Action onChanged)
        {
            _model = model;
            _onChanged = onChanged;
        }

        public override void ViewDidLoad()
        {
            base.ViewDidLoad();
            Title = Lang.T("设置");
            View.BackgroundColor = UIColor.FromRGB(250, 249, 247);

            _table = new UITableView(CGRect.Empty, UITableViewStyle.InsetGrouped)
            {
                BackgroundColor = UIColor.FromRGB(250, 249, 247),
                Source = new Source(this),
                RowHeight = 56,
            };
            View.AddSubview(_table);

            NavigationItem.RightBarButtonItem = new UIBarButtonItem(Lang.T("确定"), UIBarButtonItemStyle.Done, (s, e) =>
            {
                DismissViewController(true, null);
            });
        }

        public override void ViewDidLayoutSubviews()
        {
            base.ViewDidLayoutSubviews();
            _table.Frame = View.Bounds;
        }

        private void OpenFont()
        {
            var vc = new FontListViewController(_model, () =>
            {
                _table.ReloadData();
                if (_onChanged != null) _onChanged();
            });
            NavigationController.PushViewController(vc, true);
        }

        private void OpenLang()
        {
            var vc = new LangListViewController(() =>
            {
                _table.ReloadData();
                if (_onChanged != null) _onChanged();
            });
            NavigationController.PushViewController(vc, true);
        }

        private class Source : UITableViewSource
        {
            private readonly SettingsViewController _vc;
            public Source(SettingsViewController vc) { _vc = vc; }

            public override nint RowsInSection(UITableView tableview, nint section) => 2;

            public override string TitleForHeader(UITableView tableView, nint section) => Lang.T("设置");

            public override UITableViewCell GetCell(UITableView tableView, NSIndexPath indexPath)
            {
                var cell = tableView.DequeueReusableCell("set") ?? new UITableViewCell(UITableViewCellStyle.Value1, "set");
                cell.BackgroundColor = UIColor.White;
                cell.Accessory = UITableViewCellAccessory.DisclosureIndicator;

                string font = GlyphFont.Global ?? "";
                if (font.StartsWith("file:")) font = Path.GetFileNameWithoutExtension(font.Substring(5));
                if (string.IsNullOrEmpty(font)) font = Lang.T("默认");

                if (indexPath.Row == 0)
                {
                    cell.TextLabel.Text = Lang.T("字体");
                    cell.DetailTextLabel.Text = font;
                }
                else
                {
                    cell.TextLabel.Text = Lang.T("语言");
                    cell.DetailTextLabel.Text = Lang.Label(Lang.Mode);
                }
                cell.TextLabel.Font = UIFont.SystemFontOfSize(15);
                cell.DetailTextLabel.Font = UIFont.SystemFontOfSize(13);
                cell.DetailTextLabel.TextColor = UIColor.FromRGB(146, 141, 133);
                return cell;
            }

            public override void RowSelected(UITableView tableView, NSIndexPath indexPath)
            {
                tableView.DeselectRow(indexPath, true);
                if (indexPath.Row == 0) _vc.OpenFont();
                else _vc.OpenLang();
            }
        }
    }

    /// <summary>字体列表：默认 + 系统字体族 + 导入字体文件；选中后作用于选中部件，没有选中就作用于全局。</summary>
    public class FontListViewController : UIViewController
    {
        private readonly BoardModel _model;
        private readonly Action _onChanged;
        private UITableView _table;
        private readonly List<string> _families = new List<string>();
        private string _imported;

        public FontListViewController(BoardModel model, Action onChanged)
        {
            _model = model;
            _onChanged = onChanged;
        }

        public override void ViewDidLoad()
        {
            base.ViewDidLoad();
            Title = Lang.T("字体");
            View.BackgroundColor = UIColor.FromRGB(250, 249, 247);

            _families.AddRange(UIFont.FamilyNames);
            _families.Sort(StringComparer.OrdinalIgnoreCase);

            _table = new UITableView(CGRect.Empty, UITableViewStyle.InsetGrouped)
            {
                BackgroundColor = UIColor.FromRGB(250, 249, 247),
                Source = new Source(this),
                RowHeight = 46,
            };
            View.AddSubview(_table);

            NavigationItem.RightBarButtonItem = new UIBarButtonItem(Lang.T("导入"), UIBarButtonItemStyle.Plain, (s, e) => ImportFont());
        }

        public override void ViewDidLayoutSubviews()
        {
            base.ViewDidLayoutSubviews();
            _table.Frame = View.Bounds;
        }

        private void Apply(string family)
        {
            GlyphFont.Global = family ?? "";
            GlyphFont.ClearCache();
            if (_model.Sel.Count > 0) _model.SetFont(GlyphFont.Global);
            NSUserDefaults.StandardUserDefaults.SetString(GlyphFont.Global ?? "", "font");
            if (_onChanged != null) _onChanged();
            NavigationController.PopViewController(true);
        }

        private void ImportFont()
        {
            var picker = new UIDocumentPickerViewController(
                new[] { "public.truetype-font", "public.opentype-font", "public.data" },
                UIDocumentPickerMode.Import);
            picker.Delegate = new PickerDelegate(this);
            PresentViewController(picker, true, null);
        }

        private class PickerDelegate : UIDocumentPickerDelegate
        {
            private readonly FontListViewController _vc;
            public PickerDelegate(FontListViewController vc) { _vc = vc; }

            public override void DidPickDocument(UIDocumentPickerViewController controller, NSUrl url)
            {
                if (url == null) return;
                string dir = Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments);
                string dst = Path.Combine(dir, url.LastPathComponent);
                try
                {
                    if (File.Exists(dst)) File.Delete(dst);
                    File.Copy(url.Path, dst);
                    _vc._imported = "file:" + dst;
                    _vc._families.Insert(0, url.LastPathComponent);
                    _vc._table.ReloadData();
                    _vc.Apply(_vc._imported);
                }
                catch (Exception ex)
                {
                    System.Diagnostics.Debug.WriteLine(ex.Message);
                }
            }
        }

        private class Source : UITableViewSource
        {
            private readonly FontListViewController _vc;
            public Source(FontListViewController vc) { _vc = vc; }

            public override nint RowsInSection(UITableView tableview, nint section) => _vc._families.Count + 1;

            public override UITableViewCell GetCell(UITableView tableView, NSIndexPath indexPath)
            {
                var cell = tableView.DequeueReusableCell("font") ?? new UITableViewCell(UITableViewCellStyle.Default, "font");
                cell.BackgroundColor = UIColor.White;
                cell.TextLabel.Font = UIFont.SystemFontOfSize(15);
                cell.TextLabel.TextColor = UIColor.FromRGB(28, 28, 34);

                if (indexPath.Row == 0)
                {
                    cell.TextLabel.Text = Lang.T("默认");
                    cell.Accessory = string.IsNullOrEmpty(GlyphFont.Global)
                        ? UITableViewCellAccessory.Checkmark : UITableViewCellAccessory.None;
                    cell.TextLabel.Font = UIFont.SystemFontOfSize(15);
                }
                else
                {
                    string fam = _vc._families[indexPath.Row - 1];
                    cell.TextLabel.Text = fam;
                    cell.Accessory = (GlyphFont.Global == fam || GlyphFont.Global == _vc._imported && _vc._imported != null && fam == Path.GetFileName(_vc._imported.Substring(5)))
                        ? UITableViewCellAccessory.Checkmark : UITableViewCellAccessory.None;
                }
                return cell;
            }

            public override void RowSelected(UITableView tableView, NSIndexPath indexPath)
            {
                tableView.DeselectRow(indexPath, true);
                if (indexPath.Row == 0) _vc.Apply("");
                else
                {
                    string fam = _vc._families[indexPath.Row - 1];
                    if (fam == _vc._imported) _vc.Apply(_vc._imported);
                    else _vc.Apply(fam);
                }
            }
        }
    }

    /// <summary>语言列表：14 种语言 + 反转 / 字码 / 各进制 / 随机，选中后立即对整个界面生效。</summary>
    public class LangListViewController : UIViewController
    {
        private readonly Action _onChanged;
        private UITableView _table;

        public LangListViewController(Action onChanged)
        {
            _onChanged = onChanged;
        }

        public override void ViewDidLoad()
        {
            base.ViewDidLoad();
            Title = Lang.T("语言");
            View.BackgroundColor = UIColor.FromRGB(250, 249, 247);

            _table = new UITableView(CGRect.Empty, UITableViewStyle.InsetGrouped)
            {
                BackgroundColor = UIColor.FromRGB(250, 249, 247),
                Source = new Source(this),
                RowHeight = 46,
            };
            View.AddSubview(_table);
        }

        public override void ViewDidLayoutSubviews()
        {
            base.ViewDidLayoutSubviews();
            _table.Frame = View.Bounds;
        }

        private void Choose(LangMode mode)
        {
            Lang.Mode = mode;
            NSUserDefaults.StandardUserDefaults.SetString(Lang.Code(mode), "lang");
            if (_onChanged != null) _onChanged();
            Title = Lang.T("语言");
            _table.ReloadData();
        }

        private class Source : UITableViewSource
        {
            private readonly LangListViewController _vc;
            public Source(LangListViewController vc) { _vc = vc; }

            public override nint RowsInSection(UITableView tableview, nint section) => Lang.All.Length;

            public override string TitleForHeader(UITableView tableView, nint section) => Lang.T("语言");

            public override UITableViewCell GetCell(UITableView tableView, NSIndexPath indexPath)
            {
                var cell = tableView.DequeueReusableCell("lang") ?? new UITableViewCell(UITableViewCellStyle.Default, "lang");
                var mode = Lang.All[indexPath.Row];
                cell.BackgroundColor = UIColor.White;
                cell.TextLabel.Font = UIFont.SystemFontOfSize(15);
                cell.TextLabel.TextColor = UIColor.FromRGB(28, 28, 34);
                cell.TextLabel.Text = Lang.Label(mode) + "   " + Lang.Code(mode);
                cell.Accessory = mode == Lang.Mode ? UITableViewCellAccessory.Checkmark : UITableViewCellAccessory.None;
                return cell;
            }

            public override void RowSelected(UITableView tableView, NSIndexPath indexPath)
            {
                tableView.DeselectRow(indexPath, true);
                _vc.Choose(Lang.All[indexPath.Row]);
            }
        }
    }

    /// <summary>调色盘：36 个常用色 + 跟随全局。</summary>
    public class ColorSheetViewController : UIViewController
    {
        private static readonly UIColor[] Palette =
        {
            UIColor.FromRGB(28, 28, 34), UIColor.FromRGB(90, 90, 98), UIColor.FromRGB(146, 141, 133), UIColor.FromRGB(200, 196, 189),
            UIColor.FromRGB(255, 255, 255), UIColor.FromRGB(232, 93, 63), UIColor.FromRGB(240, 138, 60), UIColor.FromRGB(247, 190, 66),
            UIColor.FromRGB(120, 178, 72), UIColor.FromRGB(46, 156, 130), UIColor.FromRGB(47, 111, 232), UIColor.FromRGB(96, 90, 200),
            UIColor.FromRGB(150, 90, 200), UIColor.FromRGB(214, 84, 148), UIColor.FromRGB(170, 60, 60), UIColor.FromRGB(110, 76, 48),
        };

        private readonly uint _current;
        private readonly Action<uint> _onPick;

        public ColorSheetViewController(uint current, Action<uint> onPick)
        {
            _current = current;
            _onPick = onPick;
        }

        public override void ViewDidLoad()
        {
            base.ViewDidLoad();
            View.BackgroundColor = UIColor.FromRGB(250, 249, 247);
            Title = Lang.T("调色");

            var scroll = new UIScrollView { Frame = View.Bounds, AutoresizingMask = UIViewAutoresizing.FlexibleWidth | UIViewAutoresizing.FlexibleHeight };
            View.AddSubview(scroll);

            nfloat x = 16, y = 16;
            const float cell = 56f;
            nfloat maxW = View.Bounds.Width - 16;

            foreach (var color in Palette)
            {
                if (x + cell > maxW) { x = 16; y += cell + 8; }
                var b = UIButton.FromType(UIButtonType.System);
                b.Frame = new CGRect(x, y, cell, cell);
                b.BackgroundColor = color;
                b.Layer.CornerRadius = 12f;
                b.Layer.BorderWidth = 1f;
                b.Layer.BorderColor = UIColor.FromRGB(233, 229, 222).CGColor;
                var c = color;
                b.TouchUpInside += (s, e) =>
                {
                    var cb = _onPick;
                    Close();
                    if (cb != null) cb(Argb(c));
                };
                scroll.AddSubview(b);
                x += cell + 8;
            }

            if (x + 140 > maxW) { x = 16; y += cell + 8; }
            var global = UIButton.FromType(UIButtonType.System);
            global.Frame = new CGRect(x, y, 132, cell);
            global.SetTitle(Lang.T("跟随全局"), UIControlState.Normal);
            global.SetTitleColor(UIColor.FromRGB(28, 28, 34), UIControlState.Normal);
            global.BackgroundColor = UIColor.White;
            global.Layer.CornerRadius = 12f;
            global.Layer.BorderWidth = 1f;
            global.Layer.BorderColor = UIColor.FromRGB(233, 229, 222).CGColor;
            global.TouchUpInside += (s, e) =>
            {
                var cb = _onPick;
                Close();
                if (cb != null) cb(0u);
            };
            scroll.AddSubview(global);

            scroll.ContentSize = new CGSize(View.Bounds.Width, y + cell + 24);

            NavigationItem.RightBarButtonItem = new UIBarButtonItem(Lang.T("取消"), UIBarButtonItemStyle.Plain, (s, e) => Close());
        }

        private static uint Argb(UIColor c)
        {
            c.GetRGBA(out nfloat r, out nfloat g, out nfloat b, out nfloat a);
            return ((uint)(a * 255) << 24) | ((uint)(r * 255) << 16) | ((uint)(g * 255) << 8) | (uint)(b * 255);
        }

        private void Close() => DismissViewController(true, null);
    }
}
