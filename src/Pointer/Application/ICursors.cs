using System.Collections.Generic;
using Winfy.Pointer.Domain;

namespace Winfy.Pointer.Application
{
    /// <summary>Ponteiros do mouse em uso no Windows.</summary>
    interface ICursors
    {
        /// <summary>O ponteiro do Winfy é o que está em uso.</summary>
        bool Applied { get; }
        void Apply(IEnumerable<CursorAsset> assets, int size);
        void Restore();
    }
}
