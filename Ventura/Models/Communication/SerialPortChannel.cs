using System;
using System.IO.Ports;
using System.Threading.Tasks;
using System.Collections.ObjectModel;

namespace Ventura.Models.Communication
{
    public class SerialPortChannel : CommunicationBase
    {
        private SerialPort? _serialPort;

        public string PortName { get; set; } = "COM1";
        public int BaudRate { get; set; } = 9600;
        public Parity Parity { get; set; } = Parity.None;
        public int DataBits { get; set; } = 8;
        public StopBits StopBits { get; set; } = StopBits.One;

        public Parity[] AvailableParities { get; } = Enum.GetValues<Parity>();
        public StopBits[] AvailableStopBits { get; } = Enum.GetValues<StopBits>();
        public ObservableCollection<string>? AvailablePortNames { get; set; }

        public SerialPortChannel()
        {
            RefreshPorts();
        }

        public void RefreshPorts()
        {
            try
            {
                AvailablePortNames = new ObservableCollection<string>(SerialPort.GetPortNames());
            }
            catch (Exception ex)
            {
                OnLogMessage($"Get Port Names Error: {ex.Message}");
            }
        }

        public override Task StartAsync()
        {
            if (IsRunning)
            {
                return Task.CompletedTask;
            }
            try
            {
                _serialPort = new SerialPort(PortName, BaudRate, Parity, DataBits, StopBits);
                _serialPort.DataReceived += SerialPort_DataReceived;
                _serialPort.Open();
                IsRunning = true;
                LocalEndpoint = PortName;
                OnLogMessage($"Opened {PortName} at {BaudRate}bps");
            }
            catch (Exception ex)
            {
                OnLogMessage($"Serial Port Error: {ex.Message}");
                StopAsync();
            }
            return Task.CompletedTask;
        }

        private void SerialPort_DataReceived(object sender, SerialDataReceivedEventArgs e)
        {
            try
            {
                if (_serialPort is not { IsOpen: true })
                {
                    return;
                }

                int bytesToRead = _serialPort.BytesToRead;
                if (bytesToRead > 0)
                {
                    byte[] buffer = new byte[bytesToRead];
                    _serialPort.Read(buffer, 0, bytesToRead);
                    OnDataReceived(buffer, PortName);
                }
            }
            catch (Exception) { }
        }

        public override Task StopAsync()
        {
            if (_serialPort != null)
            {
                _serialPort.DataReceived -= SerialPort_DataReceived;
                if (_serialPort.IsOpen)
                {
                    _serialPort.Close();
                }
            }
            IsRunning = false;
            LocalEndpoint = null;
            OnLogMessage($"Closed {PortName}");
            return Task.CompletedTask;
        }

        public override Task SendAsync(byte[] data, string? targetId = null)
        {
            if (_serialPort is { IsOpen: true })
            {
                try
                {
                    _serialPort.Write(data, 0, data.Length);
                }
                catch (Exception ex)
                {
                    OnLogMessage($"Serial Send Error: {ex.Message}");
                }
            }
            return Task.CompletedTask;
        }
    }
}