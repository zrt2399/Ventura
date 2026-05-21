using Avalonia.Controls;
using PropertyChanged;

namespace Ventura.Views
{
    [DoNotNotify]
    public partial class MainWindow : Window
    {
        private readonly MainView _mainView = new();
        public MainWindow()
        {
            InitializeComponent();
            Loaded += (s, e) =>
            {
                Content = _mainView;
            };
        }
    }
}