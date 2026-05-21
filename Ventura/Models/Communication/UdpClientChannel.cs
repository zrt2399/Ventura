using System;
using System.Net.Sockets;
using System.Threading;
using System.Threading.Tasks;

namespace Ventura.Models.Communication
{
    public class UdpClientChannel : CommunicationBase
    {
        private UdpClient? _udpClient;
        private CancellationTokenSource? _cts;

        public string RemoteIp { get; set; } = "127.0.0.1";
        public int RemotePort { get; set; } = 8080;

        public override Task StartAsync()
        {
            if (IsRunning)
            {
                return Task.CompletedTask;
            }
            try
            {
                _udpClient = new UdpClient();
                _udpClient.Connect(RemoteIp, RemotePort);
                _cts = new CancellationTokenSource();
                IsRunning = true;
                LocalEndpoint = _udpClient.Client.LocalEndPoint?.ToString() ?? "Unknown";

                OnLogMessage($"UDP Client ready. Target: {RemoteIp}:{RemotePort}");
                _ = ReceiveDataAsync(_cts.Token);
            }
            catch (Exception ex)
            {
                OnLogMessage($"UDP Client Error: {ex.Message}");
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
            IsRunning = false;
            LocalEndpoint = null;
            OnLogMessage("UDP Client stopped.");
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
                await _udpClient.SendAsync(data, data.Length);
            }
            catch (Exception ex)
            {
                OnLogMessage($"UDP Client Send error: {ex.Message}");
            }
        }
    }
}