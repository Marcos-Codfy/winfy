using System;
using Winfy.Notice.Application;

namespace Winfy.Tray.Tests
{
    /// <summary>Quando o aviso de volume do Winfy entra no lugar do aviso do Windows.</summary>
    static class NoticeTests
    {
        public static void Run(Action<string, bool> check)
        {
            var b = new Bench();
            b.Keys.Pressed = true;
            b.Pc.Turn(.5);
            b.Run.Drain();
            check("tecla de volume mostra o aviso", b.Seen == "Volume " && b.Service.Volume == .5);

            b = new Bench();
            b.Pc.Turn(.4);
            b.Run.Drain();
            check("mudança sem tecla e sem aviso do Windows fica quieta", b.Seen == "" && b.Service.Volume == .4);
            b.Native.Appear();
            b.Run.Drain();
            check("aviso do Windows logo depois da mudança vira o nosso", b.Seen == "Volume ");

            // O fone mudou o volume e o aviso da mudança se perdeu: só o do Windows apareceu.
            b = new Bench();
            b.Pc.Sound = .3;
            b.Native.Appear();
            b.Run.Drain();
            b.Run.Now += 400;
            b.Service.Tick();
            check(
                "mudança perdida é descoberta relendo o volume",
                b.Seen == "Volume " && b.Service.Volume == .3 && !b.Service.Pending && b.Native.Covered
            );
            b = new Bench();
            b.Pc.Mute = true;
            b.Native.Appear();
            b.Run.Drain();
            check("mudo perdido também é descoberto", b.Seen == "Volume " && b.Service.Muted);

            b = new Bench();
            b.Native.Kind = NoticeKind.Other;
            b.Native.Appear();
            b.Run.Drain();
            b.Run.Now += 400;
            b.Service.Tick();
            check("aviso de outro assunto continua sendo o do Windows", b.Seen == "" && !b.Native.Covered);
            b = new Bench();
            b.Pc.Sound = -1;
            b.Native.Appear();
            b.Run.Drain();
            b.Run.Now += 400;
            b.Service.Tick();
            check("sem saída de som não inventa um volume", b.Seen == "" && b.Service.Volume == .6);

            // O fone Bluetooth demora mais que a espera: entra o nosso com o valor conhecido, e depois com o novo.
            b = new Bench();
            b.Native.Appear();
            b.Run.Drain();
            b.Run.Now += 400;
            b.Service.Tick();
            check("mudança atrasada não devolve o aviso do Windows", b.Seen == "Volume " && b.Native.Covered);
            b.Run.Now += 300;
            b.Pc.Turn(.7);
            b.Run.Drain();
            check("valor atrasado atualiza o aviso", b.Seen == "Volume Volume " && b.Service.Volume == .7);

            // Volume e mudo chegam em dois avisos; o segundo toma o lugar do primeiro na fila, já sem a tecla apertada.
            b = new Bench();
            b.Keys.Pressed = true;
            b.Pc.Turn(.5);
            b.Keys.Pressed = false;
            b.Pc.Turn(.5);
            b.Run.Drain();
            check("tecla solta antes da leitura ainda mostra o aviso", b.Seen == "Volume ");
            b.Pc.Turn(.4);
            b.Run.Drain();
            check("a tecla vale para uma mudança só", b.Seen == "Volume " && b.Service.Volume == .4);

            // Só o estado do aparelho mudou: não pode virar explicação para um aviso de outro assunto.
            b = new Bench();
            b.Native.Kind = NoticeKind.Other;
            b.Pc.Turn(.6);
            b.Run.Drain();
            b.Native.Appear();
            b.Run.Drain();
            b.Run.Now += 400;
            b.Service.Tick();
            check("aviso sem mudança de valor não conta como volume", b.Seen == "" && !b.Native.Covered);

            b = new Bench();
            b.Keys.Pressed = true;
            b.Pc.Turn(-1);
            b.Run.Drain();
            check("tecla sem saída de som não mostra aviso vazio", b.Seen == "" && b.Service.Volume == .6);
            b.Keys.Pressed = false;
            b.Pc.Sound = .8;
            b.Service.Second();
            b.Run.Drain();
            check("espera um pouco antes de tentar de novo", b.Service.Volume == .6);
            b.Run.Now += 1100;
            b.Service.Second();
            b.Run.Drain();
            check("fone que demora a responder é lido depois, sem mostrar aviso", b.Service.Volume == .8 && b.Seen == "");
            b.Pc.Turn(-1);
            b.Run.Drain();
            int reads = 0;
            for (int i = 0; i < 60; i++)
            {
                b.Run.Now += 1100;
                b.Service.Second();
                reads += b.Run.Waiting;
                b.Run.Drain();
            }
            check("sem saída de som, desiste depois de um tempo", reads > 5 && reads < 30);

            b = new Bench(1);
            b.Native.Appear();
            b.Run.Drain();
            b.Run.Now += 400;
            b.Service.Tick();
            check("volume já no máximo mostra o aviso no limite", b.Seen == "Volume limite ");
            b = new Bench();
            b.Lights.Turn(.7);
            b.Native.Appear();
            check("brilho mostra o aviso de brilho", b.Seen == "Brightness ");
        }

        sealed class Bench
        {
            public readonly FakePc Pc = new FakePc();
            public readonly FakeRunner Run = new FakeRunner { Now = 50000 };
            public readonly FakeNotice Native = new FakeNotice();
            public readonly FakeLights Lights = new FakeLights();
            public readonly FakeKeys Keys = new FakeKeys();
            public readonly NoticeService Service;
            public string Seen = "";

            public Bench(double volume = .6)
            {
                Pc.Sound = volume;
                Service = new NoticeService(Pc, Pc, Lights, Native, Keys, Run);
                Service.Show += (kind, limit) => Seen += kind + (limit ? " limite " : " ");
                Run.Drain();
            }
        }

        sealed class FakeKeys : IVolumeKeys
        {
            public bool Pressed { get; set; }
        }

        sealed class FakeLights : IBrightnessEvents
        {
            public event Action<double> Changed = delegate { };

            public void Turn(double level)
            {
                Changed(level);
            }

            public void Dispose() { }
        }

        sealed class FakeNotice : INativeNotice
        {
            public bool Covered = true;
            public event Action Shown = delegate { };
            public bool Visible { get; private set; }
            public NoticeKind Kind { get; set; }

            public void Appear()
            {
                Visible = true;
                Shown();
            }

            public void Cover(bool on)
            {
                Covered = on;
            }

            public void Dispose() { }
        }
    }
}
