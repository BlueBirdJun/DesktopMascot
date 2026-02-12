using System.Runtime.InteropServices;

namespace DesktopMascot.Helpers;

/// <summary>
/// Helper to detect Windows taskbar position and dimensions
/// </summary>
public static class TaskbarHelper
{
    public enum TaskbarEdge
    {
        Bottom,
        Top,
        Left,
        Right
    }

    public struct TaskbarInfo
    {
        public TaskbarEdge Edge;
        public double X;
        public double Y;
        public double Width;
        public double Height;
    }

    public static TaskbarInfo GetTaskbarInfo()
    {
        var data = new NativeMethods.APPBARDATA();
        data.cbSize = (uint)Marshal.SizeOf(typeof(NativeMethods.APPBARDATA));
        NativeMethods.SHAppBarMessage(NativeMethods.ABM_GETTASKBARPOS, ref data);

        var dpiScale = GetDpiScale();

        var info = new TaskbarInfo
        {
            X = data.rc.Left / dpiScale,
            Y = data.rc.Top / dpiScale,
            Width = (data.rc.Right - data.rc.Left) / dpiScale,
            Height = (data.rc.Bottom - data.rc.Top) / dpiScale,
            Edge = data.uEdge switch
            {
                0 => TaskbarEdge.Left,
                1 => TaskbarEdge.Top,
                2 => TaskbarEdge.Right,
                _ => TaskbarEdge.Bottom
            }
        };

        // Fallback: if taskbar info is zeroed, assume bottom taskbar
        if (info.Width == 0 && info.Height == 0)
        {
            var screenWidth = System.Windows.SystemParameters.PrimaryScreenWidth;
            var screenHeight = System.Windows.SystemParameters.PrimaryScreenHeight;
            info = new TaskbarInfo
            {
                Edge = TaskbarEdge.Bottom,
                X = 0,
                Y = screenHeight - 48,
                Width = screenWidth,
                Height = 48
            };
        }

        return info;
    }

    private static double GetDpiScale()
    {
        using var source = new System.Windows.Interop.HwndSource(new System.Windows.Interop.HwndSourceParameters());
        var matrix = source.CompositionTarget?.TransformToDevice;
        return matrix?.M11 ?? 1.0;
    }
}
