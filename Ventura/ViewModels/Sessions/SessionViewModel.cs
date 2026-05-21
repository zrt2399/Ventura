using System;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using AvaloniaEdit.Document;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using System.Collections.ObjectModel;
using Synthora.Utils;
using Avalonia.Threading;
using Ventura.Models.Communication;

namespace Ventura.ViewModels.Sessions
{
    public partial class SessionViewModel : ObservableObject, IDisposable
    {
        private readonly CommunicationBase _channel;
        private CancellationTokenSource? _autoSendCts;

        public string? LocalEndpoint { get; set; }
        public TextDocument ReceiveDocument { get; } = new TextDocument();
        public string Title { get; set; }
        public bool AutoScrollToEnd { get; set; } = true;
        public bool AutoWrap { get; set; } = true;
        public bool HexDisplay { get; set; }
        public bool DisplayTimestamp { get; set; } = true;

        public string SendText { get; set; } = string.Empty;
        public bool AutoClearSend { get; set; }
        public bool HexSend { get; set; }
        public void OnHexSendChanged()
        {
            SendText = HexSend ? Encoding.UTF8.GetBytes(SendText).ToHexString() : Encoding.UTF8.GetString(SendText.ToBytes());
        }

        public bool SendTimestamp { get; set; }

        public bool AutoSend { get; set; }
        public void OnAutoSendChanged()
        {
            if (AutoSend)
            {
                _autoSendCts = new CancellationTokenSource();
                _ = AutoSendLoopAsync(_autoSendCts.Token);
            }
            else
            {
                _autoSendCts?.Cancel();
            }
        }

        public int AutoSendIntervalMs { get; set; } = 1000;

        public string? SelectedTargetClient { get; set; }

        public CommunicationBase Channel => _channel;

        public ObservableCollection<string> TargetClients { get; } = ["All"];

        public SessionViewModel(string title, CommunicationBase channel)
        {
            Title = title;
            _channel = channel;
            _channel.DataReceived += OnDataReceived;
            _channel.LogMessage += OnLogMessage;
            _channel.Clients.CollectionChanged += (s, e) => UpdateTargets();
            UpdateTargets();
        }

        private void UpdateTargets()
        {
            Dispatcher.UIThread.Post(() =>
            {
                var oldTarget = SelectedTargetClient;
                TargetClients.Clear();
                TargetClients.Add("All");
                foreach (var client in _channel.Clients)
                {
                    TargetClients.Add(client);
                }
                SelectedTargetClient = TargetClients.Contains(oldTarget ?? "") ? oldTarget : "All";
            });
        }

        private void OnDataReceived(byte[] data, string source)
        {
            string displayData;
            if (HexDisplay)
            {
                displayData = BitConverter.ToString(data).Replace("-", " ");
            }
            else
            {
                displayData = Encoding.UTF8.GetString(data);
            }

            string prefix = DisplayTimestamp ? $"[{DateTime.Now:HH:mm:ss.fff}] [{source}] RX: " : $"[{source}] RX: ";
            AppendReceiveText(prefix + displayData);
        }

        private void OnLogMessage(string msg)
        {
            string prefix = DisplayTimestamp ? $"[{DateTime.Now:HH:mm:ss.fff}] SYS: " : "SYS: ";
            AppendReceiveText(prefix + msg);
        }

        private void AppendReceiveText(string text)
        {
            Dispatcher.UIThread.Post(() =>
            {
                if (AutoWrap)
                {
                    text += Environment.NewLine;
                }
                ReceiveDocument.Insert(ReceiveDocument.TextLength, text);
            });
        }

        [RelayCommand]
        private async Task StartAsync()
        {
            await _channel.StartAsync();
            LocalEndpoint = _channel.LocalEndpoint;
        }

        [RelayCommand]
        private async Task StopAsync()
        {
            await _channel.StopAsync();
            LocalEndpoint = null;
        }

        [RelayCommand]
        private async Task SendAsync()
        {
            if (string.IsNullOrEmpty(SendText) || !_channel.IsRunning)
            {
                return;
            }

            string textToSend = SendText;
            if (SendTimestamp)
            {
                textToSend = $"[{DateTime.Now:HH:mm:ss.fff}] " + textToSend;
            }

            byte[] payload;
            if (HexSend)
            {
                try
                {
                    payload = textToSend.ToBytes();
                }
                catch
                {
                    OnLogMessage("Invalid Hex format for sending.");
                    return;
                }
            }
            else
            {
                payload = Encoding.UTF8.GetBytes(textToSend);
            }

            await _channel.SendAsync(payload, SelectedTargetClient);

            string prefix = DisplayTimestamp ? $"[{DateTime.Now:HH:mm:ss.fff}] TX: " : "TX: ";

            AppendReceiveText(prefix + textToSend);

            if (AutoClearSend)
            {
                SendText = string.Empty;
            }
        }

        [RelayCommand]
        private void ClearReceive()
        {
            ReceiveDocument.Text = string.Empty;
        }

        private async Task AutoSendLoopAsync(CancellationToken token)
        {
            while (!token.IsCancellationRequested)
            {
                if (_channel.IsRunning)
                {
                    await SendAsync();
                }
                await Task.Delay(Math.Max(100, AutoSendIntervalMs), token);
            }
        }

        public void Dispose()
        {
            _autoSendCts?.Cancel();
            _channel.StopAsync();
        }
    }
}