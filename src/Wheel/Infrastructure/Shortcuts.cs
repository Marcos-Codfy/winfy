using System;
using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Windows.Forms;
using Winfy.Desktop.Application;
using Winfy.Desktop.Infrastructure;
using Winfy.Wheel.Application;
using Winfy.Wheel.Domain;

namespace Winfy.Wheel.Infrastructure
{
    /// <summary>
    /// Atalho das ferramentas e tecla da conversão. A tecla é só observada: nenhum programa deixa de recebê-la, e nada do que é
    /// digitado é guardado.
    /// </summary>
    sealed class Shortcuts : NativeWindow, IShortcuts
    {
        const int Id = 1,
            Space = 0x20;
        readonly WheelOptions options;
        readonly IPointer pointer;
        readonly WinEvents fronts;
        readonly IntPtr buffer = Marshal.AllocHGlobal(64);
        bool registered;
        public event Action Tools = delegate { },
            Convert = delegate { },
            Escape = delegate { };

        public Shortcuts(WheelOptions options, IPointer pointer)
        {
            this.pointer = pointer;
            this.options = options;
            CreateHandle(new CreateParams { Caption = "Winfy Atalhos" });
            if (options.Convert)
            {
                var keys = new[]
                {
                    new Device
                    {
                        Page = 1,
                        Usage = 6,
                        Flags = 0x100,
                        Window = Handle,
                    },
                }; // recebe mesmo sem estar na frente
                if (!RegisterRawInputDevices(keys, 1, Marshal.SizeOf(typeof(Device))))
                    throw new System.ComponentModel.Win32Exception();
            }
            if (!options.Tools)
                return;
            if (!options.InEditors)
                fronts = new WinEvents(w => Check()).Watch(WinEvents.Foreground);
            Check();
        }

        /// <summary>Liga ou desliga o atalho conforme o programa na frente.</summary>
        public void Check()
        {
            if (!options.Tools)
                return;
            bool want = options.InEditors || options.Allows(Program());
            if (want == registered)
                return;
            if (want)
            {
                registered = RegisterHotKey(
                    Handle,
                    Id,
                    0x4000
                        | (
                            options.Shortcut == "ctrlshift" ? 6
                            : options.Shortcut == "ctrlalt" ? 3
                            : 2
                        ),
                    Space
                );
            }
            else
            {
                UnregisterHotKey(Handle, Id);
                registered = false;
            }
        }

        static string Program()
        {
            uint id;
            GetWindowThreadProcessId(GetForegroundWindow(), out id);
            try
            {
                using (var p = Process.GetProcessById((int)id))
                    return p.ProcessName;
            }
            catch (ArgumentException)
            {
                return "";
            }
            catch (InvalidOperationException)
            {
                return "";
            }
        }

        protected override void WndProc(ref Message m)
        {
            if (m.Msg == 0x312)
            {
                Tools();
                return;
            }
            if (m.Msg == 0xFF)
            {
                int size = 64;
                if (
                    GetRawInputData(m.LParam, 0x10000003, buffer, ref size, 24) > 0
                    && Marshal.ReadInt32(buffer) == 1
                    && (Marshal.ReadInt16(buffer, 26) & 1) == 0
                )
                {
                    int key = Marshal.ReadInt16(buffer, 30) & 0xFF;
                    if (key == 0x1B)
                        Escape();
                    else if (pointer.Holding && key == (VkKeyScan(options.Key) & 0xFF))
                        Convert();
                }
            }
            base.WndProc(ref m);
        }

        public void Dispose()
        {
            if (registered)
                UnregisterHotKey(Handle, Id);
            if (fronts != null)
                fronts.Dispose();
            if (options.Convert)
                RegisterRawInputDevices(
                    new[]
                    {
                        new Device
                        {
                            Page = 1,
                            Usage = 6,
                            Flags = 1,
                        },
                    },
                    1,
                    Marshal.SizeOf(typeof(Device))
                );
            DestroyHandle();
            Marshal.FreeHGlobal(buffer);
        }

        [StructLayout(LayoutKind.Sequential)]
        struct Device
        {
            public ushort Page,
                Usage;
            public int Flags;
            public IntPtr Window;
        }

        [DllImport("user32.dll", SetLastError = true)]
        static extern bool RegisterRawInputDevices(Device[] devices, int count, int size);

        [DllImport("user32.dll")]
        static extern int GetRawInputData(IntPtr input, int command, IntPtr data, ref int size, int header);

        [DllImport("user32.dll", CharSet = CharSet.Unicode)]
        static extern short VkKeyScan(char c);

        [DllImport("user32.dll")]
        static extern bool RegisterHotKey(IntPtr window, int id, int modifiers, int key);

        [DllImport("user32.dll")]
        static extern bool UnregisterHotKey(IntPtr window, int id);

        [DllImport("user32.dll")]
        static extern IntPtr GetForegroundWindow();

        [DllImport("user32.dll")]
        static extern uint GetWindowThreadProcessId(IntPtr window, out uint process);
    }
}
