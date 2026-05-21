using System;
using System.Collections.ObjectModel;
using System.Threading.Tasks;
using CommunityToolkit.Mvvm.ComponentModel;

namespace Ventura.Models.Communication
{
    public abstract class CommunicationBase : ObservableObject
    {
        public bool IsRunning { get; set; }

        public string? LocalEndpoint { get; set; }

        public virtual bool IsServer { get; }

        public ObservableCollection<string> Clients { get; } = [];

        public event Action<byte[], string>? DataReceived;
        public event Action<string>? LogMessage;

        public abstract Task StartAsync();
        public abstract Task StopAsync();
        public abstract Task SendAsync(byte[] data, string? targetId = null);

        protected void OnDataReceived(byte[] data, string source)
        {
            DataReceived?.Invoke(data, source);
        }

        protected void OnLogMessage(string msg)
        {
            LogMessage?.Invoke(msg);
        }
    }
}