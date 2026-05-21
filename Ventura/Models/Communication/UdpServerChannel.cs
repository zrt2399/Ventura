using System;
using System.Net;
using System.Net.Sockets;
using System.Threading;
using System.Threading.Tasks;
using Avalonia.Threading;

namespace Ventura.Models.Communication
{
    public class UdpServerChannel : CommunicationBase
    {
        private UdpClient? _udpClient;
        private CancellationTokenSource? _cts;

        public string LocalIp { get; set; } = "127.0.0.1";
        public int LocalPort { get; set; } = 8080;

        public override bool IsServer { get; } = true;

        public override Task StartAsync()
        {
            if (IsRunning)
            {
                return Task.CompletedTask;
            }
            try
            {
                _udpClient = new UdpClient(new IPEndPoint(IPAddress.Parse(LocalIp), LocalPort));
                _cts = new CancellationTokenSource();
                IsRunning = true;
                LocalEndpoint = _udpClient.Client.LocalEndPoint?.ToString() ?? "Unknown";

                var actualLocalEp = _udpClient.Client.LocalEndPoint as IPEndPoint;
                OnLogMessage($"UDP Server listening on {actualLocalEp}");
                _ = ReceiveDataAsync(_cts.Token);
            }
            catch (Exception ex)
            {
                OnLogMessage($"UDP Server Error: {ex.Message}");
                StopAsync();
            }
            return Task.CompletedTask;
        }

        private async Task ReceiveDataAsync(CancellationToken token)
        {
            while (!token.IsCancellationRequested && _udpClient != null)
            {
                try
                {
                    var result = await _udpClient.ReceiveAsync(token);
                    var endpoint = result.RemoteEndPoint.ToString();

                    if (!Clients.Contains(endpoint))
                    {
                        Dispatcher.UIThread.Post(() => Clients.Add(endpoint));
                    }

                    OnDataReceived(result.Buffer, endpoint);
                }
                catch (OperationCanceledException) { }
                catch (Exception) { }
            }
        }

        public override Task StopAsync()
        {
            _cts?.Cancel();
            _udpClient?.Close();
            Clients.Clear();
            Dispatcher.UIThread.Post(() => Clients.Clear());
            IsRunning = false;
            LocalEndpoint = null;
            OnLogMessage("UDP Server stopped.");
            return Task.CompletedTask;
        }

        public async override Task SendAsync(byte[] data, string? targetId = null)
        {
            try
            {
                if (_udpClient == null)
                {
                    return;
                }

                if (string.IsNullOrEmpty(targetId) || targetId == "All")
                {
                    foreach (var client in Clients)
                    {
                        if (IPEndPoint.TryParse(client, out var ep))
                        {
                            await _udpClient.SendAsync(data, data.Length, ep);
                        }
                    }
                }
                else
                {
                    if (IPEndPoint.TryParse(targetId, out var ep))
                    {
                        await _udpClient.SendAsync(data, data.Length, ep);
                    }
                }
            }
            catch (Exception ex)
            {
                OnLogMessage($"UDP Server Send error: {ex.Message}");
            }
        }
    }
}