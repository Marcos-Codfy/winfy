using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;

namespace Winfy.Tray.Presentation
{
    /// <summary>
    /// Base das listas que abrem a partir do painel: voltar, título, chave, itens que rolam e um botão no pé.
    /// Os itens são guardados pela chave deles, para a animação e o foco sobreviverem a cada atualização.
    /// </summary>
    abstract class ListView : ILiveView
    {
        protected const float Wide = 21,
            High = 20;
        readonly Dictionary<string, Widget> kept = new Dictionary<string, Widget>();
        readonly ScrollArea area = new ScrollArea();
        readonly Action back;
        readonly string title;
        HashSet<string> used;
        bool built;
        protected readonly Func<int> Clock;

        protected ListView(string title, Action back, Func<int> clock)
        {
            this.title = title;
            this.back = back;
            Clock = clock;
        }

        public abstract string Name { get; }
        public abstract void Start();
        public abstract void Tick();
        public abstract void Stop();
        public SizeF Size
        {
            get { return new SizeF(Wide + 2 * Grid.Edge, 2.9f + High + .6f + 2.9f + 2 * Grid.Edge); }
        }

        /// <summary>O mesmo item de antes, ou um novo se ainda não existia.</summary>
        protected T Keep<T>(string key, Action<T> setup)
            where T : Widget, new()
        {
            Widget w;
            if (!kept.TryGetValue(key, out w))
            {
                w = new T { Born = built ? Clock() : 0 };
                kept[key] = w;
            }
            used.Add(key);
            setup((T)w);
            return (T)w;
        }

        protected static Slot Row(Widget w, float high)
        {
            return new Slot
            {
                Item = w,
                Wide = Wide,
                High = high,
            };
        }

        protected abstract IEnumerable<Slot> Rows();
        protected abstract Widget Switch();
        protected abstract TextButton Foot();

        public Widget[] Build(float em, PointF c)
        {
            used = new HashSet<string>();
            var head = Keep<BackButton>("voltar", b => b.Run = back);
            var name = Keep<Label>("titulo", l =>
            {
                l.Text = title;
                l.Strong = true;
                l.Size = 1.15f;
                l.Side = Side.Left;
            });
            var list = new List<Widget> { Grid.At(head, em, c, 0, 0, 2.1f, 2.1f, 1.05f), Grid.At(name, em, c, 2.8f, 0, 12, 2.1f, 0) };
            var flip = Switch();
            if (flip != null)
                list.Add(Grid.At(flip, em, c, Wide - 3.2f, 0, 3.2f, 2.1f, 1));
            Grid.At(area, em, c, 0, 2.9f, Wide, High, 0);
            var rows = Rows().ToArray();
            foreach (var r in rows)
                r.Item.Radius = Math.Min(1.4f, r.High / 2) * em;
            area.Fill(rows, em, Clock());
            list.Add(area);
            list.AddRange(rows.Select(r => r.Item));
            list.Add(Grid.At(Foot(), em, c, 0, 2.9f + High + .6f, Wide, 2.9f, 1.45f));
            foreach (string gone in kept.Keys.Where(k => !used.Contains(k)).ToList())
                kept.Remove(gone);
            built = true;
            return list.ToArray();
        }
    }
}
