using System;
using System.Collections.Generic;
using System.Linq;
using Winfy.Theme.Application;
using Winfy.Theme.Domain;

namespace Winfy.Tests
{
    /// <summary>Aplicar o tema e voltar ao original: a ordem das etapas é o que garante a volta.</summary>
    static class ThemeTests
    {
        static readonly string[] Palette = { "#ffffff", "#ffd0a0", "#ff9838", "#ff6b00", "#c04000", "#802000", "#401000" };
        static readonly string[] Changes = { "fundo", "cores", "icones", "terminal", "barra", "menu", "atalhos do menu" };

        public static void Run(Action<string, bool> check)
        {
            var pc = new FakeWindows();
            var theme = new ThemeService(pc.Parts, true);
            theme.Apply(Request());
            check("o retrato é gravado antes de qualquer mudança", Changes.All(c => pc.At(c) > pc.At("retrato")));
            check(
                "arquivos novos vêm antes do retrato",
                pc.At("grava icones") < pc.At("retrato") && pc.At("guarda fundo") < pc.At("retrato")
            );
            check(
                "o retrato guarda o Windows de antes",
                pc.Saved.Values[0].Data == "azul do Windows" && pc.Saved.Wallpapers["monitor"] == "antes.png"
            );
            check("atalhos recusados são informados", theme.Failed.Single() == "protegido.lnk" && theme.Applied);
            check(
                "os atalhos são avisados depois do cache de ícones",
                pc.Log.LastIndexOf("lembra os atalhos") > pc.Log.FindLastIndex(l => l.StartsWith("avisa"))
            );
            check("sem mudança de cor não avisa de novo", pc.Log.Count(l => l.StartsWith("avisa")) == 1);

            theme.Apply(Request());
            check("a segunda aplicação não troca o retrato", pc.Saved.Values.Count == 2 && pc.Saved.Values[0].Data == "azul do Windows");
            theme.Restore();
            check("voltar ao original devolve as cores e apaga o retrato", pc.Color == "azul do Windows" && !theme.Applied);
            check(
                "as opções da barra saem antes do recorte",
                pc.At("desliga barra") < pc.At("barra inteira") && pc.At("barra inteira") < pc.At("barra opaca")
            );
            check(
                "a volta também avisa os atalhos por último",
                pc.Log.LastIndexOf("lembra os atalhos") > pc.Log.FindLastIndex(l => l.StartsWith("avisa"))
            );
            check("o console volta às cores de antes", pc.Console == "preto do Windows");
            int steps = pc.Log.Count;
            theme.Restore();
            check("voltar sem nada aplicado não faz nada", pc.Log.Count == steps);

            foreach (string step in new[] { "guarda fundo", "grava icones", "retrato" })
            {
                pc = new FakeWindows { FailAt = step };
                bool failed = CoreTests.Throws<InvalidOperationException>(() => new ThemeService(pc.Parts, true).Apply(Request()));
                check("falha em '" + step + "' não toca no Windows", failed && !Changes.Any(pc.Log.Contains));
            }
            pc = new FakeWindows();
            pc.Saved = new ThemeBackup(); // retrato de uma versão que ainda não cuidava do console
            pc.Saved.Values.Add(new SavedValue { Key = "cor", Data = "azul do Windows" });
            theme = new ThemeService(pc.Parts, true);
            theme.Apply(Request());
            bool dressed = pc.Console == "tema";
            theme.Restore();
            check("retrato antigo ganha o console antes da troca", dressed && pc.Console == "preto do Windows");
            pc = new FakeWindows { FailAt = "barra" };
            theme = new ThemeService(pc.Parts, true);
            CoreTests.Throws<InvalidOperationException>(() => theme.Apply(Request()));
            pc.FailAt = null;
            theme.Restore();
            check("falha no meio da aplicação ainda tem volta", pc.Color == "azul do Windows");
            pc = new FakeWindows();
            theme = new ThemeService(pc.Parts, true);
            theme.Apply(Request());
            pc.FailAt = "fundo de antes";
            CoreTests.Throws<InvalidOperationException>(theme.Restore);
            check("falha no meio da volta mantém o retrato", theme.Applied);

            pc = new FakeWindows { ColorsDrift = true };
            new ThemeService(pc.Parts, true).Apply(Request());
            check("cor regravada pelo Windows é corrigida e avisada", pc.Log.Count(l => l.StartsWith("avisa")) == 2);
            pc = new FakeWindows();
            var plain = Request();
            plain.Icons = null;
            plain.Terminal = false;
            new ThemeService(pc.Parts, false).Apply(plain);
            check(
                "ícones originais e terminal desligado são desfeitos",
                pc.At("icones de antes") > 0 && pc.At("icones") < 0 && pc.At("tira terminal") > 0
            );
            check("sem administrador os arquivos antigos ficam", pc.At("limpa fundos") < 0);
            pc = new FakeWindows();
            theme = new ThemeService(pc.Parts, false);
            theme.Apply(Request());
            pc.Saved.IconValues.Add(new SavedValue { Machine = true });
            check(
                "ícones de todos os usuários só voltam com administrador",
                CoreTests.Throws<InvalidOperationException>(theme.Restore) && pc.At("desliga barra") < 0
            );

            Colors(check);
        }

        static void Colors(Action<string, bool> check)
        {
            var p = new AccentPalette(Palette);
            check(
                "cor de destaque no formato do Windows",
                p.Accent == unchecked((int)0xFF006BFF)
                    && p.StartMenu == unchecked((int)0xFF0040C0)
                    && p.Border == unchecked((int)0xC4FF6B00)
            );
            check(
                "paleta em bytes",
                p.Bytes.Length == 32 && p.Bytes[12] == 0xFF && p.Bytes[13] == 0x6B && p.Bytes[14] == 0 && p.Bytes[28] == 0x88
            );
            foreach (
                var wrong in new[]
                {
                    null,
                    new string[0],
                    Palette.Take(6).ToArray(),
                    Palette.Take(6).Concat(new[] { "laranja" }).ToArray(),
                    Palette.Take(6).Concat(new[] { "#zzzzzz" }).ToArray(),
                    Palette.Take(6).Concat(new string[] { null }).ToArray(),
                }
            )
                check("paleta inválida é recusada", CoreTests.Throws<ArgumentException>(() => new AccentPalette(wrong)));
        }

        static ThemeRequest Request()
        {
            return new ThemeRequest
            {
                Wallpaper = "v1-0cs",
                Palette = Palette,
                IconKey = "a",
                Icons = new Dictionary<string, List<KeyValuePair<int, byte[]>>>(),
                Terminal = true,
                Islands = true,
            };
        }
    }
}
