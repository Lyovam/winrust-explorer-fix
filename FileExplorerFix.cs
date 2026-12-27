// FileExplorerFix - helper for the pinned File Explorer button on the WinRust topbar.
//
// Launcher (no arguments, this is the pin target):
//   - maximizes the existing visible File Explorer window, or
//   - starts "explorer.exe shell:MyComputerFolder" and maximizes the new window.
//   - starts a hidden --watch process.
//
// Watchdog (--watch):
//   - if WinRust topbar v0.9.0 minimized the desktop (WorkerW/Progman of explorer.exe)
//     by clicking the Explorer window button while the desktop had focus, the desktop
//     stays visible as a small white strip. The watchdog restores the desktop and
//     maximizes the minimized File Explorer window.
//   - if a File Explorer window is visible but tiny or off screen, it is maximized.
//   - exits 45 seconds after the last File Explorer folder window is gone.
//
// Build: build.bat (C# compiler that ships with Windows, .NET Framework 4.x).

using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading;

static class Program
{
    delegate bool EnumProc(IntPtr h, IntPtr l);

    [DllImport("user32.dll")] static extern bool EnumWindows(EnumProc p, IntPtr l);
    [DllImport("user32.dll", CharSet = CharSet.Unicode)] static extern int GetClassName(IntPtr h, StringBuilder s, int n);
    [DllImport("user32.dll")] static extern bool IsWindowVisible(IntPtr h);
    [DllImport("user32.dll")] static extern bool IsIconic(IntPtr h);
    [DllImport("user32.dll")] static extern bool ShowWindow(IntPtr h, int cmd);
    [DllImport("user32.dll")] static extern bool SetForegroundWindow(IntPtr h);
    [DllImport("user32.dll")] static extern void SwitchToThisWindow(IntPtr h, bool alt);
    [DllImport("user32.dll")] static extern uint GetWindowThreadProcessId(IntPtr h, out uint pid);
    [DllImport("dwmapi.dll")] static extern int DwmGetWindowAttribute(IntPtr h, int attr, out int val, int size);

    [StructLayout(LayoutKind.Sequential)] struct RECT { public int L, T, R, B; }
    [DllImport("user32.dll")] static extern bool GetWindowRect(IntPtr h, out RECT r);

    const int SW_SHOW = 5;
    const int SW_MAXIMIZE = 3;
    const int SW_RESTORE = 9;

    static bool Cloaked(IntPtr h)
    {
        try
        {
            int v;
            if (DwmGetWindowAttribute(h, 14, out v, 4) != 0) return false;
            return v != 0;
        }
        catch { return false; }
    }

    static string ClassOf(IntPtr h)
    {
        StringBuilder c = new StringBuilder(64);
        GetClassName(h, c, 64);
        return c.ToString();
    }

    static bool IsExplorerProc(IntPtr h)
    {
        uint pid;
        GetWindowThreadProcessId(h, out pid);
        try { return Process.GetProcessById((int)pid).ProcessName.ToLower() == "explorer"; }
        catch { return false; }
    }

    static bool IsExplorerWindow(IntPtr h)
    {
        if (!IsWindowVisible(h) || Cloaked(h)) return false;
        return ClassOf(h) == "CabinetWClass";
    }

    static List<IntPtr> ExplorerWindows()
    {
        List<IntPtr> list = new List<IntPtr>();
        EnumWindows(delegate(IntPtr h, IntPtr l)
        {
            if (IsExplorerWindow(h)) list.Add(h);
            return true;
        }, IntPtr.Zero);
        return list;
    }

    static void MaximizeAndFocus(IntPtr h)
    {
        ShowWindow(h, IsIconic(h) ? SW_RESTORE : SW_SHOW);
        ShowWindow(h, SW_MAXIMIZE);
        SetForegroundWindow(h);
        SwitchToThisWindow(h, true);
    }

    // A folder window that was restored from minimized but stayed at the parked 160x28 rect, or sits off screen.
    static bool IsBrokenStrip(IntPtr h)
    {
        if (IsIconic(h)) return false;
        RECT r;
        if (!GetWindowRect(h, out r)) return false;
        int w = r.R - r.L, ht = r.B - r.T;
        if (w <= 0 || ht <= 0) return false;
        if (w <= 320 || ht <= 120) return true;
        return r.R < 100 || r.B < 100 || r.L < -200 || r.T < -200;
    }

    // WinRust topbar v0.9.0 bug (#3494): clicking the Explorer window's button while the desktop
    // has focus minimizes the desktop's WorkerW. It stays visible as a 160x28 white strip.
    static bool IsMinimizedDesktop(IntPtr h)
    {
        string cls = ClassOf(h);
        if (cls != "WorkerW" && cls != "Progman") return false;
        if (!IsWindowVisible(h) || !IsExplorerProc(h)) return false;
        if (IsIconic(h)) return true;
        RECT r;
        if (!GetWindowRect(h, out r)) return false;
        int w = r.R - r.L, ht = r.B - r.T;
        return w > 0 && ht > 0 && w <= 400 && ht <= 160;
    }

    // Returns true when the desktop had to be restored (the bug just fired).
    static bool FixMinimizedDesktop()
    {
        bool fixedIt = false;
        EnumWindows(delegate(IntPtr h, IntPtr l)
        {
            if (IsMinimizedDesktop(h))
            {
                ShowWindow(h, SW_RESTORE);
                fixedIt = true;
            }
            return true;
        }, IntPtr.Zero);
        return fixedIt;
    }

    static void EnsureWatcher()
    {
        try
        {
            Process.Start(new ProcessStartInfo(Process.GetCurrentProcess().MainModule.FileName, "--watch")
            {
                UseShellExecute = true,
                WindowStyle = ProcessWindowStyle.Hidden
            });
        }
        catch { }
    }

    // always = true: started at sign-in (Run key), never exits on its own.
    static void Watch(bool always)
    {
        bool created;
        using (Mutex m = new Mutex(true, "Local\\FileExplorerFixWatch", out created))
        {
            if (!created) return;
            DateTime lastSeen = DateTime.UtcNow;
            while (true)
            {
                Thread.Sleep(100);
                if (FixMinimizedDesktop())
                {
                    // the failed click also left the folder window minimized: open it as the user wanted
                    foreach (IntPtr h in ExplorerWindows())
                    {
                        if (IsIconic(h)) MaximizeAndFocus(h);
                    }
                }
                List<IntPtr> wins = ExplorerWindows();
                if (wins.Count > 0) lastSeen = DateTime.UtcNow;
                else if (!always && (DateTime.UtcNow - lastSeen).TotalSeconds > 45) return;
                foreach (IntPtr h in wins)
                {
                    if (IsBrokenStrip(h)) MaximizeAndFocus(h);
                }
            }
        }
    }

    [STAThread]
    static void Main(string[] args)
    {
        if (args.Length > 0 && args[0] == "--watch")
        {
            Watch(Array.IndexOf(args, "--always") >= 0);
            return;
        }

        FixMinimizedDesktop();

        List<IntPtr> old = ExplorerWindows();
        bool restored = false;
        foreach (IntPtr h in old)
        {
            if (IsIconic(h) || IsBrokenStrip(h))
            {
                MaximizeAndFocus(h);
                restored = true;
            }
        }
        if (old.Count > 0 && !restored)
        {
            MaximizeAndFocus(old[0]);
        }
        else if (old.Count == 0)
        {
            HashSet<IntPtr> before = new HashSet<IntPtr>(old);
            try
            {
                ProcessStartInfo psi = new ProcessStartInfo("explorer.exe", "shell:MyComputerFolder");
                psi.UseShellExecute = true;
                Process.Start(psi);
            }
            catch { EnsureWatcher(); return; }

            for (int i = 0; i < 200; i++)
            {
                Thread.Sleep(100);
                foreach (IntPtr h in ExplorerWindows())
                {
                    if (!before.Contains(h))
                    {
                        MaximizeAndFocus(h);
                        EnsureWatcher();
                        return;
                    }
                }
            }
        }

        EnsureWatcher();
    }
}
