using System;
using System.Runtime.InteropServices;

namespace Winfy.Tray.Infrastructure
{
    /// <summary>
    /// Aciona um item de uma janela do Windows pela acessibilidade. A biblioteca do .NET não abre menus
    /// e espera 2 segundos pela resposta quando o pedido parte da barra; aqui o limite é escolhido.
    /// </summary>
    static class ShellElement
    {
        const int AutomationId = 30011,
            ClassName = 30012,
            InvokeId = 10000,
            Descendants = 4;

        public static bool OpenMenu(IntPtr window, string automationId, int index)
        {
            return With(window, AutomationId, automationId, index, 2000, item =>
            {
                var id = new Guid("8471df34-aee0-4a01-a7de-7db9af12c296");
                IntPtr menu;
                if (Marshal.QueryInterface(item, ref id, out menu) < 0)
                    return false;
                try
                {
                    return Slot<Do>(menu, 91)(menu) >= 0;
                }
                finally
                {
                    Marshal.Release(menu);
                }
            });
        }

        /// <summary>Aciona e segue: a resposta pode não chegar no prazo, embora o pedido já tenha sido entregue.</summary>
        public static bool Press(IntPtr window, string className, int wait)
        {
            return With(window, ClassName, className, 0, wait, item =>
            {
                var id = new Guid("fb377fbe-8ea6-46d5-9c73-6499642d3059");
                IntPtr invoke;
                if (Slot<Pattern>(item, 14)(item, InvokeId, ref id, out invoke) < 0 || invoke == IntPtr.Zero)
                    return false;
                try
                {
                    Slot<Do>(invoke, 3)(invoke);
                    return true;
                }
                finally
                {
                    Marshal.Release(invoke);
                }
            });
        }

        static bool With(IntPtr window, int property, string value, int index, int wait, Func<IntPtr, bool> act)
        {
            object client = Activator.CreateInstance(Type.GetTypeFromCLSID(new Guid("e22ad333-b25f-460c-83d0-0581107395c9")));
            var second = new Guid("34723aff-0c9d-49d0-9896-7ab52df8cd8a");
            IntPtr unknown = Marshal.GetIUnknownForObject(client),
                automation = IntPtr.Zero,
                root = IntPtr.Zero,
                rule = IntPtr.Zero,
                found = IntPtr.Zero,
                item = IntPtr.Zero,
                text = Marshal.AllocCoTaskMem(24);
            Marshal.GetNativeVariantForObject(value, text);
            try
            {
                int count;
                if (Marshal.QueryInterface(unknown, ref second, out automation) < 0)
                    return false;
                Slot<Put>(automation, 59)(automation, 0); // acionar não precisa levar o foco junto
                if (Slot<ByHandle>(automation, 6)(automation, window, out root) < 0 || root == IntPtr.Zero)
                    return false;
                if (Slot<ByProperty>(automation, 23)(automation, property, text, out rule) < 0)
                    return false;
                if (Slot<Search>(root, 6)(root, Descendants, rule, out found) < 0 || found == IntPtr.Zero)
                    return false;
                if (Slot<Length>(found, 3)(found, out count) < 0 || index >= count)
                    return false;
                if (Slot<Item>(found, 4)(found, index, out item) < 0)
                    return false;
                Slot<Put>(automation, 63)(automation, wait);
                return act(item);
            }
            finally
            {
                VariantClear(text);
                Marshal.FreeCoTaskMem(text);
                foreach (IntPtr p in new[] { item, found, rule, root, automation, unknown })
                    if (p != IntPtr.Zero)
                        Marshal.Release(p);
                Marshal.FinalReleaseComObject(client);
            }
        }

        // Posição de cada comando na tabela da interface, conforme UIAutomationClient.h.
        static T Slot<T>(IntPtr o, int index)
            where T : class
        {
            return Marshal.GetDelegateForFunctionPointer(Marshal.ReadIntPtr(Marshal.ReadIntPtr(o), index * IntPtr.Size), typeof(T)) as T;
        }

        delegate int ByHandle(IntPtr self, IntPtr window, out IntPtr element);
        delegate int ByProperty(IntPtr self, int property, IntPtr value, out IntPtr condition);
        delegate int Search(IntPtr self, int scope, IntPtr condition, out IntPtr found);
        delegate int Length(IntPtr self, out int count);
        delegate int Item(IntPtr self, int index, out IntPtr element);
        delegate int Pattern(IntPtr self, int pattern, ref Guid type, out IntPtr result);
        delegate int Put(IntPtr self, int value);
        delegate int Do(IntPtr self);

        [DllImport("oleaut32.dll")]
        static extern int VariantClear(IntPtr value);
    }
}
