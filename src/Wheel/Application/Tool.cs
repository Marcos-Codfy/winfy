using System;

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

        /// <summary>A roleta vai abrir com esta janela em uso.</summary>
        public virtual void Opening(IntPtr front) { }

        /// <param name="front">Janela que estava em uso antes de a roleta abrir.</param>
        public abstract void Use(IntPtr front, ISay say);

        /// <summary>Uma vez por segundo.</summary>
        public virtual void Second(ISay say) { }

        public virtual void Dispose() { }
    }
}
