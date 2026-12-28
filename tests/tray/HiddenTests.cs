using System;
using System.IO;
using System.Linq;
using Winfy.Tray.Application;
using Winfy.Tray.Domain;
using Winfy.Tray.Infrastructure;

namespace Winfy.Tray.Tests
{
    /// <summary>Setinha: a lista guardada aparece na hora e a leitura só mexe na tela quando algo mudou.</summary>
    static class HiddenTests
    {
        public static HiddenService With(HiddenIcon[] icons, FakeRunner run)
        {
            var s = new HiddenService(new FakePc(), new FakePc { Kept = icons }, run);
            run.Drain();
            return s;
        }

        static HiddenIcon Icon(string name, int color)
        {
            return new HiddenIcon
            {
                Name = name,
                Size = 2,
                Pixels = new[] { color, 0, 0, color },
            };
        }

        public static void Run(Action<string, bool> check, string folder)
        {
            var run = new FakeRunner { Now = 1000 };
            var pc = new FakePc { Apps = new[] { Icon("Um", 1), Icon("Dois", 2) } };
            int changes = 0,
                settled = 0;
            var s = new HiddenService(pc, pc, run);
            s.Changed += () => changes++;
            s.Settled += () => settled++;
            run.Drain();
            check("sem nada guardado, a lista ainda não é conhecida", s.Icons == null && !s.Failed && changes == 0);
            s.Refresh();
            s.Refresh();
            run.Drain();
            check("dois cliques fazem uma leitura", settled == 1 && s.Icons.Length == 2 && changes == 1 && pc.Saves == 1);
            pc.Apps = new[] { Icon("Um", 1), Icon("Dois", 2) };
            s.Refresh();
            run.Drain();
            check("lista igual não redesenha nem regrava", changes == 1 && settled == 2 && pc.Saves == 1);
            pc.Apps = new[] { Icon("Um", 1), Icon("Dois", 9) };
            s.Refresh();
            run.Drain();
            check("ícone que mudou de desenho atualiza", changes == 2 && s.Icons[1].Pixels[0] == 9);
            pc.Apps = new HiddenIcon[0];
            s.Refresh();
            run.Drain();
            check("programa que saiu some da lista", changes == 3 && s.Icons.Length == 0);
            pc.Apps = new[] { Icon("Um", 1), Icon("Dois", 2) };
            s.Refresh();
            run.Drain();

            pc.Broken = true;
            s.Refresh();
            try
            {
                run.Drain();
            }
            catch (InvalidOperationException) { }
            check("leitura que falha mantém a última lista e avisa que terminou", s.Icons.Length == 2 && !s.Failed && settled == 6);
            pc.Broken = false;
            s.Refresh();
            run.Drain();
            check("depois da falha, volta a ler", settled == 7);
            s.Press(s.Icons[1], true);
            run.Drain();
            check("botão direito chega ao programa certo", pc.Log.Contains("oculto Dois True"));

            var lost = new FakePc { Broken = true };
            var empty = new HiddenService(lost, lost, run);
            run.Drain();
            empty.Refresh();
            try
            {
                run.Drain();
            }
            catch (InvalidOperationException) { }
            check("sem lista guardada, a falha é mostrada", empty.Failed && empty.Icons == null);
            lost.Broken = false;
            empty.Refresh();
            run.Drain();
            check("e some quando a leitura dá certo", !empty.Failed && empty.Icons.Length == 2);

            string path = Path.Combine(folder, "ocultos-teste.bin");
            File.Delete(path);
            var file = new HiddenIconFile(path);
            check("sem arquivo, nada guardado", file.Load() == null);
            var list = new[] { Icon("Conexão: ação", unchecked((int)0xFFE04040)), Icon("", 0) };
            list[0].Plain = true;
            list[1].Twin = 3;
            file.Save(list);
            var back = file.Load();
            check(
                "arquivo devolve a mesma lista",
                back.Length == 2 && list.Zip(back, (a, b) => a.Same(b)).All(x => x) && back[1].Order == 1 && back[1].Among == 2
            );
            var bytes = File.ReadAllBytes(path);
            check(
                "arquivo cortado em qualquer ponto não derruba nada",
                Enumerable
                    .Range(0, bytes.Length)
                    .All(n =>
                    {
                        File.WriteAllBytes(path, bytes.Take(n).ToArray());
                        return file.Load() == null;
                    })
            );
            bytes[0] = 99;
            File.WriteAllBytes(path, bytes);
            check("arquivo de outra versão é ignorado", file.Load() == null);
            File.Delete(path);
        }
    }
}
