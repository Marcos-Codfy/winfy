using System;
using System.Collections.Generic;
using System.Drawing;
using Winfy.Tray.Application;
using Winfy.Tray.Domain;

namespace Winfy.Tray.Presentation
{
    sealed class ProjectView : IPopupView
    {
        readonly TrayService pc;
        readonly Action back;

        public ProjectView(TrayService service, Action back)
        {
            pc = service;
            this.back = back;
        }

        public string Name
        {
            get { return "projetar"; }
        }
        public SizeF Size
        {
            get { return new SizeF(17 + 2 * Grid.Edge, 2.8f + 4 * 3.9f - .7f + 2 * Grid.Edge); }
        }

        public Widget[] Build(float em, PointF c)
        {
            var list = new List<Widget>
            {
                Grid.At(new BackButton { Run = back }, em, c, 0, 0, 2.1f, 2.1f, 1.05f),
                Grid.At(
                    new Label
                    {
                        Text = "Projetar",
                        Strong = true,
                        Size = 1.15f,
                    },
                    em,
                    c,
                    2,
                    0,
                    13,
                    2.1f,
                    0
                ),
            };
            var rows = new[]
            {
                Tuple.Create("screen", "Só a tela deste PC", ProjectMode.Internal),
                Tuple.Create("clone", "Duplicar", ProjectMode.Clone),
                Tuple.Create("project", "Estender", ProjectMode.Extend),
                Tuple.Create("second", "Só a outra tela", ProjectMode.External),
            };
            for (int i = 0; i < rows.Length; i++)
            {
                var r = rows[i];
                RowTile w = null;
                w = Grid.At(
                    new RowTile
                    {
                        Icon = r.Item1,
                        Name = r.Item2,
                        IsOn = () => pc.State.Project == r.Item3,
                        State = () => pc.State,
                    },
                    em,
                    c,
                    0,
                    2.8f + i * 3.9f,
                    17,
                    3.2f,
                    1.6f
                );
                w.Run = () =>
                {
                    w.Tell(r.Item1, true, Environment.TickCount);
                    pc.SetProjection(r.Item3);
                };
                list.Add(w);
            }
            return list.ToArray();
        }
    }
}
