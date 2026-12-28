using System;
using System.Drawing;
using System.Drawing.Imaging;
using System.Runtime.InteropServices;

namespace Winfy.Tray.Infrastructure
{
    /// <summary>Lê o que está na tela atrás de uma janela do Winfy, sem ela aparecer na leitura e sem piscar.</summary>
    static class ScreenSampler
    {
        const uint Excluded = 0x11;

        /// <param name="own">Janela a deixar de fora, ou zero se ela ainda não está na tela.</param>
        /// <returns>Pontos em 0xRRGGBB, ou nulo com a tela bloqueada.</returns>
        public static int[] Read(Rectangle area, IntPtr own)
        {
            // A janela volta a aparecer em capturas logo depois: impressões de tela da pessoa continuam completas.
            bool hidden = own != IntPtr.Zero && SetWindowDisplayAffinity(own, Excluded);
            if (own != IntPtr.Zero && !hidden)
                return null;
            try
            {
                if (hidden)
                {
                    DwmFlush();
                    DwmFlush();
                }
                using (var shot = new Bitmap(area.Width, area.Height, PixelFormat.Format32bppRgb))
                {
                    using (var g = Graphics.FromImage(shot))
                        g.CopyFromScreen(area.Location, Point.Empty, area.Size);
                    var data = shot.LockBits(new Rectangle(Point.Empty, area.Size), ImageLockMode.ReadOnly, PixelFormat.Format32bppRgb);
                    var pixels = new int[area.Width * area.Height];
                    Marshal.Copy(data.Scan0, pixels, 0, pixels.Length);
                    shot.UnlockBits(data);
                    return pixels;
                }
            }
            catch (System.ComponentModel.Win32Exception)
            {
                return null;
            }
            finally
            {
                if (hidden)
                    SetWindowDisplayAffinity(own, 0);
            }
        }

        [DllImport("user32.dll")]
        static extern bool SetWindowDisplayAffinity(IntPtr window, uint affinity);

        [DllImport("dwmapi.dll")]
        static extern int DwmFlush();
    }
}
