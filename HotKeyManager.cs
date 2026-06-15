using System;
using System.Windows.Forms;

namespace MonitorSwitcher
{
    internal class HotKeyEventArgs : EventArgs
    {
        public readonly int Id;
        public HotKeyEventArgs(int id) { Id = id; }
    }

    // A message-only native window that owns global hotkey registrations and
    // raises HotKeyPressed when Windows delivers WM_HOTKEY.
    internal class HotKeyManager : NativeWindow, IDisposable
    {
        private int _nextId = 1;

        public event EventHandler<HotKeyEventArgs> HotKeyPressed;

        public HotKeyManager()
        {
            CreateHandle(new CreateParams());
        }

        // Registers a hotkey and returns its id, or -1 if the combination is
        // already taken by another application.
        public int Register(uint modifiers, Keys key)
        {
            int id = _nextId++;
            modifiers |= NativeMethods.MOD_NOREPEAT;
            if (!NativeMethods.RegisterHotKey(this.Handle, id, modifiers, (uint)key))
                return -1;
            return id;
        }

        protected override void WndProc(ref Message m)
        {
            if (m.Msg == NativeMethods.WM_HOTKEY)
            {
                EventHandler<HotKeyEventArgs> handler = HotKeyPressed;
                if (handler != null)
                    handler(this, new HotKeyEventArgs(m.WParam.ToInt32()));
            }
            base.WndProc(ref m);
        }

        public void Dispose()
        {
            for (int id = 1; id < _nextId; id++)
                NativeMethods.UnregisterHotKey(this.Handle, id);
            DestroyHandle();
        }
    }
}
