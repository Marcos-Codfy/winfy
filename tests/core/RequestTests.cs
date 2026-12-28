using System;
using System.Collections.Generic;
using System.Linq;
using System.Web.Script.Serialization;
using Winfy.App.Application;
using Winfy.App.Presentation;
using Winfy.Theme.Domain;
using Winfy.Theme.Infrastructure;

namespace Winfy.Tests
{
    /// <summary>O que a página pede e o que o Winfy aceita dela.</summary>
    static class RequestTests
    {
        const string Base =
            "'wallpaper':'v1-0cs','palette':['#000000'],'lightApps':false,'lightSystem':true,'solidTaskbar':false,'taskbarAlpha':200,'colorTaskbar':false,'colorTitles':true,"
            + "'taskbarLeft':false,'islands':true,'tray':'vidro','barLook':null,'notices':null,'terminal':true";
        const string Icons =
            ",'iconKey':'k','icons':{'app-1':[{'size':16,'data':'AQI='}]},'folders':{'Projetos':'pasta'},'startIcon':true,'programs':true,'types':{'.txt':'txt','.invasor':'txt','Unknown':'txt'}";

        public static void Run(Action<string, bool> check)
        {
            var catalog = new Catalog
            {
                apps = new List<AppEntry> { App("app-1", "C:\\um.lnk"), App("app-2", "C:\\dois.lnk") },
                types = new List<FileTypeEntry> { new FileTypeEntry { key = ".txt" } },
            };
            var none = new Dictionary<string, string>();

            var r = ThemeRequestReader.Read(Message(Base + ",'iconKey':null"), catalog, none);
            check(
                "sem ícones do tema",
                r.Icons == null && r.IconDir == null && r.Shortcuts.Count == 0 && r.LightSystem && r.TaskbarAlpha == 200
            );
            check("mensagem antiga, sem roletas, é aceita", r.Wheels == null && r.Tray == "vidro");
            r = ThemeRequestReader.Read(Message(Base + Icons), catalog, none);
            check("ícones chegam inteiros", r.Icons["app-1"][0].Key == 16 && r.Icons["app-1"][0].Value.SequenceEqual(new byte[] { 1, 2 }));
            check("só muda atalho que tem desenho", r.Shortcuts.Count == 1 && r.Shortcuts["C:\\um.lnk"] == "app-1");
            check("tipo de arquivo fora do catálogo é ignorado", r.Types.Count == 2 && !r.Types.ContainsKey(".invasor"));
            r = ThemeRequestReader.Read(Message(Base + Icons.Replace("'programs':true", "'programs':false")), catalog, none);
            check(
                "programas desligados não mudam atalhos",
                r.Shortcuts.Count == 0 && r.Types.Count == 0 && r.Folders["Projetos"] == "pasta"
            );
            string kept = Base + Icons.Replace("{'app-1':[{'size':16,'data':'AQI='}]}", "null");
            check(
                "conjunto guardado que sumiu é recusado",
                CoreTests.Throws<InvalidOperationException>(() => ThemeRequestReader.Read(Message(kept), catalog, none))
            );

            check(
                "perfil sem área de trabalho não derruba o app",
                !DesktopItems.Folders("").Any() && !DesktopItems.Folders(@"C:\não\existe").Any()
            );

            var normal = new WindowOptions(new string[0]);
            var apply = new WindowOptions(new[] { "--aplicar", "windows" });
            var shot = new WindowOptions(new[] { "--tela", "barra@claro", "a.png", "900", "700" });
            check("abertura normal", !normal.Automatic && !normal.Apply && normal.Hash == "");
            check("aplicar e fechar", apply.Apply && apply.Hash == "#windows");
            check("captura nunca aplica", shot.Automatic && !shot.Apply && shot.ShotFile == "a.png" && shot.Size.Width == 900);
        }

        static AppEntry App(string id, string file)
        {
            return new AppEntry { id = id, files = { file } };
        }

        static Dictionary<string, object> Message(string text)
        {
            return new JavaScriptSerializer().Deserialize<Dictionary<string, object>>("{" + text + "}");
        }
    }
}
