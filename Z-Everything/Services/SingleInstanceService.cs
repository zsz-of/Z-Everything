using System.IO.Pipes;

namespace ZEverything.Services;

/// <summary>单实例：第二个进程把 --search-url 通过命名管道交给主进程后退出。</summary>
public sealed class SingleInstanceService : IDisposable
{
    private readonly Mutex _mutex;
    private readonly string _pipeName;
    private readonly bool _isPrimary;
    private CancellationTokenSource? _cts;
    private Task? _listener;

    public SingleInstanceService(Action<string> onSearchUrl)
    {
        var sessionId = System.Diagnostics.Process.GetCurrentProcess().SessionId;
        _pipeName = $"Z-Everything_{sessionId}";
        _mutex = new Mutex(true, $@"Local\{_pipeName}", out var createdNew);
        _isPrimary = createdNew;

        if (_isPrimary)
        {
            _cts = new CancellationTokenSource();
            _listener = Task.Run(() => ListenAsync(onSearchUrl, _cts!.Token));
        }
    }

    public bool IsPrimary => _isPrimary;

    public bool TryForward(string url)
    {
        if (_isPrimary)
        {
            return false;
        }

        try
        {
            using var client = new NamedPipeClientStream(".", _pipeName, PipeDirection.Out);
            client.Connect(3000);
            using var writer = new StreamWriter(client) { AutoFlush = true };
            writer.WriteLine($"SEARCH:{url}");
            return true;
        }
        catch (Exception)
        {
            return false;
        }
    }

    private async Task ListenAsync(Action<string> onSearchUrl, CancellationToken token)
    {
        while (!token.IsCancellationRequested)
        {
            try
            {
                using var server = new NamedPipeServerStream(
                    _pipeName,
                    PipeDirection.In,
                    1,
                    PipeTransmissionMode.Byte,
                    PipeOptions.Asynchronous);

                await server.WaitForConnectionAsync(token).ConfigureAwait(false);
                using var reader = new StreamReader(server);
                var line = await reader.ReadLineAsync(token).ConfigureAwait(false);
                if (line is not null && line.StartsWith("SEARCH:", StringComparison.Ordinal))
                {
                    onSearchUrl(line[7..]);
                }
            }
            catch (OperationCanceledException)
            {
                break;
            }
            catch (Exception)
            {
                await Task.Delay(300, token).ConfigureAwait(false);
            }
        }
    }

    public void Dispose()
    {
        if (_cts is not null)
        {
            _cts.Cancel();
            _cts.Dispose();
            _cts = null;
        }

        _listener?.Wait(1000);
        _mutex.Dispose();
    }
}
