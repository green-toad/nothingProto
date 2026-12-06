using System;
using System.Collections.Generic;
using System.Net.Sockets;
using System.Threading.Tasks;

namespace Nothing.Common
{
    /// <summary>Публичный контракт моста — нужен, чтобы публичный презентер не светил internal-типы.</summary>
    public interface IBridge : IAsyncDisposable
    {
        Task InitializeAsync();
    }

    /// <summary>
    /// Запись о соединении, которую презентер хранит у себя.
    /// Key — сокет-идентификатор (тот же, что мост отдаёт в disconnect-колбэк).
    /// OwnedResources — всё, что презентер создал сам и обязан закрыть ПОСЛЕ моста.
    /// </summary>
    public sealed record ConnectionEntry(
        Socket Key,
        IBridge Bridge,
        IReadOnlyList<IDisposable> OwnedResources);
}
