using System;
using Avalonia.Controls;
using PropertyChanged;
using Ventura.Models.Communication;
using Ventura.ViewModels.Sessions;

namespace Ventura.Views.Sessions
{
    [DoNotNotify]
    public partial class SessionView : UserControl
    {
        public SessionView()
        {
            InitializeComponent();
        }

        private void OnPortNameDropDownOpened(object? sender, EventArgs e)
        {
            if (DataContext is SessionViewModel { Channel: SerialPortChannel serialPortChannel })
            {
                serialPortChannel.RefreshPorts();
            }
        }
    }
}