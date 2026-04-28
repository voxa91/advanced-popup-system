using System;
using UnityEngine;

namespace Popups
{
    /// <summary>
    /// Reference to a loaded-and-instantiated popup asset.
    /// <see cref="Dispose"/> performs source-specific cleanup
    /// (Addressables.ReleaseInstance / Object.Destroy / etc.).
    /// </summary>
    public interface IPopupAssetHandle : IDisposable
    {
        GameObject Instance { get; }
        bool IsDisposed { get; }
    }
}
