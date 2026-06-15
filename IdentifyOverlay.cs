using System;
using System.Collections.Generic;
using System.Drawing;
using System.Windows.Forms;

namespace MonitorSwitcher
{
    // Briefly flashes a large number on each screen so the user can tell which
    // physical monitor maps to which index (and therefore which Ctrl+Alt+<n>).
    internal static class IdentifyOverlay
    {
        public static void ShowAll(List<MonitorInfo> monitors)
        {
            foreach (MonitorInfo m in monitors)
                BuildForm(m).Show();
        }

        private static Form BuildForm(MonitorInfo m)
        {
            Form f = new Form();
            f.FormBorderStyle = FormBorderStyle.None;
            f.StartPosition = FormStartPosition.Manual;
            f.ShowInTaskbar = false;
            f.TopMost = true;
            f.BackColor = m.IsPrimary ? Color.FromArgb(0x0D, 0x47, 0xA1) : Color.FromArgb(0x20, 0x20, 0x20);
            f.ForeColor = Color.White;

            const int w = 280;
            const int h = 220;
            f.Bounds = new Rectangle(
                m.X + (m.Width - w) / 2,
                m.Y + (m.Height - h) / 2,
                w, h);

            // Add the bottom caption first, then the fill label, so docking
            // gives the label the remaining space above the caption.
            Label caption = new Label();
            caption.Dock = DockStyle.Bottom;
            caption.Height = 40;
            caption.TextAlign = ContentAlignment.MiddleCenter;
            caption.Font = new Font("Segoe UI", 11f, FontStyle.Regular);
            caption.Text = string.Format("{0} x {1}{2}", m.Width, m.Height,
                m.IsPrimary ? "   (primary)" : "");
            f.Controls.Add(caption);

            Label number = new Label();
            number.Dock = DockStyle.Fill;
            number.TextAlign = ContentAlignment.MiddleCenter;
            number.Font = new Font("Segoe UI", 96f, FontStyle.Bold);
            number.Text = m.Index.ToString();
            f.Controls.Add(number);

            Timer timer = new Timer();
            timer.Interval = 1800;
            timer.Tick += delegate
            {
                timer.Stop();
                timer.Dispose();
                f.Close();
            };
            timer.Start();

            return f;
        }
    }
}
