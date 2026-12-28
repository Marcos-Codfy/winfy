using System;
using System.Linq;
using Winfy.Desktop.Application;
using Winfy.Tray.Presentation;
using Winfy.Wheel.Application;

namespace Winfy.Wheel.Presentation
{
    /// <summary>Roleta das ferramentas: abre no ponteiro e devolve o teclado a quem estava em uso antes de acionar a escolhida.</summary>
    sealed class ToolWheel : IDisposable
    {
        const int Leaving = 300; // espera a roleta sair da tela para não aparecer na captura
        readonly WheelWindow window;
        readonly Tool[] tools;
        readonly IFocus focus;
        readonly IPlaces places;
        readonly Func<int> clock;
        readonly ISay say;
        IntPtr front;
        Action later;
        int laterAt;

        public ToolWheel(WheelWindow window, Tool[] tools, IFocus focus, IPlaces places, Func<int> clock, ISay say, Action<Action> guarded)
        {
            this.window = window;
            this.tools = tools;
            this.focus = focus;
            this.places = places;
            this.clock = clock;
            this.say = say;
            window.Picked += i => guarded(() => Picked(i));
        }

        /// <summary>Na tela, ou com uma ferramenta prestes a ser acionada.</summary>
        public bool Busy
        {
            get { return window.Visible || later != null; }
        }

        public void Toggle()
        {
            if (window.Visible)
            {
                Picked(-1);
                return;
            }
            front = focus.Front;
            foreach (var t in tools)
                t.Opening(front);
            window.Open(
                tools
                    .Select(t => new WheelItem
                    {
                        Icon = t.Icon,
                        Name = t.Name,
                        Live = t.On,
                        Note = () => t.Note,
                        Tag = t.On ? "Ligado" : "",
                    })
                    .ToArray(),
                new[] { "Ferramentas", "Aponte e clique", "Esc fecha" },
                places.Pointer
            );
        }

        void Picked(int i)
        {
            if (!window.Ready)
                return;
            bool mine = focus.Front == window.Handle;
            window.Close(i >= 0);
            if (mine)
                focus.Give(front); // quem estava digitando continua de onde parou
            if (i < 0)
                return;
            var tool = tools[i];
            var target = front;
            later = () => tool.Use(target, say);
            laterAt = clock() + Leaving;
        }

        /// <summary>Uma vez por segundo.</summary>
        public void Second()
        {
            foreach (var t in tools)
                t.Second(say);
        }

        public bool Frame()
        {
            if (later != null && clock() - laterAt >= 0)
            {
                var act = later;
                later = null;
                act();
            }
            return window.Frame();
        }

        public void Dispose()
        {
            foreach (var t in tools)
                t.Dispose();
            window.Dispose();
        }
    }
}
