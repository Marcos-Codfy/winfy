using System;
using System.Linq;
using Winfy.Tray.Application;
using Winfy.Tray.Domain;

namespace Winfy.Tray.Tests
{
    /// <summary>Player: qual programa comandar, cliques seguidos e programas que não respondem.</summary>
    static class MediaTests
    {
        public static void Run(Action<string, bool> check)
        {
            Choice(check);
            Commands(check);
            Queue(check);
        }

        static void Choice(Action<string, bool> check)
        {
            var paused = new MediaSource("navegador", false, true);
            var playing = new MediaSource("tocador", true, false);
            check("sem programa, nada a comandar", MediaChoice.Pick(new MediaSource[0], "") == -1);
            check("o que toca vence o apontado pelo Windows", MediaChoice.Pick(new[] { paused, playing }, "") == 1);
            check("o que toca vence o último mostrado", MediaChoice.Pick(new[] { paused, playing }, "navegador") == 1);
            var stopped = new MediaSource("tocador", false, false);
            check("com tudo parado, retoma o último mostrado", MediaChoice.Pick(new[] { paused, stopped }, "tocador") == 1);
            check("sem último, vale o do Windows", MediaChoice.Pick(new[] { stopped, paused }, "fechado") == 1);
        }

        static void Commands(Action<string, bool> check)
        {
            var pc = new FakePc();
            var run = new FakeRunner { Now = 1000 };
            var s = new TrayService(pc.All, run, run);
            s.PanelOpened();
            run.Drain();
            check("a música aparece ao abrir o painel", s.State.HasMedia && s.State.Playing && s.State.Title == "Uma música");
            check("botão sem função no programa fica apagado", s.State.CanNext && !s.State.CanPrevious);

            pc.Log.Clear();
            s.Media(MediaKey.PlayPause);
            check("o botão muda antes de o programa responder", !s.State.Playing && pc.Playing);
            run.Drain();
            check("o programa pausou", !pc.Playing && !s.State.Playing);

            pc.Log.Clear();
            s.Media(MediaKey.Next);
            s.Media(MediaKey.Next);
            run.Drain();
            check("dois cliques em próxima pulam duas", pc.Log.Count(l => l == "Next") == 2);

            pc.Log.Clear();
            pc.Deaf = true;
            s.Media(MediaKey.Next);
            run.Drain();
            check("programa que recusa recebe a tecla do teclado", pc.Log.SequenceEqual(new[] { "tecla Next" }));

            run.Now += 2000;
            s.Media(MediaKey.PlayPause);
            check("recusa: o botão muda na hora", s.State.Playing);
            run.Now += 2000;
            s.PanelOpened();
            run.Drain();
            check("recusa: a leitura seguinte mostra o real", !s.State.Playing);

            pc.Song = false;
            s.PanelOpened();
            run.Drain();
            check("programa fechou: o player esvazia", !s.State.HasMedia && s.State.Title == "" && !s.State.CanNext);
            s.Media(MediaKey.PlayPause);
            check("sem música, o botão não finge que tocou", !s.State.Playing);
        }

        // O computador demora a responder o brilho ou o Wi-Fi: o player não pode ficar atrás deles.
        static void Queue(Action<string, bool> check)
        {
            var pc = new FakePc();
            var slow = new FakeRunner { Now = 1000 };
            var own = new FakeRunner { Now = 1000 };
            var s = new TrayService(pc.All, slow, own);
            s.Poll();
            s.PanelOpened();
            pc.Log.Clear();
            s.Media(MediaKey.PlayPause);
            own.Drain();
            check("o clique não espera os outros aparelhos", slow.Waiting > 0 && !pc.Playing);
            s.SetVolume(.2);
            pc.Playing = true;
            own.Now += 1000;
            s.PanelOpened();
            own.Drain();
            check("mexer no volume não segura a leitura da música", s.State.Playing && s.State.HasMedia);
        }
    }
}
