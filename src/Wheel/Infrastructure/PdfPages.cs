using System;
using System.Drawing;
using System.Drawing.Imaging;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading;
using Windows.Data.Pdf;
using Windows.Foundation;
using Windows.Storage;
using Windows.Storage.Streams;
using Winfy.Wheel.Application;
using Winfy.Wheel.Domain;

namespace Winfy.Wheel.Infrastructure
{
    /// <summary>Páginas de um PDF em imagem de 300 pontos por polegada, ou em texto. Usa o leitor de PDF do próprio Windows.</summary>
    sealed class PdfConverter : IConverter
    {
        const double Dpi = 300;
        const uint Largest = 8000;

        public bool Handles(FileKind kind, string format)
        {
            return kind == FileKind.Pdf;
        }

        public string[] Convert(string source, string format, string target, Action<double> progress, CancellationToken stop)
        {
            var pdf = Open(source);
            int count = (int)pdf.PageCount;
            if (count == 0)
                throw new InvalidOperationException("O PDF não tem páginas.");
            if (format == "txt")
                return Text(pdf, target, progress, stop);
            // Mais de uma página: vão para uma pasta, para não espalhar imagens.
            string folder = count == 1 ? null : Formats.NewName(source, "", p => File.Exists(p) || Directory.Exists(p));
            if (folder != null)
                Directory.CreateDirectory(folder);
            try
            {
                for (int i = 0; i < count; i++)
                {
                    stop.ThrowIfCancellationRequested();
                    string file =
                        folder == null
                            ? target
                            : Path.Combine(folder, "página " + (i + 1).ToString(new string('0', count.ToString().Length)) + "." + format);
                    var png = Render(pdf, (uint)i);
                    if (format == "png")
                        File.WriteAllBytes(file, png);
                    else
                        using (var ms = new MemoryStream(png))
                        using (var image = Image.FromStream(ms))
                            Jpeg.Save(image, file, 95);
                    progress((i + 1.0) / count);
                }
            }
            catch
            {
                if (folder != null)
                    Directory.Delete(folder, true);
                else
                    File.Delete(target);
                throw;
            }
            return new[] { folder ?? target };
        }

        static string[] Text(PdfDocument pdf, string target, Action<double> progress, CancellationToken stop)
        {
            var all = new StringBuilder();
            for (uint i = 0; i < pdf.PageCount; i++)
            {
                stop.ThrowIfCancellationRequested();
                using (var ms = new MemoryStream(Render(pdf, i)))
                using (var image = new Bitmap(ms))
                    all.AppendLine(ScreenText.Read(image)).AppendLine();
                progress((i + 1.0) / pdf.PageCount);
            }
            if (all.ToString().Trim() == "")
                throw new InvalidOperationException("Nenhum texto foi encontrado no PDF.");
            File.WriteAllText(target, all.ToString().Trim() + "\r\n", new UTF8Encoding(true));
            return new[] { target };
        }

        static PdfDocument Open(string source)
        {
            try
            {
                return Wait.For(PdfDocument.LoadFromFileAsync(Wait.For(StorageFile.GetFileFromPathAsync(source))));
            }
            catch (Exception ex)
            {
                if (ex.HResult == unchecked((int)0x8007052B))
                    throw new InvalidOperationException("O PDF tem senha.");
                throw new InvalidOperationException("O Windows não conseguiu abrir o PDF.");
            }
        }

        static byte[] Render(PdfDocument pdf, uint index)
        {
            using (var page = pdf.GetPage(index))
            using (var stream = new InMemoryRandomAccessStream())
            {
                double k = Math.Min(Dpi / 96, Largest / Math.Max(page.Size.Width, page.Size.Height));
                Wait.For(
                    page.RenderToStreamAsync(
                        stream,
                        new PdfPageRenderOptions
                        {
                            DestinationWidth = (uint)Math.Round(page.Size.Width * k),
                            DestinationHeight = (uint)Math.Round(page.Size.Height * k),
                        }
                    )
                );
                using (var reader = new DataReader(stream.GetInputStreamAt(0)))
                {
                    var load = reader.LoadAsync((uint)stream.Size);
                    while (load.Status == AsyncStatus.Started)
                        Thread.Sleep(2);
                    var bytes = new byte[load.GetResults()];
                    reader.ReadBytes(bytes);
                    return bytes;
                }
            }
        }
    }

    static class Wait
    {
        /// <summary>Espera uma operação longa do Windows, fora da linha da tela.</summary>
        public static T For<T>(IAsyncOperation<T> work)
        {
            while (work.Status == AsyncStatus.Started)
                Thread.Sleep(2);
            if (work.Status == AsyncStatus.Error)
                throw work.ErrorCode;
            return work.GetResults();
        }

        public static void For(IAsyncAction work)
        {
            while (work.Status == AsyncStatus.Started)
                Thread.Sleep(2);
            if (work.Status == AsyncStatus.Error)
                throw work.ErrorCode;
            work.GetResults();
        }
    }

    static class Jpeg
    {
        public static void Save(Image image, string file, long quality)
        {
            using (var options = new EncoderParameters(1))
            {
                options.Param[0] = new EncoderParameter(Encoder(), quality);
                image.Save(file, ImageCodecInfo.GetImageEncoders().First(c => c.MimeType == "image/jpeg"), options);
            }
        }

        static System.Drawing.Imaging.Encoder Encoder()
        {
            return System.Drawing.Imaging.Encoder.Quality;
        }
    }
}
