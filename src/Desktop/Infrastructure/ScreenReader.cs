using System;
using System.Drawing;
using System.Drawing.Imaging;
using System.Runtime.InteropServices;
using Winfy.Desktop.Application;

namespace Winfy.Desktop.Infrastructure
{
    /// <summary>Lê o que está na tela atrás de uma janela do Winfy, sem ela aparecer na leitura e sem piscar.</summary>
    sealed class ScreenReader : IScreenReader, IScreenPhoto
    {
        const uint Excluded = 0x11;

        public int[] Read(Rectangle area, IntPtr own)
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
                using (var shot = Take(area))
                {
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

        public Bitmap Take(Rectangle area)
        {
            var shot = new Bitmap(area.Width, area.Height, PixelFormat.Format32bppRgb);
            try
            {
                using (var g = Graphics.FromImage(shot))
                    g.CopyFromScreen(area.Location, Point.Empty, area.Size);
                return shot;
            }
            catch
            {
                shot.Dispose();
                throw;
            }
        }

        [DllImport("user32.dll")]
        static extern bool SetWindowDisplayAffinity(IntPtr window, uint affinity);

        [DllImport("dwmapi.dll")]
        static extern int DwmFlush();
    }
}
