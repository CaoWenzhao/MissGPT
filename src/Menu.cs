using System;
using System.Drawing;
using System.Windows;
using System.Windows.Input;
using System.Diagnostics;
using Forms = System.Windows.Forms;
namespace Lilac
{
    internal sealed partial class Companion
    {
        static void Add(Forms.ToolStripItemCollection dest, string title, Action action, bool check = false)
        {
            var item = new Forms.ToolStripMenuItem(title) { Checked = check, AutoSize = true, Padding = new Forms.Padding(1, 4, 3, 4) };
            item.Click += delegate
            {
                action();
            };
            dest.Add(item);
        }
        static Forms.ToolStripItemCollection Sub(Forms.ToolStripItemCollection dest, string title)
        {
            var s = new Forms.ToolStripMenuItem(title) { Padding = new Forms.Padding(1, 4, 3, 4) };
            dest.Add(s);
            return s.DropDownItems;
        }
        void BuildTray()
        {
            mark = System.Drawing.Icon.ExtractAssociatedIcon(System.Reflection.Assembly.GetExecutingAssembly().Location);
            tray = new Forms.NotifyIcon { Text = "GPT小姐 · 右键打开菜单", Icon = mark, Visible = true };
            tray.MouseDoubleClick += delegate (object sender, Forms.MouseEventArgs e)
            {
                if (e.Button == Forms.MouseButtons.Left)
                    Recall();
            };
            tray.MouseUp += delegate (object sender, Forms.MouseEventArgs e)
            {
                if (e.Button == Forms.MouseButtons.Right)
                {
                    var xy = Desk.Cursor();
                    Pop(xy.X, xy.Y);
                }
            };
        }
        [System.Runtime.InteropServices.DllImport("user32.dll")] static extern bool SetForegroundWindow(IntPtr hwnd);
        internal Forms.ContextMenuStrip Options()
        {
            var m = new Forms.ContextMenuStrip();
            m.ShowImageMargin = false;
            m.ShowCheckMargin = true;
            m.Font = new Font("Microsoft YaHei UI", 9.5f, System.Drawing.FontStyle.Regular);
            m.ForeColor = Color.FromArgb(58, 42, 84);
            m.BackColor = Color.FromArgb(253, 250, 255);
            var list = m.Items;
            var title = new Forms.ToolStripMenuItem("GPT小姐    ·    " + CurrentVersion)
            {
                Enabled = false,
                Padding = new Forms.Padding(1, 5, 5, 5)
            };
            list.Add(title);
            if (away || pass || hiddenByFullscreen)
                Add(list, "叫她回来", Recall);
            if (Pet.Air.Active && !Pet.Air.Returning)
                Add(list, "飞回桌角", ReturnHome);
            var size = Sub(list, "显示大小    " + Config.Percent + "%");
            foreach (int percent in new int[] { 12, 16, 20, 24, 28, 32, 40, 48 })
            {
                int v = percent;
                Add(size, percent + "%" + (percent == 20 ? "   ·   默认" : ""), delegate
                {
                    Resize(v);
                }, v == Config.Percent);
            }
            var pixels = Sub(list, "像素感");
            var names = new string[] { "细腻", "微像素    ·    默认" };
            for (int j = 0; j < names.Length; j++)
            {
                int level = j;
                Add(pixels, names[j], delegate
                {
                    Config.Pixels = level;
                    Pet.InvalidateVisual();
                    Save();
                }, Config.Pixels == level);
            }
            var tools = Sub(list, "大舌头");
            Add(tools, "靠近时才出现", delegate
            {
                Config.HoverOnly = !Config.HoverOnly;
                Save();
            }, Config.HoverOnly);
            tools.Add(new Forms.ToolStripSeparator());
            Add(tools, "小一号", delegate
            {
                Config.Tongue = 65;
                Save();
            }, Config.Tongue == 65);
            Add(tools, "夸张版    ·    默认", delegate
            {
                Config.Tongue = 100;
                Save();
            }, Config.Tongue == 100);
            Add(tools, "和她一样高", delegate
            {
                Config.Tongue = 135;
                Save();
            }, Config.Tongue == 135);
            var position = Sub(list, "桌面位置");
            Add(position, "靠着边缘，偶尔探头", delegate
            {
                Config.IdleMode = 0;
                Save();
            }, Config.IdleMode == 0);
            Add(position, "站在角落", delegate
            {
                Config.IdleMode = 1;
                Save();
            }, Config.IdleMode == 1);
            Add(position, "藏起半个身子", delegate
            {
                Config.IdleMode = 2;
                Save();
            }, Config.IdleMode == 2);
            position.Add(new Forms.ToolStripSeparator());
            Add(position, "靠右下角", delegate
            {
                Config.Mirror = false;
                Dock(false);
                Save();
            }, !Config.Mirror);
            Add(position, "靠左下角", delegate
            {
                Config.Mirror = true;
                Dock(false);
                Save();
            }, Config.Mirror);
            int i = 0;
            if (Forms.Screen.AllScreens.Length > 1)
            {
                position.Add(new Forms.ToolStripSeparator());
                foreach (var s in Forms.Screen.AllScreens)
                {
                    var b = s.WorkingArea;
                    Add(position, "显示器 " + (++i) + "    " + s.Bounds.Width + " × " + s.Bounds.Height, delegate
                    {
                        Config.X = b.Left + b.Width / 2;
                        Config.Y = b.Top + b.Height / 2;
                        Dock(false);
                        Save();
                    },
                        s.Equals(Forms.Screen.FromHandle(Desk.H(this))));
                }
            }
            var more = Sub(list, "偏好设置");
            Add(more, "始终置顶", delegate
            {
                Topmost = Config.OnTop = !Config.OnTop;
                Save();
            }, Config.OnTop);
            Add(more, "全屏时隐藏", delegate
            {
                Config.AutoHide = !Config.AutoHide;
                Save();
            }, Config.AutoHide);
            Add(more, "显示小龙翼", delegate
            {
                if (Pet.Air.Active) ReturnHome();
                Config.ShowWings = !Config.ShowWings;
                Pet.InvalidateVisual();
                Save();
            }, Config.ShowWings);
            Add(more, "显示小龙尾", delegate
            {
                Config.ShowTail = !Config.ShowTail;
                Pet.InvalidateVisual();
                Save();
            }, Config.ShowTail);
            StartupOption(more);
            if (updater != null)
                Add(more, "每天检查更新", ToggleChecks, Config.CheckUpdates);
            Add(more, "还原默认大小和位置", delegate
            {
                Config.IdleMode = 0;
                Config.Mirror = false;
                Config.Percent = 20;
                Dock(true);
                Save();
            }, false);
            Add(list, "鼠标穿透", delegate
            {
                Through(!pass);
            }, pass);
            Add(list, away ? "显示桌宠" : "藏到托盘", delegate
            {
                if (away)
                    Recall();
                else
                {
                    away = true;
                    ApplyVisibility();
                }
            });
            list.Add(new Forms.ToolStripSeparator());
            Add(list, HasUpdate ? "✉   发现新版本    " + available.TargetFullRelease.Version : "检查更新", delegate
            {
                ShowUpdates(true);
            });
            Add(list, "关于 GPT小姐", delegate
            {
                ShowUpdates(false);
            });
            Add(list, "怎么玩", delegate
            {
                MessageBox.Show(
                "开启小龙翼后，按住裙摆往上提，松手让她跟着鼠标飞。\n飞着时，右键点她或贴着轮廓点一下，就能叫她回到原来的桌角。她蹭指针时也能叫回。\n正提着她时，点右键可以取消。也可以把她拖到屏幕底边放下。\n落地后右键点她能打开菜单，飞行中也能右键点托盘图标打开菜单。\n摸摸头，看看尾尖一高一低翘两下。小龙翼和小龙尾都可以在「偏好设置」里开关。\n\n靠近她，按住小笑脸，先往上拖，再移到她身边。\n单击、双击或按住不动时，图标会留在原地。\n\n轻碰时她会缩缩肩，眼睛还看着你。\n持续来回移动一会儿，她才会眯起眼。\n先别松开，停一停，她会含着泪悄悄睁眼看你。\n朝屏幕边缘快推一下，她会挪两小步站稳。\n靠墙后再来回滑动，才可能看到她滑坐下来抱膝。\n\n松开后等她用袖子擦擦脸。眼里含着泪时，摸摸头哄哄她。\n摸摸龙角，她会抬眼看你。\n\n滚动滚轮调大小。\n站在地面时，横拖裙子到屏幕另一半就能换边。\n穿透或隐藏后，双击托盘图标或再打开一次程序就能叫回她。",
                "和 GPT小姐 玩一会儿", MessageBoxButton.OK, MessageBoxImage.None);
            });
            Add(list, "退出", delegate
            {
                Dispatcher.BeginInvoke(new Action(Close));
            });
            return m;
        }
        void Pop(int x, int y)
        {
            if (OpenMenu || shut)
                return;
            if (menu != null)
                menu.Dispose();
            menu = Options();
            EndFlightClicks();
            OpenMenu = true;
            menu.Closed += delegate
            {
                OpenMenu = false;
            };
            SetForegroundWindow(Desk.H(this));
            menu.Show(new System.Drawing.Point(x, y));
        }
    }
}
