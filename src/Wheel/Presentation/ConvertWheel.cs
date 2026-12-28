using System;
using System.Drawing;
using System.IO;
using System.Linq;
using Winfy.Desktop.Application;
using Winfy.Tray.Presentation;
using Winfy.Wheel.Application;
using Winfy.Wheel.Domain;

namespace Winfy.Wheel.Presentation
{
    /// <summary>Roleta da conversão: descobre o que está sendo arrastado, mostra os formatos e recebe o arquivo solto.</summary>
    sealed class ConvertWheel : IDisposable
    {
        const int ProbeTime = 700, // sem arquivo nesse tempo, não havia nada sendo arrastado
            LetGo = 260;
        static readonly Point Away = new Point(-99999, 0);
        readonly WheelWindow window;
        readonly ConvertService converts;
        readonly IPointer pointer;
        readonly IPlaces places;
        readonly IFileDrop drop;
        readonly Func<int> clock;
        readonly ISay say;
        string[] dragged = new string[0];
        Format[] formats = new Format[0];
        int probed,
            released;

        /// <param name="guarded">Executa um aviso do Windows sem deixar um erro escapar para ele.</param>
        public ConvertWheel(
            WheelWindow window,
            ConvertService converts,
            IPointer pointer,
            IPlaces places,
            IFileDrop drop,
            Func<int> clock,
            ISay say,
            Action<Action> guarded
        )
        {
            this.window = window;
            this.converts = converts;
            this.pointer = pointer;
            this.places = places;
            this.drop = drop;
            this.clock = clock;
            this.say = say;
            drop.Entered += f => guarded(() => Entered(f));
            drop.Left += () => guarded(() => window.Aim(Away));
            drop.Dropped += p => guarded(() => Dropped(p));
            drop.Over = p =>
            {
                bool on = false;
                guarded(() => on = window.Aim(p));
                return on;
            };
            window.Picked += i =>
            {
                if (i < 0)
                    guarded(Cancel);
            };
        }

        public bool Visible
        {
            get { return window.Visible; }
        }

        /// <summary>Abre uma janela invisível sob o ponteiro: o Windows conta a ela o que está sendo arrastado.</summary>
        public void Probe()
        {
            if (window.Visible || !pointer.Holding)
                return;
            dragged = new string[0];
            released = 0;
            probed = clock();
            window.Probe(places.Pointer);
            pointer.Nudge();
        }

        public void Cancel()
        {
            window.Close(false);
        }

        void Entered(string[] list)
        {
            if (!window.Probing)
                return;
            dragged = Formats.Together(list);
            if (dragged.Length == 0)
            {
                Cancel();
                if (list.Length > 0)
                    say.Say("Sem conversão para este arquivo", Path.GetFileName(list[0]));
                return;
            }
            formats = Formats.For(dragged[0]);
            window.Open(
                formats
                    .Select(f => new WheelItem
                    {
                        Name = f.Name,
                        Tag = f.Quality,
                        Note = () => f.Note,
                    })
                    .ToArray(),
                new[]
                {
                    dragged.Length == 1 ? Path.GetFileName(dragged[0]) : dragged.Length + " arquivos",
                    "Arraste até o formato",
                    "Solte aqui: cancela",
                },
                places.Pointer
            );
        }

        void Dropped(Point at)
        {
            int i = window.Aim(at) ? window.Index : -1;
            window.Close(i >= 0);
            if (i >= 0)
                converts.Add(dragged, formats[i]);
        }

        /// <summary>Botão solto fora da roleta, ou nada sendo arrastado: fecha.</summary>
        public bool Frame()
        {
            int now = clock();
            if (window.Visible)
            {
                if (window.Probing && now - probed > ProbeTime)
                    Cancel();
                else if (pointer.Holding)
                    released = 0;
                else if (released == 0)
                    released = now == 0 ? 1 : now;
                else if (now - released > LetGo)
                    Cancel();
            }
            return window.Frame();
        }

        public void Dispose()
        {
            drop.Dispose();
            window.Dispose();
        }
    }
}
