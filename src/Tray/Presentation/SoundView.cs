using System;
using System.Collections.Generic;
using Winfy.Tray.Application;
using Winfy.Tray.Domain;

namespace Winfy.Tray.Presentation
{
    /// <summary>Por onde o som sai e o volume de cada programa.</summary>
    sealed class SoundView : ListView
    {
        readonly SoundService sound;
        readonly TrayService pc;
        readonly Action close;

        public SoundView(SoundService sound, TrayService pc, Func<int> clock, Action back, Action close)
            : base("Som", back, clock)
        {
            this.sound = sound;
            this.pc = pc;
            this.close = close;
        }

        public override string Name
        {
            get { return "som"; }
        }

        public override void Start()
        {
            sound.Start();
        }

        public override void Tick()
        {
            sound.Tick();
        }

        public override void Stop() { }

        protected override Widget Switch()
        {
            return null;
        }

        protected override TextButton Foot()
        {
            return Keep<TextButton>("pe", b =>
            {
                b.Name = "Mais ajustes de som";
                b.Icon = "cog";
                b.Run = () =>
                {
                    close();
                    pc.Open(ShellTarget.Sound);
                };
            });
        }

        Slot Head(string key, string text)
        {
            return new Slot
            {
                Left = .4f,
                Wide = Wide - .4f,
                High = 1.7f,
                Item = Keep<Label>(key, l =>
                {
                    l.Text = text;
                    l.Side = Side.Left;
                    l.Size = .94f;
                    l.Strong = true;
                }),
            };
        }

        protected override IEnumerable<Slot> Rows()
        {
            yield return Head("t saidas", "Por onde o som sai");
            if (sound.Outputs.Length == 0)
                yield return Row(Keep<Note>("sem saida", l => l.Text = sound.Loaded ? "Nenhuma saída de som ligada." : "Lendo…"), 3);
            foreach (var item in sound.Outputs)
            {
                var o = item;
                yield return Row(Keep<ListRow>("saida " + o.Id, r =>
                    {
                        r.Icon = Look(o);
                        r.Name = o.Name;
                        r.Detail = sound.Failed == o.Id ? "O Windows não aceitou a troca" : o.Device;
                        r.IsOn = () => o.Current;
                        r.Mark = o.Current ? "check" : "";
                        r.Run = () =>
                        {
                            r.Tell(r.Icon, true, Clock());
                            if (!o.Current)
                                sound.Choose(o.Id);
                        };
                    }), 3.2f);
            }
            yield return Head("t programas", "Volume de cada programa");
            if (sound.Apps.Length == 0)
                yield return Row(
                    Keep<Note>("sem programa", l => l.Text = sound.Loaded ? "Nenhum programa usando o som agora." : "Lendo…"),
                    3
                );
            foreach (var item in sound.Apps)
            {
                string id = item.Id,
                    name = item.Name;
                yield return Row(Keep<SliderTile>("programa " + id, s =>
                    {
                        s.Icon = "sound";
                        s.Name = name;
                        s.Value = () =>
                        {
                            var a = sound.App(id);
                            return a == null ? 0 : a.Level;
                        };
                        s.Set = v => sound.SetLevel(id, v);
                        s.Mute = () => sound.ToggleMute(id);
                        s.State = () =>
                        {
                            var a = sound.App(id);
                            return new TrayState { Volume = a == null ? 0 : a.Level, Muted = a != null && a.Muted };
                        };
                    }), 3.7f);
            }
        }

        static string Look(SoundOutput o)
        {
            string n = (o.Name + " " + o.Device).ToLowerInvariant();
            return n.Contains("fone") || n.Contains("head") || n.Contains("ear") || n.Contains("buds") || n.Contains("airpods") ? "headset"
                : n.Contains("hdmi") || n.Contains("display") || n.Contains("nvidia") || n.Contains("monitor") ? "screen"
                : "speaker";
        }
    }
}
