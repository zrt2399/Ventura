using System;
using System.Net.Sockets;
using System.Threading;
using System.Threading.Tasks;

namespace Ventura.Models.Communication
{
    public class TcpClientChannel : CommunicationBase
    {
        private TcpClient? _client;
        private CancellationTokenSource? _cts;

        public string ServerIp { get; set; } = "127.0.0.1";
        public int ServerPort { get; set; } = 8080;

        public async override Task StartAsync()
        {
            if (IsRunning)
            {
                return;
            }  
            try
            {
                _client = new TcpClient();
                await _client.ConnectAsync(ServerIp, ServerPort).WaitAsync(TimeSpan.FromSeconds(5));
                _cts = new CancellationTokenSource();

                IsRunning = true;
                LocalEndpoint = _client.Client.LocalEndPoint?.ToString() ?? "Unknown";

                var endpoint = _client.Client.RemoteEndPoint?.ToString() ?? $"{ServerIp}:{ServerPort}";
                OnLogMessage($"Connected to {endpoint}");
                _ = ReceiveDataAsync(_cts.Token);
            }
            catch (TimeoutException)
            {
                OnLogMessage("Connect timeout.");
                await StopAsync();
            }
            catch (Exception ex)
            {
                OnLogMessage($"Connect error: {ex.Message}");
                await StopAsync();
            }
        }

        private async Task ReceiveDataAsync(CancellationToken token)
        {
            try
            {
                var stream = _client!.GetStream();
                while (!token.IsCancellationRequested && _client.Connected)
                {
                    var buffer = new byte[8192];
                    var read = await stream.ReadAsync(buffer, token);
                    if (read == 0)
                    {
                        break;
                    }
                    var data = new byte[read];
                    Array.Copy(buffer, data, read);
                    OnDataReceived(data, "Server");
                }
            }
            catch (Exception) { }
            finally
            {
                await StopAsync();
            }
        }

        public override Task StopAsync()
        {
            _cts?.Cancel();
            _client?.Close();
            IsRunning = false;
            LocalEndpoint = null;
            OnLogMessage("TCP Client disconnected.");
            return Task.CompletedTask;
        }

        public async override Task SendAsync(byte[] data, string? targetId = null)
        {
            if (_client?.Connected == true)
            {
                try
                {
                    await _client.GetStream().WriteAsync(data.AsMemory());
                }
                catch (Exception ex)
                {
                    OnLogMessage($"Send error: {ex.Message}");
                }
            }
        }
    }
}