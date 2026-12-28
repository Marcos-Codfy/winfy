using System;
using Winfy.App.Application;
using Winfy.Pointer.Application;
using Winfy.Theme.Application;

namespace Winfy.App.Presentation
{
    /// <summary>O que a janela usa para atender a página. É montado em Program.cs.</summary>
    sealed class WindowServices
    {
        public ICursors Cursors;
        public ThemeService Theme;
        public IComputer Computer;
        public IConfigStore Configs;
        public IStepLog Steps;
        public Action<Exception> Log;
        public bool Admin;
    }
}
