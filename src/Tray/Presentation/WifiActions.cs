using System;
using System.Collections.Generic;
using Winfy.Tray.Application;
using Winfy.Tray.Domain;

namespace Winfy.Tray.Presentation
{
    /// <summary>O que dá para fazer com a rede escolhida: conectar, digitar a senha, desconectar ou esquecer.</summary>
    sealed class WifiActions
    {
        readonly ListView view;
        readonly WifiService wifi;
        readonly Action refill,
            settings,
            forgotten;
        string typed = "";
        bool automatic = true,
            shown;

        /// <param name="refill">Monta a lista de novo.</param>
        /// <param name="settings">Abre as Configurações do Windows.</param>
        public WifiActions(ListView view, WifiService wifi, Action refill, Action settings, Action forgotten)
        {
            this.view = view;
            this.wifi = wifi;
            this.refill = refill;
            this.settings = settings;
            this.forgotten = forgotten;
        }

        /// <summary>Outra rede foi escolhida, ou a lista fechou: a senha digitada não fica guardada.</summary>
        public void Reset()
        {
            typed = "";
            shown = false;
        }

        public IEnumerable<Slot> For(WifiNetwork n, string k, bool busy, bool failed)
        {
            const float half = (ListView.Wide - .7f) / 2;
            if (n.Connected || n.Known)
            {
                yield return new Slot
                {
                    Wide = half,
                    High = 2.7f,
                    Item = view.Keep<TextButton>(k + " ir", b =>
                    {
                        b.Name =
                            n.Connected ? "Desconectar"
                            : busy ? "Conectando…"
                            : "Conectar";
                        b.Main = true;
                        b.Enabled = wifi.Busy == "";
                        b.Run = () =>
                        {
                            if (n.Connected)
                                wifi.Disconnect();
                            else
                                wifi.Connect(n, null, true);
                        };
                    }),
                };
                yield return new Slot
                {
                    Left = half + .7f,
                    Wide = half,
                    High = 2.7f,
                    Beside = true,
                    Item = view.Keep<TextButton>(k + " esquecer", b =>
                    {
                        b.Name = "Esquecer rede";
                        b.Enabled = !busy;
                        b.Run = () =>
                        {
                            wifi.Forget(n.Name);
                            forgotten();
                        };
                    }),
                };
                yield break;
            }
            if (n.Safety == WifiSafety.Company)
            {
                yield return ListView.Row(
                    view.Keep<Note>(k + " nota", l => l.Text = "Esta rede pede usuário e senha. A conexão é feita pelas Configurações."),
                    3
                );
                yield return ListView.Row(view.Keep<TextButton>(k + " ir", b =>
                    {
                        b.Name = "Abrir as Configurações";
                        b.Main = true;
                        b.Run = settings;
                    }), 2.7f);
                yield break;
            }
            bool secret = n.Safety == WifiSafety.Password;
            Action go = () => wifi.Connect(n, secret ? typed : null, automatic);
            if (secret)
                yield return ListView.Row(view.Keep<TextField>(k + " senha", f =>
                    {
                        if (f.Born == 0 || !shown)
                        {
                            f.Focused = true;
                            shown = true;
                            f.Text = "";
                        }
                        f.Placeholder = "Senha da rede (mínimo de 8 caracteres)";
                        f.Name = "Senha";
                        f.Run = () => { };
                        f.Enabled = !busy;
                        f.Edited = () =>
                        {
                            typed = f.Text;
                            refill();
                        };
                        f.Enter = go;
                    }), 2.8f);
            else
                yield return ListView.Row(
                    view.Keep<Note>(k + " nota", l => l.Text = "Rede sem senha: outras pessoas podem ver o que você envia."),
                    2.8f
                );
            yield return new Slot
            {
                Left = .4f,
                Wide = half,
                High = 2.7f,
                Item = view.Keep<Toggle>(k + " auto", t =>
                {
                    t.Name = "Automático";
                    t.IsOn = () => automatic;
                    t.Run = () =>
                    {
                        automatic = !automatic;
                    };
                }),
            };
            yield return new Slot
            {
                Left = half + .7f,
                Wide = half,
                High = 2.7f,
                Beside = true,
                Item = view.Keep<TextButton>(k + " ir", b =>
                {
                    b.Name = busy ? "Conectando…" : "Conectar";
                    b.Main = true;
                    b.Enabled = wifi.Busy == "" && (!secret || WifiService.IsPassword(typed));
                    b.Run = go;
                }),
            };
        }
    }
}
