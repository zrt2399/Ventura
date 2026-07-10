using System;
using System.Collections.ObjectModel;
using Avalonia;
using Avalonia.Styling;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Synthora;
using Synthora.Events;
using Ventura.Models.Communication;
using Ventura.ViewModels.Sessions;

namespace Ventura.ViewModels
{
    public partial class MainViewModel : ObservableObject
    {
        public SessionViewModel? SelectedSession { get; set; }
        public ObservableCollection<SessionViewModel> Sessions { get; } = [];
        public EventHandler<TabClosedEventArgs>? TabClosed { get; }

        public ThemeMode ThemeMode { get; set; } = GetCurrentThemeMode();
        public void OnThemeModeChanged()
        {
            if (Application.Current is { } application)
            {
                application.RequestedThemeVariant = ThemeMode switch
                {
                    ThemeMode.Light => ThemeVariant.Light,
                    ThemeMode.Dark => ThemeVariant.Dark,
                    _ => ThemeVariant.Default
                };
            }
        }

        public ThemeDensity ThemeDensity { get; set; } = SynthoraTheme.Current?.ThemeDensity ?? ThemeDensity.Normal;
        public void OnThemeDensityChanged() => SynthoraTheme.Current?.ThemeDensity = ThemeDensity;

        public MainViewModel()
        {
            AddTcpServer();
            TabClosed += OnTabClosed;
        }

        private void OnTabClosed(object? sender, TabClosedEventArgs e)
        {
            if (e.Item is SessionViewModel sessionViewModel)
            {
                sessionViewModel.Dispose();
            }
        }

        private void AddSession(SessionViewModel sessionViewModel)
        {
            Sessions.Add(sessionViewModel);
            SelectedSession = sessionViewModel;
        }

        private static ThemeMode GetCurrentThemeMode()
        {
            return Application.Current?.RequestedThemeVariant switch
            {
                { } themeVariant when themeVariant == ThemeVariant.Light => ThemeMode.Light,
                { } themeVariant when themeVariant == ThemeVariant.Dark => ThemeMode.Dark,
                _ => ThemeMode.Default
            };
        }

        [RelayCommand]
        private void AddTcpServer()
        {
            AddSession(new SessionViewModel("TCP Server", new TcpServerChannel()));
        }

        [RelayCommand]
        private void AddTcpClient()
        {
            AddSession(new SessionViewModel("TCP Client", new TcpClientChannel()));
        }

        [RelayCommand]
        private void AddUdpServer()
        {
            AddSession(new SessionViewModel("UDP Server", new UdpServerChannel()));
        }

        [RelayCommand]
        private void AddUdpClient()
        {
            AddSession(new SessionViewModel("UDP Client", new UdpClientChannel()));
        }

        [RelayCommand]
        private void AddSerial()
        {
            AddSession(new SessionViewModel("Serial", new SerialPortChannel()));
        }

        [RelayCommand]
        private void RemoveSession(SessionViewModel session)
        {
            session.Dispose();
            Sessions.Remove(session);
        }
    }
}