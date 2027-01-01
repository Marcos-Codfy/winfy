using System;
using System.Runtime.InteropServices;
using Winfy.Tray.Application;

namespace Winfy.Tray.Infrastructure
{
    /// <summary>As teclas de música do teclado, para programas que não se apresentam ao Windows como tocador.</summary>
    sealed class MediaKeyboard : IMediaKeys
    {
        const int Extended = 1,
            Up = 2;

        public void Press(MediaKey key)
        {
            byte code =
                key == MediaKey.PlayPause ? (byte)0xB3
                : key == MediaKey.Next ? (byte)0xB0
                : (byte)0xB1;
            keybd_event(code, 0, Extended, UIntPtr.Zero);
            keybd_event(code, 0, Extended | Up, UIntPtr.Zero);
        }

        [DllImport("user32.dll")]
        static extern void keybd_event(byte key, byte scan, int flags, UIntPtr extra);
    }
}
