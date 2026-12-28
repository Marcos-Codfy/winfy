using System;
using System.Runtime.InteropServices;
using Winfy.Wheel.Application;

namespace Winfy.Wheel.Infrastructure
{
    /// <summary>Histórico do que foi copiado (Win + V), que só abre pelo teclado.</summary>
    sealed class HistoryTool : Tool
    {
        const byte Win = 0x5B,
            V = 0x56;

        public HistoryTool()
            : base("clipboard", "Copiados") { }

        public override string Note
        {
            get { return "O que você copiou antes"; }
        }

        public override void Use(IntPtr front, ISay say)
        {
            foreach (byte held in new byte[] { 0x11, 0x12 })
                if (GetAsyncKeyState(held) < 0)
                    Send(held, 2); // o Ctrl do atalho pode ainda estar apertado
            Send(Win, 0);
            bool heard = GetAsyncKeyState(Win) < 0;
            Send(V, 0);
            Send(V, 2);
            Send(Win, 2);
            if (!heard)
                say.Say("Aperte Win + V", "Este programa está como administrador"); // o Windows não aceita teclas enviadas a ele
        }

        static void Send(byte key, int flags)
        {
            keybd_event(key, (byte)MapVirtualKey(key, 0), flags | (key == Win ? 1 : 0), UIntPtr.Zero);
        }

        [DllImport("user32.dll")]
        static extern uint MapVirtualKey(uint code, uint kind);

        [DllImport("user32.dll")]
        static extern short GetAsyncKeyState(int key);

        [DllImport("user32.dll")]
        static extern void keybd_event(byte key, byte scan, int flags, UIntPtr extra);
    }
}
