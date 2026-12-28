using System;
using Winfy.Tray.Application;

namespace Winfy.Tray.Tests
{
    /// <summary>Volume da saída padrão quando ela troca, some ou deixa de responder.</summary>
    static class VolumeTests
    {
        public static void Run(Action<string, bool> check)
        {
            var pc = new FakeOutputs { Default = "caixa", Level = .3 };
            int told = 0;
            var volume = new DefaultVolume(pc);
            volume.Changed += () => told++;
            check("lê a saída padrão", volume.Level == .3 && pc.Opened == 1);
            var a = volume.Level;
            a = volume.Level;
            check("não abre a mesma saída de novo", pc.Opened == 1);

            pc.Default = "fone";
            pc.Level = .98;
            check("troca de saída passa a ler a nova", volume.Level == .98 && pc.Opened == 2 && pc.Closed == 1);
            pc.Last.Turn();
            check("a saída nova avisa quando muda", told == 1);

            // O fone desligou e voltou com o mesmo código: a ligação antiga não responde mais.
            pc.Last.Dead = true;
            pc.Level = .5;
            check("fone que reconecta com o mesmo código é reaberto", volume.Level == .5 && pc.Opened == 3 && pc.Closed == 2);
            pc.Last.Turn();
            check("depois de reaberto continua avisando", told == 2);
            pc.Last.Dead = true;
            volume.Level = .2;
            check("ajuste em saída caída vai para a reaberta", pc.Level == .2 && pc.Opened == 4);
            pc.Last.Dead = true;
            volume.Muted = true;
            check("mudo em saída caída também", pc.Mute && volume.Muted);

            pc.Refuse = true;
            pc.Last.Dead = true;
            check("saída que não abre devolve volume desconhecido", volume.Level == -1 && !volume.Muted);
            pc.Refuse = false;
            check("e volta a ser lida quando abre", volume.Level == .2);

            pc.Deaf = true;
            pc.Last.Dead = true;
            a = volume.Level;
            pc.Last.Turn();
            check("inscrição recusada não derruba a leitura", a == .2 && told == 2);
            pc.Deaf = false;
            a = volume.Level;
            pc.Last.Turn();
            check("inscrição recusada é pedida de novo", told == 3);

            pc.Default = "";
            int opened = pc.Opened;
            check("sem saída de som não abre nada", volume.Level == -1 && pc.Opened == opened);
            pc.Tell();
            check("mudança de estado do aparelho avisa", told == 4);
            volume.Dispose();
            pc.Default = "fone";
            check("fechado não abre mais saídas", volume.Level == -1 && pc.Opened == opened && pc.Closed == opened && pc.Gone);
        }

        sealed class FakeOutputs : ISoundOutputs
        {
            public event Action Changed = delegate { };
            public string Default { get; set; }
            public double Level;
            public bool Mute,
                Refuse,
                Deaf,
                Gone;
            public int Opened,
                Closed;
            public FakeOutput Last;

            public ISoundOutput Open(string id)
            {
                if (Refuse)
                    return null;
                Opened++;
                return Last = new FakeOutput(this, id);
            }

            public void Tell()
            {
                Changed();
            }

            public void Dispose()
            {
                Gone = true;
            }
        }

        sealed class FakeOutput : ISoundOutput
        {
            readonly FakeOutputs pc;
            Action changed;
            public bool Dead;
            public string Id { get; private set; }

            public FakeOutput(FakeOutputs pc, string id)
            {
                this.pc = pc;
                Id = id;
            }

            public void Turn()
            {
                if (changed != null)
                    changed();
            }

            public bool Listen(Action happened)
            {
                if (!pc.Deaf)
                    changed = happened;
                return changed != null;
            }

            public bool Read(out double level, out bool muted)
            {
                level = pc.Level;
                muted = pc.Mute;
                return !Dead;
            }

            public bool Write(double level)
            {
                if (!Dead)
                    pc.Level = level;
                return !Dead;
            }

            public bool Mute(bool on)
            {
                if (!Dead)
                    pc.Mute = on;
                return !Dead;
            }

            public void Dispose()
            {
                pc.Closed++;
            }
        }
    }
}
