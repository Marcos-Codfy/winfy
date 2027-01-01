using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Threading;
using Winfy.Common;
using Winfy.Tray.Application;
using Winfy.Tray.Infrastructure;
using Winfy.Tray.Presentation;
using Winfy.Wheel.Application;
using Winfy.Wheel.Domain;
using Winfy.Wheel.Infrastructure;
using Winfy.Wheel.Presentation;

namespace Winfy.Wheel.Tests
{
    /// <summary>Converte arquivos de verdade em uma pasta de teste e regras de formato, nome e fila.</summary>
    static class ConvertTests
    {
        static int ok,
            bad;

        public static void Check(string name, bool pass, object seen = null)
        {
            if (pass)
                ok++;
            else
            {
                bad++;
                Console.WriteLine("FALHOU " + name + " -> " + seen);
            }
        }

        [STAThread]
        static int Main(string[] a)
        {
            if (a.Length == 2 && a[0] == "--ao-vivo")
                return Live(a[1]);
            if (a.Length == 1 && a[0] == "--telas")
                return Screens();
            Rules();
            Drops();
            Queue();
            Finder();
            if (a.Length == 2)
                Files(a[0], a[1]);
            Console.WriteLine(ok + " ok, " + bad + " falhas");
            return bad;
        }

        static void Finder()
        {
            string root = Path.Combine(Path.GetTempPath(), "winfy-ffmpeg-" + Guid.NewGuid().ToString("N")),
                first = Path.Combine(root, "a"),
                second = Path.Combine(root, "b");
            Directory.CreateDirectory(first);
            Directory.CreateDirectory(second);
            try
            {
                var folders = new[] { "", " ", "<|>", Path.Combine(root, "sumiu"), first, "\"" + second + "\"" };
                Check("sem FFmpeg em nenhuma pasta", FfmpegFinder.In(folders) == null);
                File.WriteAllText(Path.Combine(second, "ffmpeg.exe"), "");
                Check("acha em pasta escrita entre aspas", FfmpegFinder.In(folders) == Path.Combine(second, "ffmpeg.exe"));
                File.WriteAllText(Path.Combine(first, "ffmpeg.exe"), "");
                Check("a primeira pasta vence", FfmpegFinder.In(folders) == Path.Combine(first, "ffmpeg.exe"));
            }
            finally
            {
                Directory.Delete(root, true);
            }
            string message = null;
            try
            {
                new FfmpegConverter(() => null).Convert(@"C:\q\a.mp4", "mp3", @"C:\q\a.mp3", r => { }, CancellationToken.None);
            }
            catch (FileNotFoundException ex)
            {
                message = ex.Message;
            }
            Check("sem FFmpeg, explica o que falta", message == FfmpegFinder.Missing, message);
        }

        /// <summary>Só as roletas, sem a barra, para testar com o mouse de verdade. Fecha quando o arquivo de aparência sai da pasta.</summary>
        static int Live(string folder)
        {
            SetProcessDpiAwarenessContext(new IntPtr(-4));
            var host = new WheelHost(folder, new WatchedFolder(folder), ex =>
                File.AppendAllText(Path.Combine(folder, "erros.log"), ex + "\r\n")
            );
            var loop = new System.Windows.Forms.ApplicationContext();
            var t = new System.Windows.Forms.Timer { Interval = 500 };
            t.Tick += delegate
            {
                if (File.Exists(WheelModule.File(folder)))
                    host.Refresh();
                else
                {
                    host.Dispose();
                    loop.ExitThread();
                }
            };
            t.Start();
            System.Windows.Forms.Application.Run(loop);
            return 0;
        }

        [System.Runtime.InteropServices.DllImport("user32.dll")]
        static extern bool SetProcessDpiAwarenessContext(IntPtr value);

        sealed class Notes : IClipboard, ISay
        {
            public string Text;

            public void Put(string text)
            {
                Text = text;
            }

            public void Say(string title, string detail)
            {
                Console.WriteLine("aviso: " + title + " | " + detail);
            }
        }

        static void Spin(int ms)
        {
            var w = System.Diagnostics.Stopwatch.StartNew();
            while (w.ElapsedMilliseconds < ms)
            {
                System.Windows.Forms.Application.DoEvents();
                System.Threading.Thread.Sleep(10);
            }
        }

        /// <summary>Copiar texto e conta-gotas numa janela de teste, sem tocar no mouse nem na área de transferência.</summary>
        static int Screens()
        {
            SetProcessDpiAwarenessContext(new IntPtr(-4));
            var form = new System.Windows.Forms.Form
            {
                FormBorderStyle = System.Windows.Forms.FormBorderStyle.None,
                StartPosition = System.Windows.Forms.FormStartPosition.Manual,
                Bounds = new System.Drawing.Rectangle(300, 200, 700, 240),
                TopMost = true,
                ShowInTaskbar = false,
                BackColor = System.Drawing.Color.White,
            };
            form.Paint += (o, e) =>
            {
                e.Graphics.DrawString(
                    "Ação rápida: três maçãs",
                    new System.Drawing.Font("Segoe UI", 34, System.Drawing.GraphicsUnit.Pixel),
                    System.Drawing.Brushes.Black,
                    20,
                    30
                );
                using (var b = new System.Drawing.SolidBrush(System.Drawing.Color.FromArgb(0x7B, 0x2C, 0xBF)))
                    e.Graphics.FillRectangle(b, 0, 120, 700, 120);
            };
            form.Show();
            Spin(400);
            var notes = new Notes();
            var run = new Runner(ex => Check("sem erro", false, ex), "teste");
            var all = System.Windows.Forms.SystemInformation.VirtualScreen;
            Func<IntPtr> picker = () => FindWindow(null, "Winfy Seleção");
            Action<int, int, int, int> send = (m, w, x, y) =>
            {
                SendMessage(picker(), m, (IntPtr)w, (IntPtr)((y - all.Y) << 16 | (x - all.X) & 0xFFFF));
                Spin(60);
            };
            using (var pick = new ScreenPicker(new Winfy.Desktop.Infrastructure.ScreenReader()))
            {
                new TextTool(pick, notes, run).Use(IntPtr.Zero, notes);
                Spin(300);
                send(0x201, 1, 310, 215);
                send(0x200, 1, 980, 300);
                send(0x202, 0, 980, 300);
                for (int i = 0; i < 40 && notes.Text == null; i++)
                    Spin(100);
                Check("copia o texto marcado, com acentos", notes.Text == "Ação rápida: três maçãs", notes.Text);
                Check("seleção fecha", picker() == IntPtr.Zero);
                var color = new ColorTool(pick, notes);
                color.Use(IntPtr.Zero, notes);
                Spin(300);
                send(0x200, 0, 650, 380);
                send(0x202, 0, 650, 380);
                Check("copia a cor sob o ponteiro", notes.Text == "#7B2CBF", notes.Text);
                notes.Text = null;
                color.Use(IntPtr.Zero, notes);
                Spin(200);
                SendMessage(picker(), 0x100, (IntPtr)0x1B, IntPtr.Zero);
                Spin(200);
                Check("Esc cancela sem copiar", notes.Text == null && picker() == IntPtr.Zero);
            }
            using (var pin = new PinTool())
            {
                form.TopMost = false;
                Spin(100);
                Func<bool> top = () => (GetWindowLong(form.Handle, -20) & 8) != 0;
                pin.Use(form.Handle, notes);
                Check("fixa a janela", top());
                pin.Use(form.Handle, notes);
                Check("solta a janela", !top());
                pin.Use(form.Handle, notes);
                pin.Dispose();
                Check("ao desligar, solta sozinho", !top());
            }
            form.Dispose();
            run.Dispose();
            Console.WriteLine(ok + " ok, " + bad + " falhas");
            return bad;
        }

        [System.Runtime.InteropServices.DllImport("user32.dll", CharSet = System.Runtime.InteropServices.CharSet.Unicode)]
        static extern IntPtr FindWindow(string type, string title);

        [System.Runtime.InteropServices.DllImport("user32.dll")]
        static extern IntPtr SendMessage(IntPtr window, int message, IntPtr w, IntPtr l);

        [System.Runtime.InteropServices.DllImport("user32.dll")]
        static extern int GetWindowLong(IntPtr window, int index);

        static void Rules()
        {
            foreach (string e in new[] { "mp4", "mov", "gif", "mp3", "wav", "png", "jpg", "jpeg", "pdf", "docx" })
            {
                var f = Formats.For(@"C:\a\x." + e);
                Check(
                    e + ": tem conversões e nunca a que ele já é",
                    f.Length > 1 && f.All(x => x.Id != e),
                    string.Join(",", f.Select(x => x.Id))
                );
            }
            Check("jpeg não oferece jpg", Formats.For("a.jpeg").All(x => x.Id != "jpg"));
            Check("maiúsculas valem", Formats.KindOf(@"C:\FOTO.PNG") == FileKind.Image);
            Check("programa e arquivo sem extensão não têm conversão", Formats.For("a.exe").Length == 0 && Formats.For("leia").Length == 0);
            Check(
                "MP3 para WAV avisa que não recupera",
                Formats.For("a.mp3").First(x => x.Id == "wav").Note.Contains("MP3")
                    && !Formats.For("a.flac").First(x => x.Id == "wav").Note.Contains("recupera")
            );
            Check(
                "nome novo não apaga nada",
                Formats.NewName(@"C:\p\a.b.mov", "mp4", p => p == @"C:\p\a.b.mp4" || p == @"C:\p\a.b (2).mp4") == @"C:\p\a.b (3).mp4"
            );
            Check(
                "vários arquivos: só os do tipo do primeiro",
                Formats.Together(new[] { "x.exe", "a.png", "b.mp3", "c.jpg" }).SequenceEqual(new[] { "a.png", "c.jpg" })
            );
            foreach (int n in new[] { 3, 5, 6, 7, 8 })
                for (int i = 0; i < n; i++)
                {
                    var c = Bubbles.Center(i, n);
                    Check(
                        "gota " + i + " de " + n + " responde no próprio lugar",
                        Bubbles.At(c.X, c.Y, n) == i && Bubbles.At(c.X * 1.5, c.Y * 1.5, n) == i && Bubbles.At(c.X * .3, c.Y * .3, n) == -1
                    );
                    var d = Bubbles.Center((i + 1) % n, n);
                    Check("gotas não se tocam", Math.Sqrt(Math.Pow(c.X - d.X, 2) + Math.Pow(c.Y - d.Y, 2)) > 2 * Bubbles.Radius + 4);
                }
            var screen = new System.Drawing.Rectangle(-1920, 0, 1920, 1080);
            foreach (
                var p in new[]
                {
                    new System.Drawing.Point(-1920, 0),
                    new System.Drawing.Point(-1, 1079),
                    new System.Drawing.Point(-900, 500),
                }
            )
            {
                var c = Bubbles.Fit(p, screen, 1.25);
                Check("cabe na tela", c.X - 240 >= screen.Left && c.X + 240 <= screen.Right && c.Y - 240 >= 0 && c.Y + 240 <= 1080, c);
            }
            var m = MediaInfo.Parse(
                "  Duration: 01:02:03.50, start\n  Stream #0:0[0x1](und): Video: h264 (High) (avc1 / 0x31637661), yuv420p(tv, bt709), 1920x1080\n  Stream #0:1: Audio: aac (LC), 48000 Hz, stereo, fltp\n  Stream #0:2: Video: mjpeg, yuvj420p, 300x300 (attached pic)\n"
            );
            Check(
                "lê duração, vídeo, áudio e capa",
                m.Seconds == 3723.5 && m.Video == "h264" && m.Pixels == "yuv420p" && m.Audio == "aac" && m.Cover && !m.Alpha,
                m.Seconds + m.Video + m.Pixels + m.Audio
            );
            Check(
                "H.264 vai para MP4 sem perder nada",
                FfmpegRecipe.For("mp4", m, false)[0].Contains("-c:v copy") && FfmpegRecipe.For("mp4", m, false)[0].Contains("-c:a copy")
            );
            Check("vídeo sem áudio não vira MP3", Fails(() => FfmpegRecipe.For("mp3", new MediaInfo { Video = "h264" }, false)));
        }

        // Entrega um arquivo como o Windows faz ao arrastar, sem mouse.
        static void Drops()
        {
            using (var form = new System.Windows.Forms.Form())
            {
                bool inside = true;
                string[] got = null;
                int dropped = 0;
                using (var d = new FileDrop(form.Handle) { Over = p => inside })
                {
                    d.Entered += f => got = f;
                    d.Dropped += p => dropped++;
                    var t = (IFileTarget)d;
                    var data = new System.Windows.Forms.DataObject();
                    var list = new System.Collections.Specialized.StringCollection();
                    list.Add(@"C:\Windows\win.ini");
                    data.SetFileDropList(list);
                    int effect = 7;
                    t.DragEnter(data, 1, new System.Drawing.Point(5, 5), ref effect);
                    Check(
                        "lê o arquivo arrastado e oferece copiar",
                        got != null && got.Length == 1 && got[0] == @"C:\Windows\win.ini" && effect == 1,
                        effect
                    );
                    effect = 2;
                    t.DragOver(1, new System.Drawing.Point(5, 5), ref effect);
                    Check("quem só deixa mover não é atendido", effect == 0, effect);
                    inside = false;
                    effect = 7;
                    t.DragOver(1, new System.Drawing.Point(5, 5), ref effect);
                    Check("no meio, soltar cancela", effect == 0, effect);
                    inside = true;
                    effect = 7;
                    t.Drop(data, 0, new System.Drawing.Point(5, 5), ref effect);
                    Check("nunca devolve mover", dropped == 1 && effect == 1, effect);
                    effect = 7;
                    t.DragEnter(new System.Windows.Forms.DataObject("texto"), 1, new System.Drawing.Point(5, 5), ref effect);
                    Check("texto arrastado não é arquivo", got.Length == 0);
                }
            }
            var o = WheelOptions.Read("tint=000\nwheel.convert=1\nwheel.tools=0\nwheel.key='\nwheel.shortcut=ctrlalt\nwheel.editors=0");
            Check(
                "lê as opções gravadas",
                o.Convert && !o.Tools && o.Key == '\'' && o.Shortcut == "ctrlalt" && !o.Allows("Code") && o.Allows("brave")
            );
            Check(
                "arquivo antigo, sem opções, não liga nada",
                !WheelOptions.Read("tint=000").Convert && !WheelOptions.Read("tint=000").Tools
            );
        }

        static bool Fails(Action a)
        {
            try
            {
                a();
                return false;
            }
            catch (InvalidOperationException)
            {
                return true;
            }
        }

        // ---- fila ----
        sealed class Now : IRunner
        {
            readonly object gate = new object();

            public void Work(string key, Action w)
            {
                w();
            }

            public void Screen(Action w)
            {
                lock (gate)
                    w();
            }

            public int Now_;
            int IRunner.Now
            {
                get { return Environment.TickCount; }
            }
        }

        sealed class Slow : IConverter
        {
            public bool Handles(FileKind k, string f)
            {
                return true;
            }

            public string[] Convert(string s, string f, string t, Action<double> p, CancellationToken stop)
            {
                if (s.Contains("ruim"))
                    throw new InvalidOperationException("danificado");
                for (int i = 0; i < 20; i++)
                {
                    Thread.Sleep(5);
                    stop.ThrowIfCancellationRequested();
                    p(i / 20.0);
                }
                return new[] { t };
            }
        }

        sealed class Bin : IBin
        {
            public List<string> Thrown = new List<string>();

            public void Throw(string p)
            {
                Thrown.Add(p);
            }
        }

        static void Queue()
        {
            var bin = new Bin();
            var s = new ConvertService(new IConverter[] { new Slow() }, bin, new Now());
            var seen = new List<ConvertStatus>();
            s.Changed += x =>
            {
                lock (seen)
                    seen.Add(x);
            };
            var gif = Formats.For("a.mp4").First(x => x.Id == "gif");
            Action wait = () =>
            {
                for (int i = 0; i < 400 && s.Busy; i++)
                    Thread.Sleep(5);
            };
            s.Add(new[] { @"C:\q\a.mp4", @"C:\q\ruim.mp4" }, gif);
            wait();
            Check(
                "um falha, o outro fica pronto",
                seen.Last().Stage == ConvertStage.Done && seen.Last().Detail.Contains("1 não"),
                seen.Last().Title
            );
            Check(
                "andamento só cresce",
                seen.Where(x => x.Stage == ConvertStage.Working)
                    .Select(x => x.Ratio)
                    .Zip(seen.Where(x => x.Stage == ConvertStage.Working).Skip(1).Select(x => x.Ratio), (x, y) => y >= x)
                    .All(x => x)
            );
            s.Undo();
            s.Undo();
            Check(
                "desfazer tira só o arquivo criado, uma vez",
                bin.Thrown.Count == 1 && bin.Thrown[0] == @"C:\q\a.gif",
                string.Join(",", bin.Thrown)
            );
            seen.Clear();
            s.Add(new[] { @"C:\q\a.mp4" }, gif);
            s.Add(new[] { @"C:\q\b.mp4" }, gif);
            Thread.Sleep(20);
            s.Cancel();
            wait();
            Check(
                "cancelar para a atual e a fila",
                seen.Last().Stage == ConvertStage.Cancelled && !seen.Any(x => x.Title.Contains("b.mp4"))
            );
            s.Undo();
            Check("cancelada não tem o que desfazer", bin.Thrown.Count == 1);
            s.Add(new[] { @"C:\q\ruim.mp4" }, gif);
            wait();
            Check("falha diz o motivo", seen.Last().Stage == ConvertStage.Failed && seen.Last().Detail == "danificado");
            seen.Clear();
            s.Add(new[] { @"C:\q\a.exe" }, gif);
            Check("arquivo sem conversão é ignorado", seen.Count == 0 && !s.Busy);
        }

        // ---- arquivos de verdade ----
        static void Files(string ffmpeg, string folder)
        {
            var ff = new FfmpegConverter(() => ffmpeg);
            var all = new IConverter[] { new ImagePdfConverter(ff), new PdfConverter(), new WordConverter(), ff };
            foreach (
                string file in Directory
                    .GetFiles(folder)
                    .Where(f => Formats.KindOf(f) != FileKind.None && !Path.GetFileName(f).StartsWith("saida"))
                    .ToArray()
            )
            {
                string before = Hash(file);
                foreach (var f in Formats.For(file))
                {
                    var clock = System.Diagnostics.Stopwatch.StartNew();
                    string note = "";
                    try
                    {
                        var made = all.First(c => c.Handles(Formats.KindOf(file), f.Id))
                            .Convert(
                                file,
                                f.Id,
                                Formats.NewName(file, f.Id, p => File.Exists(p) || Directory.Exists(p)),
                                r => { },
                                CancellationToken.None
                            );
                        bool good =
                            made.Length > 0
                            && made.All(p => Directory.Exists(p) ? Directory.GetFiles(p).Length > 0 : new FileInfo(p).Length > 0);
                        Check(Path.GetFileName(file) + " -> " + f.Id, good);
                        note = string.Join(
                            ", ",
                            made.Select(p => Path.GetFileName(p) + (File.Exists(p) ? " " + new FileInfo(p).Length / 1024 + " KB" : "/"))
                        );
                        foreach (string p in made)
                        {
                            string to = Path.Combine(folder, "saida", Path.GetFileName(file) + "--" + f.Id + "--" + Path.GetFileName(p));
                            Directory.CreateDirectory(Path.GetDirectoryName(to));
                            if (File.Exists(p))
                                File.Move(p, to);
                            else
                                Directory.Move(p, to);
                        }
                    }
                    catch (Exception ex)
                    {
                        note = ex.Message;
                        Check(
                            Path.GetFileName(file) + " -> " + f.Id,
                            file.Contains("mudo") && ex.Message.Contains("não tem áudio")
                                || file.Contains("foto.pdf") && ex.Message.Contains("Nenhum texto"),
                            ex.Message
                        );
                    }
                    Console.WriteLine("  " + Path.GetFileName(file) + " -> " + f.Id + ": " + clock.ElapsedMilliseconds + " ms " + note);
                }
                Check("original intacto: " + Path.GetFileName(file), Hash(file) == before);
            }
            Check("nenhum arquivo provisório sobrou", !Directory.GetFiles(folder, "~winfy*").Any());
        }

        static string Hash(string f)
        {
            using (var h = SHA256.Create())
                return BitConverter.ToString(h.ComputeHash(File.ReadAllBytes(f)));
        }
    }
}
