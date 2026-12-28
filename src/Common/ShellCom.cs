using System;
using System.Reflection;

namespace Winfy.Common
{
    /// <summary>Automação do Explorer (Shell.Application e janelas abertas).</summary>
    static class ShellCom
    {
        /// <summary>Abre um programa pelo Explorer: ele roda como usuário comum mesmo se o Winfy for administrador.</summary>
        public static void StartAsUser(string file, string arguments)
        {
            object windows = Activator.CreateInstance(Type.GetTypeFromCLSID(new Guid("9BA05972-F6A8-11CF-A442-00A0C90A8F39")));
            var find = new object[] { 0, null, 8, 0, 1 }; // a janela da área de trabalho
            object item = Call(windows, "FindWindowSW", BindingFlags.InvokeMethod, find);
            object document = Call(item, "Document", BindingFlags.GetProperty);
            object shell = Call(document, "Application", BindingFlags.GetProperty);
            Call(shell, "ShellExecute", BindingFlags.InvokeMethod, file, arguments);
        }

        public static object Call(object target, string name, BindingFlags kind, params object[] args)
        {
            return target.GetType().InvokeMember(name, kind, null, target, args);
        }
    }
}
