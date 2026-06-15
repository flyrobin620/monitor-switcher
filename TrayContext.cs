using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace MonitorSwitcher
{
    // The tray-resident application: owns the NotifyIcon, builds its menu on the
    // fly, registers the global hotkeys and routes them to MonitorService.
    internal class TrayContext : ApplicationContext
    {
        private const int MaxHotkeys = 4; // Ctrl+Alt+1 .. Ctrl+Alt+4

        private readonly NotifyIcon _tray;
        private readonly HotKeyManager _hotkeys;
        private readonly Dictionary<int, int> _hotkeyToMonitor = new Dictionary<int, int>();
        private readonly Icon _icon;

        public TrayContext()
        {
            _icon = CreateMonitorIcon();

            _tray = new NotifyIcon();
            _tray.Icon = _icon;
            _tray.Text = "Monitor Switcher";
            _tray.Visible = true;
            _tray.DoubleClick += OnIdentify;

            ContextMenuStrip menu = new ContextMenuStrip();
            menu.Opening += OnMenuOpening;
            _tray.ContextMenuStrip = menu;

            _hotkeys = new HotKeyManager();
            _hotkeys.HotKeyPressed += OnHotKey;
            RegisterHotkeys();
        }

        private void RegisterHotkeys()
        {
            uint mods = NativeMethods.MOD_CONTROL | NativeMethods.MOD_ALT;
            Keys[] keys = new Keys[] { Keys.D1, Keys.D2, Keys.D3, Keys.D4 };
            List<string> failed = new List<string>();

            for (int n = 1; n <= MaxHotkeys; n++)
            {
                int id = _hotkeys.Register(mods, keys[n - 1]);
                if (id > 0)
                    _hotkeyToMonitor[id] = n;
                else
                    failed.Add("Ctrl+Alt+" + n);
            }

            if (failed.Count > 0)
                _tray.ShowBalloonTip(4000, "Monitor Switcher",
                    "These hotkeys are already in use by another app: "
                    + string.Join(", ", failed.ToArray()), ToolTipIcon.Warning);
        }

        private void OnHotKey(object sender, HotKeyEventArgs e)
        {
            int monitorIndex;
            if (_hotkeyToMonitor.TryGetValue(e.Id, out monitorIndex))
                SwitchTo(monitorIndex);
        }

        private void SwitchTo(int monitorIndex)
        {
            MonitorInfo target = MonitorService.FindByIndex(monitorIndex);
            if (target == null)
            {
                _tray.ShowBalloonTip(2500, "Monitor Switcher",
                    "There is no monitor #" + monitorIndex + ".", ToolTipIcon.Info);
                return;
            }
            if (target.IsPrimary)
            {
                _tray.ShowBalloonTip(1500, "Monitor Switcher",
                    "Monitor #" + monitorIndex + " is already the primary display.",
                    ToolTipIcon.Info);
                return;
            }

            bool ok = MonitorService.SetPrimary(target.DeviceName);
            if (ok)
                _tray.ShowBalloonTip(1500, "Monitor Switcher",
                    "Primary display -> #" + monitorIndex
                    + "  (" + target.Width + " x " + target.Height + ")", ToolTipIcon.Info);
            else
                _tray.ShowBalloonTip(2500, "Monitor Switcher",
                    "Could not change the primary display.", ToolTipIcon.Error);
        }

        private void OnMenuOpening(object sender, System.ComponentModel.CancelEventArgs e)
        {
            ContextMenuStrip menu = _tray.ContextMenuStrip;
            menu.Items.Clear();

            ToolStripMenuItem header = new ToolStripMenuItem("Set primary display");
            header.Enabled = false;
            menu.Items.Add(header);

            foreach (MonitorInfo m in MonitorService.GetMonitors())
            {
                string text = string.Format("   Monitor #{0}   {1} x {2}",
                    m.Index, m.Width, m.Height);
                ToolStripMenuItem item = new ToolStripMenuItem(text);
                item.Checked = m.IsPrimary;
                item.Enabled = !m.IsPrimary;
                if (m.Index <= MaxHotkeys)
                    item.ShortcutKeyDisplayString = "Ctrl+Alt+" + m.Index;

                int capturedIndex = m.Index;
                item.Click += delegate { SwitchTo(capturedIndex); };
                menu.Items.Add(item);
            }

            menu.Items.Add(new ToolStripSeparator());

            ToolStripMenuItem identify = new ToolStripMenuItem("Identify monitors");
            identify.Click += OnIdentify;
            menu.Items.Add(identify);

            ToolStripMenuItem startup = new ToolStripMenuItem("Start with Windows");
            startup.Checked = StartupManager.IsEnabled();
            startup.Click += OnToggleStartup;
            menu.Items.Add(startup);

            menu.Items.Add(new ToolStripSeparator());

            ToolStripMenuItem exit = new ToolStripMenuItem("Exit");
            exit.Click += OnExit;
            menu.Items.Add(exit);
        }

        private void OnIdentify(object sender, EventArgs e)
        {
            IdentifyOverlay.ShowAll(MonitorService.GetMonitors());
        }

        private void OnToggleStartup(object sender, EventArgs e)
        {
            try
            {
                StartupManager.SetEnabled(!StartupManager.IsEnabled());
            }
            catch (Exception ex)
            {
                _tray.ShowBalloonTip(3000, "Monitor Switcher",
                    "Could not update the startup setting: " + ex.Message, ToolTipIcon.Error);
            }
        }

        private void OnExit(object sender, EventArgs e)
        {
            ExitThread();
        }

        protected override void ExitThreadCore()
        {
            if (_tray != null)
                _tray.Visible = false;
            base.ExitThreadCore();
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                if (_hotkeys != null)
                    _hotkeys.Dispose();
                if (_tray != null)
                    _tray.Dispose();
                if (_icon != null)
                    _icon.Dispose();
            }
            base.Dispose(disposing);
        }

        // Draws a small blue monitor so the tray entry is easy to spot. The single
        // GDI icon handle lives for the lifetime of the process.
        private static Icon CreateMonitorIcon()
        {
            using (Bitmap bmp = new Bitmap(32, 32))
            {
                using (Graphics g = Graphics.FromImage(bmp))
                {
                    g.SmoothingMode = SmoothingMode.AntiAlias;
                    g.Clear(Color.Transparent);
                    using (SolidBrush screen = new SolidBrush(Color.FromArgb(0x21, 0x96, 0xF3)))
                    using (Pen frame = new Pen(Color.FromArgb(0x0D, 0x47, 0xA1), 2f))
                    using (SolidBrush stand = new SolidBrush(Color.FromArgb(0x0D, 0x47, 0xA1)))
                    {
                        Rectangle rect = new Rectangle(4, 6, 24, 15);
                        g.FillRectangle(screen, rect);
                        g.DrawRectangle(frame, rect);
                        g.FillRectangle(stand, new Rectangle(13, 22, 6, 4));
                        g.FillRectangle(stand, new Rectangle(9, 26, 14, 3));
                    }
                }
                return Icon.FromHandle(bmp.GetHicon());
            }
        }
    }
}
