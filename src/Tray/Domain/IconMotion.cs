using System;
using System.Collections.Generic;

namespace Winfy.Tray.Domain
{
    /// <summary>Posição de uma parte do ícone num instante. Deslocamentos em fração do ícone.</summary>
    struct Pose
    {
        public double Angle,
            ScaleX,
            ScaleY,
            X,
            Y,
            Opacity;
        public static Pose Still
        {
            get
            {
                return new Pose
                {
                    ScaleX = 1,
                    ScaleY = 1,
                    Opacity = 1,
                };
            }
        }
    }

    /// <summary>
    /// A animação de cada ícone conta o que aconteceu: as ondas do Wi-Fi acendem uma a uma, o avião decola, a lente fecha.
    /// Ícone sem história própria dá um pulo. Para um ícone novo, basta incluir um item na lista.
    /// </summary>
    static class IconMotion
    {
        delegate void Story(ref Pose pose, string role, bool on, double ms);

        sealed class Entry
        {
            public int Length;
            public Story Move;
        }

        static readonly Dictionary<string, Entry> Stories = new Dictionary<string, Entry>();

        static IconMotion()
        {
            Add("wifi", 520, (ref Pose p, string role, bool on, double ms) =>
                Waves(
                    ref p,
                    role == "dot" ? 0
                        : role == "w1" ? 1
                        : role == "w2" ? 2
                        : 3,
                    4,
                    on,
                    ms
                )
            );
            Add("sound", 420, (ref Pose p, string role, bool on, double ms) =>
            {
                if (role == "horn")
                    Zoom(ref p, 1.2, ms / 260);
                else if (role != "mute")
                    Waves(ref p, role == "w1" ? 0 : 1, 2, on, ms);
                else
                    Zoom(ref p, 1.3, ms / 300);
            });
            Add("bluetooth", 340, (ref Pose p, string role, bool on, double ms) =>
            {
                p.X = Shake(ms / 340);
                Zoom(ref p, 1.12, ms / 340);
            });
            Turn("sun", -90);
            Turn("cog", -120);
            Turn("timer", -360);
            Turn("sync", -360);
            Turn("night", -180);
            Turn("moon", -50);
            Add("plane", 620, (ref Pose p, string role, bool on, double ms) =>
            {
                double t = ms / 620;
                if (!on)
                {
                    p.Angle = 40 * (1 - Ease.Out.At(ms / 320));
                    return;
                }
                bool leaving = t < .45;
                double k = leaving ? Ease.In.At(t / .45) : 1 - Ease.Out.At((t - .45) / .55);
                p.X = (leaving ? .7 : -.7) * k;
                p.Y = (leaving ? -.7 : .7) * k;
                p.Opacity = 1 - k;
                p.ScaleX = p.ScaleY = 1 - .4 * k;
            });
            Add("project", 480, (ref Pose p, string role, bool on, double ms) =>
            {
                if (role != "move")
                    return;
                double k = Ease.Spring.At(ms / 460);
                p.X = -.32 * (1 - k);
                p.ScaleX = p.ScaleY = .5 + .5 * k;
                p.Opacity = Math.Min(1, ms / 200);
            });
            Add("leaf", 560, (ref Pose p, string role, bool on, double ms) => p.Angle = Between(ms / 560, 0, -16, 11, 0));
            Add("camera", 280, (ref Pose p, string role, bool on, double ms) =>
            {
                if (role == "move")
                    p.ScaleX = p.ScaleY = Between(ms / 280, 1, .2, 1);
            });
            Add("tasks", 460, (ref Pose p, string role, bool on, double ms) =>
            {
                if (role == "move")
                    p.ScaleY = Between(ms / 460, 1, .15, 1.35, 1);
            }); // o gráfico dá uma batida
            Add("battery", 640, (ref Pose p, string role, bool on, double ms) =>
            {
                if (role == "juice")
                    p.ScaleX = Ease.Out.At(ms / 620);
            });
            Add("bell", 520, (ref Pose p, string role, bool on, double ms) => p.Angle = Between(ms / 520, 0, 18, -14, 8, 0));
            Add("chevron", 320, (ref Pose p, string role, bool on, double ms) => p.Y = Between(ms / 320, 0, -.2, 0));
            Add("forward", 260, (ref Pose p, string role, bool on, double ms) => p.X = Between(ms / 260, 0, .2, 0));
            Add("back", 260, (ref Pose p, string role, bool on, double ms) => p.X = Between(ms / 260, 0, -.2, 0));
            Add("next", 260, (ref Pose p, string role, bool on, double ms) => p.X = Between(ms / 260, 0, .2, 0));
            Add("prev", 260, (ref Pose p, string role, bool on, double ms) => p.X = Between(ms / 260, 0, -.2, 0));
            Add("tune", 320, (ref Pose p, string role, bool on, double ms) =>
            {
                if (role == "a")
                    p.X = Between(ms / 320, 0, .16, 0);
                else if (role == "b")
                    p.X = Between(ms / 320, 0, -.16, 0);
            });
            Add("lock", 340, (ref Pose p, string role, bool on, double ms) => p.X = Shake(ms / 340));
            Add("music", 480, (ref Pose p, string role, bool on, double ms) => p.Y = Between(ms / 480, 0, -.12, .04, 0));
        }

        static void Add(string name, int length, Story move)
        {
            Stories[name] = new Entry { Length = length, Move = move };
        }

        static void Turn(string name, double from)
        {
            Add(name, 480, (ref Pose p, string role, bool on, double ms) =>
            {
                if (role == "move")
                    p.Angle = from * (1 - Ease.Spring.At(ms / 480));
            });
        }

        public static int Length(string icon)
        {
            Entry e;
            return Stories.TryGetValue(icon, out e) ? e.Length : 280;
        }

        /// <summary>O ícone acompanha o controle deslizante: os raios do sol abrem e giram, as ondas do som acendem aos poucos.</summary>
        public static Pose Level(string icon, string role, double value)
        {
            var p = Pose.Still;
            if (icon == "sun" && role == "move")
            {
                p.Angle = value * 135;
                p.ScaleX = p.ScaleY = .62 + .38 * value;
            }
            if (icon == "sound" && role == "w1")
                p.Opacity = Math.Min(1, value / .3);
            if (icon == "sound" && role == "w2")
            {
                p.Opacity = Math.Max(0, Math.Min(1, (value - .35) / .35));
                p.ScaleX = p.ScaleY = .8 + .2 * p.Opacity;
            }
            if (icon == "sound" && role == "horn")
                p.ScaleX = p.ScaleY = .92 + .1 * value;
            return p;
        }

        /// <param name="ms">Tempo desde o início; negativo ou além da duração, o ícone está parado.</param>
        public static Pose At(string icon, string role, bool on, int ms)
        {
            var pose = Pose.Still;
            if (ms < 0 || ms >= Length(icon))
                return pose;
            Entry e;
            if (Stories.TryGetValue(icon, out e))
                e.Move(ref pose, role, on, ms);
            else
                Zoom(ref pose, 1.28, ms / 280.0);
            return pose;
        }

        static void Zoom(ref Pose p, double peak, double t)
        {
            double s = Between(t, 1, peak, 1);
            p.ScaleX *= s;
            p.ScaleY *= s;
        }

        // Ligando, acende de dentro para fora; desligando, apaga de fora para dentro.
        static void Waves(ref Pose p, int index, int count, bool on, double ms)
        {
            double t = Math.Max(0, Math.Min(1, (ms - (on ? index : count - 1 - index) * 95) / 200));
            p.Opacity = on ? .1 + .9 * t : 1 - .9 * t;
        }

        static double Shake(double t)
        {
            return Between(t, 0, -.09, .09, -.05, 0);
        }

        /// <summary>Passa pelos valores em intervalos iguais, com entrada e saída suaves em cada trecho.</summary>
        public static double Between(double t, params double[] values)
        {
            if (t <= 0)
                return values[0];
            if (t >= 1)
                return values[values.Length - 1];
            double p = t * (values.Length - 1);
            int i = (int)p;
            p -= i;
            return values[i] + (values[i + 1] - values[i]) * (p * p * (3 - 2 * p));
        }
    }
}
