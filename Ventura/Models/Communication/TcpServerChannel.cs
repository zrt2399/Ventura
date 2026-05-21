using System;
using System.Collections.Concurrent;
using System.Linq;
using System.Net;
using System.Net.Sockets;
using System.Threading;
using System.Threading.Tasks;
using Avalonia.Threading;

namespace Ventura.Models.Communication
{
    public class TcpServerChannel : CommunicationBase
    {
        private TcpListener? _listener;
        private CancellationTokenSource? _cts;
        private readonly ConcurrentDictionary<string, TcpClient> _clients = [];

        public string IpAddress { get; set; } = "127.0.0.1";
        public int Port { get; set; } = 8080;

        public override bool IsServer { get; } = true;

        public async override Task StartAsync()
        {
            if (IsRunning)
            {
                return;
            }

            try
            {
                _listener = new TcpListener(IPAddress.Parse(IpAddress), Port);
                _listener.Start();
                _cts = new CancellationTokenSource();
                IsRunning = true;
                LocalEndpoint = _listener.LocalEndpoint.ToString();

                OnLogMessage($"TCP Server listening on {IpAddress}:{Port}");
                _ = AcceptClientsAsync(_cts.Token);
            }
            catch (Exception ex)
            {
                OnLogMessage($"Error starting TCP Server: {ex.Message}");
                await StopAsync();
            }
        }

        private async Task AcceptClientsAsync(CancellationToken token)
        {
            while (!token.IsCancellationRequested)
            {
                try
                {
                    var client = await _listener!.AcceptTcpClientAsync(token);
                    var endpoint = client.Client.RemoteEndPoint?.ToString() ?? "Unknown";
                    _clients.TryAdd(endpoint, client);
                    Dispatcher.UIThread.Post(() => Clients.Add(endpoint));
                    OnLogMessage($"Client connected: {endpoint}");
                    _ = ReceiveDataAsync(client, endpoint, token);
                }
                catch (OperationCanceledException) { }
                catch (Exception ex)
                {
                    if (!token.IsCancellationRequested)
                    {
                        OnLogMessage($"Accept error: {ex.Message}");
                    }
                }
            }
        }

        private async Task ReceiveDataAsync(TcpClient client, string endpoint, CancellationToken token)
        {
            var buffer = new byte[8192];
            var stream = client.GetStream();
            try
            {
                while (!token.IsCancellationRequested && client.Connected)
                {
                    int read = await stream.ReadAsync(buffer, token);
                    if (read == 0)
                    {
                        break;
                    }

                    var data = new byte[read];
                    Array.Copy(buffer, data, read);
                    OnDataReceived(data, endpoint);
                }
            }
            catch (Exception) { }
            finally
            {
                _clients.TryRemove(endpoint, out _);
                Dispatcher.UIThread.Post(() => Clients.Remove(endpoint));
                OnLogMessage($"Client disconnected: {endpoint}");
                client.Close();
            }
        }

        public override Task StopAsync()
        {
            _cts?.Cancel();
            _listener?.Stop();

            foreach (var client in _clients.Values)
            {
                client.Close();
            }

            _clients.Clear();
            Dispatcher.UIThread.Post(() => Clients.Clear());
            IsRunning = false;
            LocalEndpoint = null;
            OnLogMessage("TCP Server stopped.");

            return Task.CompletedTask;
        }

        public async override Task SendAsync(byte[] data, string? targetId = null)
        {
            var targets = string.IsNullOrEmpty(targetId) || targetId == "All"
                ? _clients.Values
                : _clients.Where(c => c.Key == targetId).Select(c => c.Value);

            foreach (var client in targets)
            {
                try
                {
                    if (client.Connected)
                    {
                        await client.GetStream().WriteAsync(data.AsMemory(0, data.Length));
                    }
                }
                catch (Exception ex)
                {
                    OnLogMessage($"Send error: {ex.Message}");
                }
            }
        }
    }
}