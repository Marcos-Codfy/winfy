using System;
using System.Linq;
using Winfy.Tray.Application;
using Winfy.Tray.Domain;

namespace Winfy.Tray.Tests
{
    /// <summary>A bandeja só se redesenha quando algo que ela mostra mudou.</summary>
    static class StateTests
    {
        public static void Run(Action<string, bool> check)
        {
            check("estado igual a uma cópia", new TrayState().Same(new TrayState().Copy()));
            foreach (var field in typeof(TrayState).GetFields())
            {
                TrayState a = new TrayState(),
                    b = new TrayState();
                field.SetValue(b, Other(field.FieldType, field.GetValue(b)));
                check("mudança em " + field.Name + " é notada", !a.Same(b) && !b.Same(a));
            }

            var run = new FakeRunner { Now = 1000 };
            var store = new TrayStore(run);
            int told = 0;
            store.Changed += () => told++;
            Action<int> read = percent =>
            {
                store.Read("energia", () => s => s.Battery = percent);
                run.Drain();
            };
            read(50);
            check("a primeira leitura desenha", told == 1);
            read(50);
            read(50);
            check("leitura igual não redesenha", told == 1);
            read(49);
            check("leitura nova redesenha", told == 2 && store.State.Battery == 49);
        }

        static object Other(Type type, object now)
        {
            type = Nullable.GetUnderlyingType(type) ?? type;
            if (type == typeof(bool))
                return !(now as bool? ?? false);
            if (type == typeof(int))
                return (int)now + 1;
            if (type == typeof(double))
                return (double)now + .5;
            if (type == typeof(string))
                return now + "x";
            if (type == typeof(byte[]))
                return new byte[] { 1 };
            return Enum.GetValues(type).Cast<object>().First(v => !v.Equals(now));
        }
    }
}
