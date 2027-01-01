using System;
using System.Collections.Generic;
using System.Drawing;
using System.Runtime.InteropServices;
using System.Threading.Tasks;
using Winfy.Tray.Domain;

namespace Winfy.Tray.Presentation
{
    /// <summary>
    /// O vidro pronto: fundo entortado na borda, desfoque, película e sombra. A parte cara é feita uma vez, quando o fundo muda;
    /// a cada quadro só entram o brilho do ponteiro e o filete.
    /// </summary>
    sealed class GlassSheet
    {
        struct Edge
        {
            public int At;
            public float Turn,
                Cover;
        }

        readonly int width,
            height;
        readonly int[] still,
            frame;
        readonly List<Edge> edges = new List<Edge>();
        readonly TrayLook look;
        readonly double k;
        readonly Rectangle[] panes;

        /// <param name="behind">Tela atrás da janela, do mesmo tamanho dela.</param>
        /// <param name="valid">Trecho de "behind" que existe na tela; o resto repete a beirada.</param>
        public GlassSheet(int[] behind, Size size, Rectangle valid, Rectangle[] panes, double radius, TrayLook look, double k, double lift)
        {
            width = size.Width;
            height = size.Height;
            this.look = look;
            this.k = k;
            this.panes = panes;
            still = new int[width * height];
            frame = new int[width * height];
            // Ao trocar de monitor, o trecho lido pode não tocar mais a janela: nesse caso vale ela inteira.
            var whole = new Rectangle(0, 0, width, height);
            valid.Intersect(whole);
            if (valid.Width < 2 || valid.Height < 2)
                valid = whole;
            foreach (var p in panes)
                Shade(p, radius);
            foreach (var p in panes)
                Build(behind, valid, p, Math.Min(radius, p.Height / 2.0), lift);
        }

        // Sombra curta em volta, para o vidro parecer solto do fundo.
        void Shade(Rectangle p, double radius)
        {
            int m = (int)(10 * k);
            Parallel.For(Math.Max(0, p.Top - m), Math.Min(height, p.Bottom + m), y =>
            {
                double nx,
                    ny;
                for (int x = Math.Max(0, p.Left - m); x < Math.Min(width, p.Right + m); x++)
                {
                    double d = GlassLens.Distance(
                        x + .5 - p.Left,
                        y + .5 - p.Top - 2 * k,
                        p.Width,
                        p.Height,
                        Math.Min(radius, p.Height / 2.0),
                        out nx,
                        out ny
                    );
                    double t = Math.Max(0, 1 - Math.Max(0, d) / (m - 2 * k));
                    int a = (int)(.24 * t * t * 255);
                    if (a > (still[y * width + x] >> 24 & 255))
                        still[y * width + x] = a << 24;
                }
            });
        }

        void Build(int[] behind, Rectangle valid, Rectangle p, double radius, double lift)
        {
            int w = p.Width,
                h = p.Height;
            var lens = new int[w * h];
            var far = new float[w * h];
            double depth = Math.Min(h * .42, 20 * k);
            Parallel.For(0, h, y =>
            {
                double nx,
                    ny;
                for (int x = 0; x < w; x++)
                {
                    double d = GlassLens.Distance(x + .5, y + .5, w, h, radius, out nx, out ny);
                    far[y * w + x] = (float)d;
                    if (d <= -depth)
                    {
                        lens[y * w + x] = Point(behind, valid, p.Left + x, p.Top + y);
                        continue;
                    } // miolo: sem distorção
                    double red = GlassLens.Bend(d, depth, (look.Lens + look.Split) * k),
                        green = GlassLens.Bend(d, depth, look.Lens * k),
                        blue = GlassLens.Bend(d, depth, (look.Lens - look.Split) * k);
                    int g = Point(behind, valid, p.Left + x - nx * green, p.Top + y - ny * green);
                    if (look.Split > 0)
                        g =
                            Point(behind, valid, p.Left + x - nx * red, p.Top + y - ny * red) & 0xFF0000
                            | g & 0xFF00
                            | Point(behind, valid, p.Left + x - nx * blue, p.Top + y - ny * blue) & 0xFF;
                    lens[y * w + x] = g;
                }
            });
            SoftFocus.Apply(lens, w, h, GlassLens.BlurRadius(look.Blur * k));
            double alpha = Contrast.SafeAlpha(Contrast.Distinct(lens), look, lift);
            double line = Math.Max(1, look.RimWidth * k),
                soft = look.GlowWidth * k,
                deep = Math.Max(soft, line + 1);
            var rims = new List<Edge>[h]; // por linha: cada uma é feita por um núcleo
            Parallel.For(0, h, y =>
            {
                var mine = rims[y] = new List<Edge>();
                for (int x = 0; x < w; x++)
                {
                    int i = y * w + x,
                        at = (p.Top + y) * width + p.Left + x;
                    double d = far[i],
                        cover = GlassLens.Cover(d);
                    if (cover <= 0)
                        continue;
                    if (d < -deep)
                    {
                        still[at] = Contrast.Mix(lens[i], look.Tint, alpha) | 255 << 24;
                        continue;
                    }
                    int c = Contrast.Mix(lens[i], look.Tint, alpha);
                    // Luz por dentro da borda, mais forte em cima.
                    double inside = Math.Max(0, 1 + d / soft);
                    if (inside > 0)
                        c = Contrast.Mix(c, look.Glow, inside * inside * look.GlowForce * (y < h / 2 ? 1 : .46));
                    still[at] = Over(still[at], c, cover);
                    double rim = cover - GlassLens.Cover(d + line);
                    if (rim > .01)
                        mine.Add(
                            new Edge
                            {
                                At = at,
                                Cover = (float)rim,
                                Turn = (float)(Math.Atan2((y + .5) / h - .5, (x + .5) / w - .5) / (2 * Math.PI) + .25),
                            }
                        );
                }
            });
            foreach (var mine in rims)
                edges.AddRange(mine);
        }

        int Point(int[] a, Rectangle v, double x, double y)
        {
            if (x == (int)x && y == (int)y && x >= v.Left && y >= v.Top && x < v.Right && y < v.Bottom)
                return a[(int)y * width + (int)x] & 0xFFFFFF;
            // Média dos quatro pontos vizinhos: a curva da lente sai sem degraus.
            x = Math.Max(v.Left, Math.Min(v.Right - 1.001, x));
            y = Math.Max(v.Top, Math.Min(v.Bottom - 1.001, y));
            int x0 = (int)x,
                y0 = (int)y,
                stride = width;
            double fx = x - x0,
                fy = y - y0;
            int i = y0 * stride + x0,
                right = x0 + 1 < v.Right ? 1 : 0,
                down = y0 + 1 < v.Bottom ? stride : 0;
            return Contrast.Mix(Contrast.Mix(a[i], a[i + right], fx), Contrast.Mix(a[i + down], a[i + down + right], fx), fy);
        }

        // Cor cheia por cima de um ponto já multiplicado pela transparência.
        static int Over(int under, int color, double alpha)
        {
            if (alpha >= 1)
                return color | 255 << 24;
            double keep = 1 - alpha;
            int a = (int)Math.Round((under >> 24 & 255) * keep + 255 * alpha),
                r = (int)Math.Round((under >> 16 & 255) * keep + (color >> 16 & 255) * alpha),
                g = (int)Math.Round((under >> 8 & 255) * keep + (color >> 8 & 255) * alpha),
                b = (int)Math.Round((under & 255) * keep + (color & 255) * alpha);
            return a << 24 | r << 16 | g << 8 | b;
        }

        /// <summary>Quadro do vidro, com a luz no ponto indicado. "turn" gira o filete, de 0 a 1.</summary>
        public void Compose(IntPtr bits, PointF light, double glow, double turn)
        {
            Buffer.BlockCopy(still, 0, frame, 0, still.Length * 4);
            if (glow > .01)
                foreach (var p in panes)
                {
                    if (!p.Contains((int)light.X, (int)light.Y))
                        continue;
                    double reach = 80 * k;
                    for (int y = Math.Max(p.Top, (int)(light.Y - reach)); y < Math.Min(p.Bottom, light.Y + reach); y++)
                    for (int x = Math.Max(p.Left, (int)(light.X - reach)); x < Math.Min(p.Right, light.X + reach); x++)
                    {
                        double dx = x - light.X,
                            dy = y - light.Y,
                            t = 1 - Math.Sqrt(dx * dx + dy * dy) / reach;
                        int i = y * width + x;
                        if (t > 0 && (frame[i] >> 24 & 255) == 255)
                            frame[i] = Contrast.Mix(frame[i] & 0xFFFFFF, 0xFFFFFF, t * t * .13 * glow) | 255 << 24;
                    }
                }
            var rim = look.Rim;
            int spans = rim.Length - 1;
            foreach (var e in edges)
            {
                double t = e.Turn - turn;
                t = (t - Math.Floor(t)) * spans;
                int i = Math.Min(spans - 1, (int)t);
                double f = t - i;
                uint a = rim[i],
                    b = rim[i + 1];
                double alpha = ((a >> 24) * (1 - f) + (b >> 24) * f) / 255 * e.Cover;
                frame[e.At] = Over(frame[e.At], Contrast.Mix((int)(a & 0xFFFFFF), (int)(b & 0xFFFFFF), f), alpha);
            }
            Marshal.Copy(frame, 0, bits, frame.Length);
        }
    }
}
