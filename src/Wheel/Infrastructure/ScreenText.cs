using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Linq;
using System.Runtime.InteropServices;
using Windows.Graphics.Imaging;
using Windows.Media.Ocr;
using Windows.Storage.Streams;

namespace Winfy.Wheel.Infrastructure
{
    /// <summary>Texto dentro de uma imagem, lido pelo reconhecimento de texto do Windows. Nada sai do computador.</summary>
    static class ScreenText
    {
        public static string Read(Bitmap image)
        {
            var engine = OcrEngine.TryCreateFromUserProfileLanguages();
            if (engine == null)
                throw new InvalidOperationException("O Windows não tem leitura de texto para o seu idioma.");
            // Letra pequena é lida melhor ampliada.
            double k = Math.Min(
                image.Height < 1200 && image.Width < 2000 ? 2 : 1,
                OcrEngine.MaxImageDimension / (double)Math.Max(image.Width, image.Height)
            );
            int w = Math.Max(48, (int)(image.Width * k)),
                h = Math.Max(48, (int)(image.Height * k));
            var bytes = new byte[w * h * 4];
            using (var big = new Bitmap(w, h, PixelFormat.Format32bppPArgb))
            {
                using (var g = Graphics.FromImage(big))
                {
                    g.Clear(image.GetPixel(0, 0));
                    g.InterpolationMode = InterpolationMode.HighQualityBicubic;
                    g.DrawImage(image, 0, 0, (float)(image.Width * k), (float)(image.Height * k));
                }
                var data = big.LockBits(new Rectangle(0, 0, w, h), ImageLockMode.ReadOnly, PixelFormat.Format32bppPArgb);
                Marshal.Copy(data.Scan0, bytes, 0, bytes.Length);
                big.UnlockBits(data);
            }
            using (var writer = new DataWriter())
            {
                writer.WriteBytes(bytes);
                using (
                    var picture = SoftwareBitmap.CreateCopyFromBuffer(
                        writer.DetachBuffer(),
                        BitmapPixelFormat.Bgra8,
                        w,
                        h,
                        BitmapAlphaMode.Premultiplied
                    )
                )
                    return string.Join("\r\n", Wait.For(engine.RecognizeAsync(picture)).Lines.Select(l => l.Text));
            }
        }
    }
}
