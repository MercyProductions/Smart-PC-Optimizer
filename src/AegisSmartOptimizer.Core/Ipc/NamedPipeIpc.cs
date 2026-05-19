using System.IO.Pipes;
using System.Text;
using System.Text.Json;
using AegisSmartOptimizer.Core.Contracts;

namespace AegisSmartOptimizer.Core.Ipc;

public sealed class NamedPipeIpcClient
{
    private readonly string _pipeName;

    public NamedPipeIpcClient(string pipeName = "AegisSmartOptimizer.Core")
    {
        _pipeName = pipeName;
    }

    public async Task<IpcResponse> SendAsync(string action, object payload, int timeoutMs = 2500, CancellationToken cancellationToken = default)
    {
        var request = new IpcEnvelope(Guid.NewGuid().ToString("N"), action, DateTimeOffset.Now, JsonSerializer.Serialize(payload));
        using var timeout = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        timeout.CancelAfter(timeoutMs);

        await using var pipe = new NamedPipeClientStream(".", _pipeName, PipeDirection.InOut, PipeOptions.Asynchronous);
        await pipe.ConnectAsync(timeoutMs, timeout.Token);
        await using var writer = new StreamWriter(pipe, Encoding.UTF8, leaveOpen: true) { AutoFlush = true };
        using var reader = new StreamReader(pipe, Encoding.UTF8, leaveOpen: true);
        await writer.WriteLineAsync(JsonSerializer.Serialize(request));
        var responseLine = await reader.ReadLineAsync(timeout.Token);
        return JsonSerializer.Deserialize<IpcResponse>(responseLine ?? string.Empty) ?? new IpcResponse(request.Id, false, "Invalid IPC response.", string.Empty);
    }
}

public sealed class NamedPipeIpcServer
{
    private readonly string _pipeName;
    private readonly Func<IpcEnvelope, CancellationToken, Task<IpcResponse>> _handler;

    public NamedPipeIpcServer(Func<IpcEnvelope, CancellationToken, Task<IpcResponse>> handler, string pipeName = "AegisSmartOptimizer.Core")
    {
        _handler = handler;
        _pipeName = pipeName;
    }

    public async Task RunAsync(CancellationToken cancellationToken = default)
    {
        while (!cancellationToken.IsCancellationRequested)
        {
            var pipe = new NamedPipeServerStream(_pipeName, PipeDirection.InOut, 4, PipeTransmissionMode.Byte, PipeOptions.Asynchronous);
            await pipe.WaitForConnectionAsync(cancellationToken);
            _ = Task.Run(() => HandleClientAsync(pipe, cancellationToken), cancellationToken);
        }
    }

    private async Task HandleClientAsync(NamedPipeServerStream pipe, CancellationToken cancellationToken)
    {
        await using (pipe)
        {
            using var reader = new StreamReader(pipe, Encoding.UTF8, leaveOpen: true);
            await using var writer = new StreamWriter(pipe, Encoding.UTF8, leaveOpen: true) { AutoFlush = true };
            var line = await reader.ReadLineAsync(cancellationToken);
            if (string.IsNullOrWhiteSpace(line))
            {
                return;
            }

            IpcResponse response;
            try
            {
                var request = JsonSerializer.Deserialize<IpcEnvelope>(line);
                response = request is null
                    ? new IpcResponse(string.Empty, false, "Malformed request.", string.Empty)
                    : await _handler(request, cancellationToken);
            }
            catch (Exception ex)
            {
                response = new IpcResponse(string.Empty, false, ex.Message, string.Empty);
            }

            await writer.WriteLineAsync(JsonSerializer.Serialize(response));
        }
    }
}
