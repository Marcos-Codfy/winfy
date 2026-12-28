using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Winfy.App.Application;
using Winfy.Common;
using Winfy.Theme.Domain;

namespace Winfy.App.Presentation
{
    /// <summary>Atende os pedidos da página: cada mensagem vira uma chamada a um serviço.</summary>
    sealed class PageRequests
    {
        readonly WindowServices services;
        readonly Action<string, object> reply;
        readonly Func<Task> shoot;
        readonly Action finish;
        Catalog catalog;

        /// <summary>Aplicando ou restaurando: a janela não pode fechar no meio.</summary>
        public bool Busy { get; private set; }

        /// <param name="reply">Envia uma resposta à página: tipo e conteúdo.</param>
        /// <param name="shoot">Grava a imagem da página, quando ela foi pedida na linha de comando.</param>
        /// <param name="finish">Chamado depois de aplicar, no lugar da resposta; nulo mantém a janela aberta.</param>
        public PageRequests(WindowServices services, Action<string, object> reply, Func<Task> shoot, Action finish)
        {
            this.services = services;
            this.reply = reply;
            this.shoot = shoot;
            this.finish = finish;
        }

        public async Task Answer(Dictionary<string, object> msg)
        {
            switch ((string)msg["type"])
            {
                case "home":
                    SendHome();
                    break;
                case "catalog":
                    await SendCatalog();
                    break;
                case "save":
                    services.Configs.Write(ConfigName.Pointer, (string)msg["config"]);
                    break;
                case "theme.save":
                    services.Configs.Write(ConfigName.Windows, (string)msg["config"]);
                    break;
                case "restore":
                    services.Cursors.Restore();
                    reply("restored", null);
                    break;
                case "theme.restore":
                    await Work(services.Theme.Restore);
                    reply("restored", null);
                    break;
                case "apply":
                    ApplyCursors(msg);
                    break;
                case "theme.apply":
                    await ApplyTheme(msg);
                    msg = null;
                    FreeMemory();
                    break;
                case "shot":
                    await shoot();
                    break;
                case "error":
                    throw new InvalidOperationException((string)msg["text"]);
            }
        }

        void SendHome()
        {
            services.Steps.Mark("tela pronta");
            reply(
                "state",
                new
                {
                    cursor = services.Configs.Read(ConfigName.Pointer),
                    theme = services.Configs.Read(ConfigName.Windows),
                    applied = services.Theme.Applied,
                    cursorApplied = services.Cursors.Applied,
                    admin = services.Admin,
                }
            );
        }

        async Task SendCatalog()
        {
            await StaTask.Run(() => catalog = services.Computer.ReadCatalog());
            services.Steps.Mark("programas lidos");
            reply(
                "catalog",
                new
                {
                    iconKeys = services.Theme.StoredIcons.Keys,
                    catalog.logos,
                    desktop = services.Computer.ReadDesktop(catalog),
                    apps = catalog.apps.Select(a => new
                    {
                        a.id,
                        a.name,
                        a.icon,
                    }),
                    types = catalog.types,
                }
            );
            foreach (var a in catalog.apps)
                a.icon = null; // a página já recebeu as imagens
            catalog.logos.Clear();
            FreeMemory();
        }

        void ApplyCursors(Dictionary<string, object> msg)
        {
            services.Steps.Mark("ponteiro desenhado");
            services.Cursors.Apply(CursorReader.Read((IEnumerable)msg["cursors"]), Convert.ToInt32(msg["size"]));
            services.Steps.Mark("ponteiro aplicado");
            services.Steps.Save();
            Done(0);
        }

        async Task ApplyTheme(Dictionary<string, object> msg)
        {
            services.Steps.Mark("desenhos prontos");
            var request = ThemeRequestReader.Read(msg, catalog, services.Theme.StoredIcons);
            await Work(() => services.Theme.Apply(request));
            services.Steps.Mark("fim");
            services.Steps.Save();
            Done(services.Theme.Failed.Count);
        }

        // As mensagens com imagens passam de 10 MB cada, e o .NET demora a devolver blocos desse tamanho.
        static void FreeMemory()
        {
            System.Runtime.GCSettings.LargeObjectHeapCompactionMode = System.Runtime.GCLargeObjectHeapCompactionMode.CompactOnce;
            GC.Collect();
        }

        async Task Work(Action work)
        {
            Busy = true;
            try
            {
                await StaTask.Run(work);
            }
            finally
            {
                Busy = false;
            }
        }

        void Done(int failed)
        {
            if (finish != null)
                finish();
            else
                reply("applied", new { failed = failed, iconKeys = services.Theme.StoredIcons.Keys });
        }
    }
}
