using System;

namespace Winfy.Tray.Application
{
    /// <summary>Uma saída de som aberta. Pode deixar de responder a qualquer momento, como um fone que desliga.</summary>
    interface ISoundOutput : IDisposable
    {
        string Id { get; }

        /// <summary>Pede os avisos de mudança de volume. Falso se a saída ainda não aceita; pedir de novo não repete os avisos.</summary>
        bool Listen(Action changed);

        /// <summary>Falso se a saída não respondeu.</summary>
        bool Read(out double level, out bool muted);
        bool Write(double level);
        bool Mute(bool on);
    }

    /// <summary>Saídas de som do computador.</summary>
    interface ISoundOutputs : IDisposable
    {
        /// <summary>A saída padrão trocou, ou alguma mudou de estado, como um fone que reconectou.</summary>
        event Action Changed;

        /// <summary>Saída padrão; vazio quando não há nenhuma.</summary>
        string Default { get; }

        /// <summary>Nulo se ela ainda não pode ser aberta.</summary>
        ISoundOutput Open(string id);
    }

    /// <summary>
    /// Volume da saída de som padrão. Um fone Bluetooth que reconecta, ou que passa de música para chamada, pode manter o
    /// mesmo código e deixar de responder: por isso, uma saída que falha é aberta de novo antes de desistir.
    /// </summary>
    sealed class DefaultVolume : IVolume, IDisposable
    {
        readonly ISoundOutputs outputs;
        readonly object gate = new object();
        ISoundOutput current;
        bool closed;

        public event Action Changed = delegate { };

        public DefaultVolume(ISoundOutputs outputs)
        {
            this.outputs = outputs;
            outputs.Changed += Tell; // quem recebe o aviso lê o volume, e a leitura se inscreve na saída nova
        }

        void Tell()
        {
            Changed();
        }

        ISoundOutput Current()
        {
            string id = outputs.Default;
            if (id == "")
            {
                Leave();
                return null;
            }
            if (current == null || current.Id != id)
            {
                Leave();
                current = outputs.Open(id);
            }
            if (current != null)
                current.Listen(Tell); // tenta de novo a cada uso enquanto a saída não aceitar
            return current;
        }

        void Leave()
        {
            if (current != null)
                current.Dispose();
            current = null;
        }

        bool Try(Func<ISoundOutput, bool> use)
        {
            lock (gate)
            {
                for (int i = 0; i < 2 && !closed; i++)
                {
                    var output = Current();
                    if (output != null && use(output))
                        return true;
                    Leave();
                }
                return false;
            }
        }

        public double Level
        {
            get
            {
                double level = -1;
                bool muted;
                return Try(o => o.Read(out level, out muted)) ? level : -1;
            }
            set { Try(o => o.Write(value)); }
        }
        public bool Muted
        {
            get
            {
                double level;
                bool muted = false;
                return Try(o => o.Read(out level, out muted)) && muted;
            }
            set { Try(o => o.Mute(value)); }
        }

        public void Dispose()
        {
            outputs.Changed -= Tell;
            lock (gate)
            {
                closed = true;
                Leave();
            }
            outputs.Dispose();
        }
    }
}
