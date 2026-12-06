using System;
using System.Collections.Concurrent;
using System.Net.Sockets;
using System.Threading;
using System.Threading.Channels;
using System.Threading.Tasks;

namespace Nothing.Common
{
    public abstract class PresenterBase : IAsyncDisposable
    {
        private readonly ConcurrentDictionary<Socket, ConnectionEntry> _connections = new();
        private readonly Channel<Socket> _deathQueue = Channel.CreateUnbounded<Socket>();
        private readonly CancellationTokenSource _cts = new();
        private Task _accepter = Task.CompletedTask;
        private Task _killer = Task.CompletedTask;
        private int _disposed;

        protected void Start()
        {
            _accepter = Task.Run(AcceptLoopAsync);
            _killer = Task.Run(KillerLoopAsync);
        }

        protected abstract Task<ConnectionEntry> AcceptConnectionAsync(CancellationToken ct);

        protected void RequestDisconnect(Socket socket) => _deathQueue.Writer.TryWrite(socket);

        private async Task AcceptLoopAsync()
        {
            var ct = _cts.Token;
            while (!ct.IsCancellationRequested)
            {
                ConnectionEntry entry;
                try
                {
                    entry = await AcceptConnectionAsync(ct);
                }
                catch (OperationCanceledException) { break; }
                catch (ObjectDisposedException) { break; }
                catch (Exception e)
                {
                    Console.Write(e + "\n");
                    try { await Task.Delay(100, ct); } catch (OperationCanceledException) { break; }
                    continue;
                }

                _connections[entry.Key] = entry;
                _ = InitializeConnectionAsync(entry);
            }
        }

        private async Task InitializeConnectionAsync(ConnectionEntry entry)
        {
            try
            {
                await entry.Bridge.InitializeAsync();
            }
            catch (Exception e)
            {
                Console.Write("не удалось инициализировать соединение: " + e + "\n");
                RequestDisconnect(entry.Key);
            }
        }

        private async Task KillerLoopAsync()
        {
            try
            {
                await foreach (var key in _deathQueue.Reader.ReadAllAsync(_cts.Token))
                {
                    if (_connections.TryRemove(key, out var entry))
                    {
                        Console.Write("kill connection\n");
                        await ReleaseAsync(entry);
                    }
                }
            }
            catch (OperationCanceledException) { }
        }

        private static async Task ReleaseAsync(ConnectionEntry entry)
        {
            try { await entry.Bridge.DisposeAsync(); }
            catch (Exception e) { Console.Write(e + "\n"); }

            foreach (var resource in entry.OwnedResources)
            {
                if (resource is Socket s)
                {
                    try { s.Shutdown(SocketShutdown.Both); } catch { }
                }
                try { resource.Dispose(); } catch { }
            }
        }

        public virtual async ValueTask DisposeAsync()
        {
            if (Interlocked.Exchange(ref _disposed, 1) == 1) return;

            _cts.Cancel();
            try { await _accepter; } catch { }
            try { await _killer; } catch { }

            foreach (var key in _connections.Keys)
            {
                if (_connections.TryRemove(key, out var entry))
                    await ReleaseAsync(entry);
            }

            _deathQueue.Writer.TryComplete();
            _cts.Dispose();
        }
    }
}
