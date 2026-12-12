using System;
using System.IO;
using System.Threading;
using System.Threading.Channels;
using System.Threading.Tasks;
using Nothing.Loger;

namespace Nothing.Common
{
    internal abstract class EndpointBase : IAsyncDisposable
    {
        private const int BufferSize = 8192;

        private readonly Channel<byte[]> _output = Channel.CreateUnbounded<byte[]>();

        private readonly CancellationTokenSource _cts = new();
        private Task _readTask = Task.CompletedTask;

        private int _disposed;

        protected Stream Stream { get; }
        protected CancellationToken Token => _cts.Token;
        protected readonly LoggerDevice logger;

        public ChannelReader<byte[]> Output => _output.Reader;

        public Task Completion => _readTask;

        protected EndpointBase(Stream stream, LoggerDevice logger)
        {
            Stream = stream;
            this.logger = logger;
        }

        protected void StartReading()
        {
            _readTask = Task.Run(ReadLoopAsync);
        }

        public async Task WriteAsync(byte[] content)
        {
            await Stream.WriteAsync(content, _cts.Token);
        }

        private async Task ReadLoopAsync()
        {
            byte[] buffer = new byte[BufferSize];
            try
            {
                while (!_cts.IsCancellationRequested)
                {
                    int read = await Stream.ReadAsync(buffer, _cts.Token);
                    if (read == 0) break;

                    await _output.Writer.WriteAsync(buffer.AsSpan(0, read).ToArray(), _cts.Token);
                }
            }
            catch (OperationCanceledException) { }
            catch (Exception e)
            {
                logger.Error(this, e, "ошибка при чтении:");
            }
            finally
            {
                _output.Writer.TryComplete();
            }
        }

        public virtual async ValueTask DisposeAsync()
        {
            if (Interlocked.Exchange(ref _disposed, 1) == 1) return;

            _cts.Cancel();
            try { await _readTask; } catch { }
            _output.Writer.TryComplete();

            try { await Stream.DisposeAsync(); } catch { }
            _cts.Dispose();
        }
    }
}
