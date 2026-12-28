using System;
using System.Drawing;

namespace Winfy.Wheel.Application
{
    /// <summary>Uma ferramenta do deck. Ferramenta nova é uma classe nova, sem mexer nas outras.</summary>
    abstract class Tool : IDisposable
    {
        public readonly string Icon,
            Name;

        protected Tool(string icon, string name)
        {
            Icon = icon;
            Name = name;
        }

        public abstract string Note { get; }
        public virtual bool On
        {
            get { return false; }
        }

        /// <param name="front">Janela que estava em uso antes de a roleta abrir.</param>
        public abstract void Use(IntPtr front, ISay say);

        /// <summary>Uma vez por segundo.</summary>
        public virtual void Second(ISay say) { }

        public virtual void Dispose() { }
    }

    /// <summary>Aviso curto na tela.</summary>
    interface ISay
    {
        void Say(string title, string detail);
    }

    /// <summary>A pessoa aponta algo na tela. Sem escolha (Esc), "done" não é chamado.</summary>
    interface IPicker
    {
        void Area(Action<Bitmap> done);
        void Color(Action<Color> done);
    }

    interface IClipboard
    {
        void Put(string text);
    }
}
