using System;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Interop;

namespace MagicGirlLove
{
    static class WindowPlacement
    {
        // WPF's first Show creates the layered surface and lays out its controls.
        // Do that before the pet subscribes to rendering, with no visible or active window.
        internal static void PrepareHidden(Window window)
        {
            window.Opacity=0;
            window.Show();
            window.Hide();
            window.Opacity=1;
        }

        // Pure translation: skip WM_WINDOWPOSCHANGING, which makes WPF wait for
        // the compositor before moving a layered HWND. WM_MOVE still commits its position.
        const uint MoveOnly=0x0001|0x0004|0x0010|0x0200|0x0400; // NOSIZE, NOZORDER, NOACTIVATE, NOOWNERZORDER, NOSENDCHANGING
        [DllImport("user32.dll")]
        static extern bool SetWindowPos(IntPtr hwnd,IntPtr after,int x,int y,int w,int h,uint flags);

        internal static void Move(Window window,IntPtr handle,double x,double y)
        {
            var source=handle==IntPtr.Zero?null:HwndSource.FromHwnd(handle);
            if(source!=null && source.CompositionTarget!=null)
            {
                var device=source.CompositionTarget.TransformToDevice;
                int px=(int)Math.Round(x*device.M11),py=(int)Math.Round(y*device.M22);
                if(Math.Round(window.Left*device.M11)==px && Math.Round(window.Top*device.M22)==py) return;
                // WPF updates Left/Top on WM_MOVE. Commit both axes together so a
                // diagonal drag presents one layered-window move per display frame.
                if(SetWindowPos(handle,IntPtr.Zero,px,py,0,0,MoveOnly)) return;
            }
            if(window.Left!=x) window.Left=x;
            if(window.Top!=y) window.Top=y;
        }
    }
}
