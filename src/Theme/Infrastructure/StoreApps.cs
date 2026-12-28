using System;
using System.Collections.Generic;
using System.Reflection;
using Winfy.Common;
using Winfy.Theme.Domain;

namespace Winfy.Theme.Infrastructure
{
    /// <summary>Apps da Loja que aparecem no menu Iniciar.</summary>
    static class StoreApps
    {
        // Os apps empacotados do menu Iniciar têm "!" na identidade.
        public static List<StoreApp> Read()
        {
            var list = new List<StoreApp>();
            object shell = Activator.CreateInstance(Type.GetTypeFromProgID("Shell.Application"));
            object folder = ShellCom.Call(shell, "NameSpace", BindingFlags.InvokeMethod, "shell:AppsFolder");
            foreach (object item in (System.Collections.IEnumerable)ShellCom.Call(folder, "Items", BindingFlags.InvokeMethod))
            {
                string id = (string)ShellCom.Call(item, "Path", BindingFlags.GetProperty);
                if (id.Contains("!") && !id.Contains("\\"))
                    list.Add(new StoreApp { aumid = id, name = (string)ShellCom.Call(item, "Name", BindingFlags.GetProperty) });
            }
            return list;
        }
    }
}
