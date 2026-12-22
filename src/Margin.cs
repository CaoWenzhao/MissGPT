using System;
using System.Windows;
using System.Windows.Interop;
using System.Windows.Media;
using System.Runtime.InteropServices;

namespace Lilac
{
    // One layered HWND for the complete moving prop. With separate upper and
    // lower HWNDs, Windows could present different animation ticks either side
    // of the pet's top edge. The pet itself keeps its fixed input rectangle.
    internal sealed partial class GripLayer : IDisposable
    {
        const int Popup = unchecked((int)0x80000000);
        const int ToolWindow = 0x80, NoActivate = 0x08000000, Through = 0x20, Topmost = 8;
        const uint NoSize = 1, NoMove = 2, NoFocus = 16, Show = 64, KeepOwner = 512;
        readonly HwndSource window;
        readonly DrawingVisual frame;
        readonly IntPtr host;
        [DllImport("user32.dll", SetLastError = true)]
        static extern bool SetWindowPos(IntPtr h, IntPtr after, int x, int y, int w, int height, uint flags);
        [DllImport("user32.dll")]
        static extern IntPtr GetWindow(IntPtr h, uint how);
        internal bool Behind
        {
            get
            {
                return !window.IsDisposed && GetWindow(window.Handle, 3) == host;
            }
        }
        internal bool Place()
        {
            if (window.IsDisposed)
                return false;
            return Behind && Desk.IsWindowVisible(window.Handle) ||
                SetWindowPos(window.Handle, host, 0, 0, 0, 0, NoMove | NoSize | NoFocus | Show | KeepOwner);
        }
        internal GripLayer(Companion parent, DrawingGroup shared, Desk.Edges home)
        {
            host = Desk.H(parent);
            int w = home.R - home.L, h = home.B - home.T;
            int extra = (int)Math.Ceiling(w * Stage.Extra / Stage.W);
            int sky = (int)Math.Ceiling(h * parent.Pet.AvailableSky / Stage.H);
            bool mirror = parent.Config.Mirror;
            int x = mirror ? home.L : home.L - extra, y = home.T - sky;
            // An owned popup would always cover its owner. This tool window is
            // input-transparent, directly below the pet, and explicitly retired
            // on release, tray hide, DPI change, re-dock or shutdown.
            var setup = new HwndSourceParameters("Lilac.Motion", w + extra, h + sky)
            {
                WindowStyle = Popup,
                UsesPerPixelOpacity = true,
                ExtendedWindowStyle = ToolWindow | NoActivate | Through | (parent.Topmost ? Topmost : 0)
            };
            setup.SetPosition(x, y);
            window = new HwndSource(setup);
            try
            {
                var target = window.CompositionTarget;
                target.BackgroundColor = Colors.Transparent;
                frame = new DrawingVisual { Opacity = parent.Opacity };
                RenderOptions.SetBitmapScalingMode(frame, BitmapScalingMode.Linear);
                var map = Matrix.Identity;
                map.Scale((mirror ? -w : w) / Stage.W, h / Stage.H);
                map.Translate((mirror ? home.R : home.L) - x, home.T - y);
                map.Append(target.TransformFromDevice);
                using (var d = frame.RenderOpen())
                {
                    d.PushTransform(new MatrixTransform(map));
                    d.DrawDrawing(shared);
                    d.Pop();
                }
                window.RootVisual = frame;
            }
            catch { window.Dispose(); throw; }
        }
        public void Dispose()
        {
            if (!window.IsDisposed)
                window.Dispose();
        }
    }
    internal sealed partial class Stage
    {
        DrawingGroup liveGrip;
        internal bool Expanded
        {
            get
            {
                return liveGrip != null;
            }
        }
        // A returning button must stay clickable. Leave it in the main
        // window except when the handle itself has moved above that window.
        bool RaisedButton
        {
            get
            {
                return Handle.Y < 134;
            }
        }
        internal DrawingGroup UpdateGripDrawing()
        {
            if (liveGrip == null)
                liveGrip = new DrawingGroup();
            using (var d = liveGrip.Open())
                DrawToy(d, true, RaisedButton);
            return liveGrip;
        }
        internal void EndGripDrawing()
        {
            if (liveGrip == null)
                return;
            liveGrip = null;
            InvalidateVisual();
        }
    }
    internal sealed partial class Companion
    {
        GripLayer gripLayer;
        void CloseGripLayer()
        {
            if (gripLayer != null)
            {
                gripLayer.Dispose();
                gripLayer = null;
            }
            Pet.EndGripDrawing();
        }
        internal void FitGrip()
        {
            if (shut || basePixelsW == 0 || !Pet.UsingSpace || !IsVisible)
            {
                if (Pet.Expanded)
                    CloseGripLayer();
                return;
            }
            var drawing = Pet.UpdateGripDrawing();
            if (gripLayer == null)
            {
                if (drawing.Bounds.IsEmpty)
                    return;
                gripLayer = new GripLayer(this, drawing, HomeBox());
            }
            if (!gripLayer.Place())
                CloseGripLayer();
        }
    }
}
