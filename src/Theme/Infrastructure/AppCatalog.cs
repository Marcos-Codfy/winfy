using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Threading;
using Winfy.Common;
using Winfy.Theme.Application;
using Winfy.Theme.Domain;

namespace Winfy.Theme.Infrastructure
{
    /// <summary>Levanta os atalhos, os apps da Loja e os tipos de arquivo deste computador, com os logos originais.</summary>
    sealed class AppCatalog
    {
        const int PinFolders = 3; // as três primeiras pastas são lidas sem as subpastas
        readonly LogoCache cache;
        readonly IStepLog steps;

        public AppCatalog(LogoCache cache, IStepLog steps)
        {
            this.cache = cache;
            this.steps = steps;
        }

        /// <param name="original">Devolve o arquivo de onde ler o logo original de um atalho já personalizado.</param>
        public Catalog Read(Func<string, string> original)
        {
            var catalog = new Catalog { logos = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase) };
            // Três leituras ao mesmo tempo. As APIs do Explorer pedem uma thread STA para cada uma.
            Dictionary<StoreApp, byte[]> store = null;
            var types = new Reading(() => catalog.types = FileTypes.Read(catalog.logos, cache));
            var packaged = new Reading(() =>
                store = StoreApps.Read().ToDictionary(a => a, a => cache.Png(@"shell:AppsFolder\" + a.aumid, null))
            );
            catalog.apps = Apps(original);
            steps.Mark("atalhos");
            packaged.Wait();
            steps.Mark("apps da Loja");
            AddStore(catalog.apps, store);
            types.Wait();
            steps.Mark("tipos de arquivo");
            cache.Save();
            return catalog;
        }

        static string[] ShortcutFolders()
        {
            string roaming = Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData);
            return new[]
            {
                Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory),
                Environment.GetFolderPath(Environment.SpecialFolder.CommonDesktopDirectory),
                Path.Combine(roaming, @"Microsoft\Internet Explorer\Quick Launch\User Pinned\TaskBar"),
                Environment.GetFolderPath(Environment.SpecialFolder.Programs),
                Environment.GetFolderPath(Environment.SpecialFolder.CommonPrograms),
            };
        }

        /// <param name="original">Devolve o arquivo de onde ler o logo original de um atalho já personalizado.</param>
        List<AppEntry> Apps(Func<string, string> original)
        {
            string own = AppPaths.Program;
            var byLogo = new Dictionary<string, AppEntry>();
            var folders = ShortcutFolders();
            for (int i = 0; i < folders.Length; i++)
            {
                string dir = folders[i];
                if (!Directory.Exists(dir))
                    continue;
                foreach (
                    string file in Directory.GetFiles(
                        dir,
                        "*",
                        i < PinFolders ? SearchOption.TopDirectoryOnly : SearchOption.AllDirectories
                    )
                )
                {
                    string ext = Path.GetExtension(file).ToLowerInvariant();
                    if (ext != ".lnk" && ext != ".url")
                        continue;
                    if (file.StartsWith(StartMenu.Folder + "\\", StringComparison.OrdinalIgnoreCase))
                        continue; // criados pelo próprio tema
                    try
                    {
                        string source = original(file);
                        string target = ShellLink.Target(source);
                        if (string.Equals(target, own, StringComparison.OrdinalIgnoreCase))
                            continue; // o Winfy já nasceu no estilo
                        string themeIcon =
                            Path.GetFileName(file) == "File Explorer.lnk" ? "explorador"
                            : Directory.Exists(target) && ShellLink.Icon(source) == "" ? "pasta"
                            : null;
                        bool folder = themeIcon != null; // desenho do próprio tema, sem logo
                        byte[] png = folder ? null : cache.Png(source, target);
                        if (png == null && !folder)
                            continue;
                        string id = folder ? themeIcon : "app-" + ContentHash.Of(png);
                        AppEntry app;
                        if (!byLogo.TryGetValue(id, out app))
                            byLogo[id] = app = new AppEntry
                            {
                                id = id,
                                name = Path.GetFileNameWithoutExtension(file),
                                icon = folder ? null : Convert.ToBase64String(png),
                            };
                        app.files.Add(file);
                    }
                    catch (COMException) { } // atalho inválido fica como está
                    catch (IOException) { }
                    catch (UnauthorizedAccessException) { }
                }
            }
            return byLogo.Values.ToList();
        }

        /// <summary>Trabalho em outra thread; o erro aparece para quem espera.</summary>
        sealed class Reading
        {
            readonly Thread thread;
            Exception error;

            public Reading(Action work)
            {
                thread = new Thread(() =>
                {
                    try
                    {
                        work();
                    }
                    catch (Exception ex)
                    {
                        error = ex;
                    }
                });
                thread.SetApartmentState(ApartmentState.STA);
                thread.Start();
            }

            public void Wait()
            {
                thread.Join();
                if (error != null)
                    throw new InvalidOperationException("Falha ao ler os programas deste computador.", error);
            }
        }

        static void AddStore(List<AppEntry> apps, Dictionary<StoreApp, byte[]> store)
        {
            foreach (var pair in store)
            {
                if (pair.Value == null)
                    continue;
                string id = "app-" + ContentHash.Of(pair.Value);
                var entry = apps.FirstOrDefault(a => a.id == id);
                if (entry == null)
                    apps.Add(
                        entry = new AppEntry
                        {
                            id = id,
                            name = pair.Key.name,
                            icon = Convert.ToBase64String(pair.Value),
                        }
                    );
                entry.store.Add(pair.Key);
            }
        }
    }
}
