using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;

namespace Winfy.Desktop.Infrastructure
{
    /// <summary>Avisos do Windows sobre janelas. Chegam na linha de execução que fez a inscrição.</summary>
    sealed class WinEvents : IDisposable
    {
        public const uint Foreground = 3,
            MoveEnd = 0xB,
            Shown = 0x8002,
            Moved = 0x800B;
        const uint SkipOwnProcess = 2;

        delegate void Callback(IntPtr hook, uint kind, IntPtr window, int item, int child, uint thread, uint time);

        readonly Callback callback; // guardado para o coletor de lixo não apagar enquanto o Windows usa
        readonly List<IntPtr> hooks = new List<IntPtr>();

        /// <param name="happened">Janela que mudou. Partes de janela, como o cursor de texto, não contam.</param>
        public WinEvents(Action<IntPtr> happened)
        {
            callback = (hook, kind, window, item, child, thread, time) =>
            {
                if (item == 0)
                    happened(window);
            };
        }

        public WinEvents Watch(uint kind)
        {
            hooks.Add(SetWinEventHook(kind, kind, IntPtr.Zero, callback, 0, 0, SkipOwnProcess));
            return this;
        }

        /// <summary>Só as janelas criadas pela mesma linha de execução desta.</summary>
        public WinEvents WatchThreadOf(IntPtr window, uint kind)
        {
            uint process,
                thread = GetWindowThreadProcessId(window, out process);
            hooks.Add(SetWinEventHook(kind, kind, IntPtr.Zero, callback, process, thread, 0));
            return this;
        }

        /// <summary>Só as janelas do programa dono desta.</summary>
        public WinEvents WatchProcessOf(IntPtr window, uint kind)
        {
            uint process;
            GetWindowThreadProcessId(window, out process);
            hooks.Add(SetWinEventHook(kind, kind, IntPtr.Zero, callback, process, 0, SkipOwnProcess));
            return this;
        }

        public void Dispose()
        {
            foreach (var h in hooks)
                UnhookWinEvent(h);
            hooks.Clear();
        }

        [DllImport("user32.dll")]
        static extern IntPtr SetWinEventHook(
            uint first,
            uint last,
            IntPtr module,
            Callback callback,
            uint process,
            uint thread,
            uint flags
        );

        [DllImport("user32.dll")]
        static extern bool UnhookWinEvent(IntPtr hook);

        [DllImport("user32.dll")]
        static extern uint GetWindowThreadProcessId(IntPtr window, out uint process);
    }
}
