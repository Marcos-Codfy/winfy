using System;
using System.Collections.Generic;
using System.Drawing;
using System.Globalization;
using System.IO;
using System.Text;
using System.Threading;
using Winfy.Wheel.Application;
using Winfy.Wheel.Domain;

namespace Winfy.Wheel.Infrastructure
{
    /// <summary>Uma imagem em uma página de PDF do tamanho dela, sem programa extra: o PDF guarda o JPG como ele é.</summary>
    sealed class ImagePdfConverter : IConverter
    {
        readonly IConverter pictures;

        /// <param name="pictures">Quem transforma qualquer imagem em JPG.</param>
        public ImagePdfConverter(IConverter pictures)
        {
            this.pictures = pictures;
        }

        public bool Handles(FileKind kind, string format)
        {
            return kind == FileKind.Image && format == "pdf";
        }

        public string[] Convert(string source, string format, string target, Action<double> progress, CancellationToken stop)
        {
            string e = Formats.Extension(source);
            bool ready = e == "jpg" || e == "jpeg";
            string jpg = ready ? source : pictures.Convert(source, "jpg", Path.ChangeExtension(target, ".jpg"), progress, stop)[0];
            try
            {
                byte[] page = Page(File.ReadAllBytes(jpg));
                File.WriteAllBytes(target, page);
            }
            finally
            {
                if (!ready)
                    File.Delete(jpg);
            }
            return new[] { target };
        }

        static byte[] Page(byte[] jpg)
        {
            int w,
                h,
                turn = 1;
            string colors;
            using (var ms = new MemoryStream(jpg))
            using (var image = Image.FromStream(ms, false, false))
            {
                w = image.Width;
                h = image.Height;
                var flags = (System.Drawing.Imaging.ImageFlags)image.Flags;
                colors =
                    (flags & System.Drawing.Imaging.ImageFlags.ColorSpaceGray) != 0 ? "/DeviceGray"
                    : (flags & (System.Drawing.Imaging.ImageFlags.ColorSpaceCmyk | System.Drawing.Imaging.ImageFlags.ColorSpaceYcck)) != 0
                        ? "/DeviceCMYK /Decode [1 0 1 0 1 0 1 0]"
                    : "/DeviceRGB";
                if (Array.IndexOf(image.PropertyIdList, 0x112) >= 0)
                    turn = BitConverter.ToUInt16(image.GetPropertyItem(0x112).Value, 0); // foto de celular deitada
            }
            int rotate =
                turn == 3 ? 180
                : turn == 6 ? 90
                : turn == 8 ? 270
                : 0;
            double k = Math.Min(.75, 14000.0 / Math.Max(w, h)); // 96 pontos por polegada; o PDF tem tamanho máximo
            string pw = (w * k).ToString("0.##", CultureInfo.InvariantCulture),
                ph = (h * k).ToString("0.##", CultureInfo.InvariantCulture),
                draw = "q " + pw + " 0 0 " + ph + " 0 0 cm /I Do Q";
            using (var o = new MemoryStream())
            {
                var at = new List<long>();
                Action<string> put = s =>
                {
                    var b = Encoding.ASCII.GetBytes(s);
                    o.Write(b, 0, b.Length);
                };
                put("%PDF-1.4\n");
                Action<string> item = s =>
                {
                    at.Add(o.Position);
                    put(at.Count + " 0 obj\n" + s);
                };
                item("<</Type/Catalog/Pages 2 0 R>>\nendobj\n");
                item("<</Type/Pages/Kids[3 0 R]/Count 1>>\nendobj\n");
                item(
                    "<</Type/Page/Parent 2 0 R/MediaBox[0 0 "
                        + pw
                        + " "
                        + ph
                        + "]/Rotate "
                        + rotate
                        + "/Resources<</XObject<</I 4 0 R>>>>/Contents 5 0 R>>\nendobj\n"
                );
                item(
                    "<</Type/XObject/Subtype/Image/Width "
                        + w
                        + "/Height "
                        + h
                        + "/ColorSpace "
                        + colors
                        + "/BitsPerComponent 8/Filter/DCTDecode/Length "
                        + jpg.Length
                        + ">>\nstream\n"
                );
                o.Write(jpg, 0, jpg.Length);
                put("\nendstream\nendobj\n");
                item("<</Length " + draw.Length + ">>\nstream\n" + draw + "\nendstream\nendobj\n");
                long table = o.Position;
                put("xref\n0 6\n0000000000 65535 f \n");
                foreach (long p in at)
                    put(p.ToString("0000000000") + " 00000 n \n");
                put("trailer<</Size 6/Root 1 0 R>>\nstartxref\n" + table + "\n%%EOF\n");
                return o.ToArray();
            }
        }
    }
}
