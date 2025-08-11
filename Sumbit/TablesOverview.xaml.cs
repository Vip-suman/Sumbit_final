using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Media;
using Sumbit.ViewModels;

namespace Sumbit
{
    /// <summary>
    /// Interaction logic for TablesOverview.xaml
    /// </summary>
    public partial class TablesOverview : Window
    {
        private ServerManagerViewModel _serverManager;
        private CancellationTokenSource _cts;

        public TablesOverview()
        {
            InitializeComponent();
            this.DataContext = Mains.TableOverviewVM;

            _serverManager = new ServerManagerViewModel();
            _cts = new CancellationTokenSource();

            var buttonlist = Mains.TableButtonList;
            foreach (var item in buttonlist)
            {
                var button = new Button
                {
                    Width = 125,
                    Height = 80,
                    Content = item.Name,
                    Tag = item.IsTaken.ToString(),
                    Style = this.FindResource("TableButton") as Style,
                };
                button.SetBinding(Button.CommandProperty, new Binding("OpenTableCommand"));
                button.SetBinding(Button.CommandParameterProperty, new Binding
                {
                    RelativeSource = RelativeSource.Self,
                    Path = new PropertyPath(Button.ContentProperty)
                });
                Canvas.SetLeft(button, item.CoordsX);
                Canvas.SetTop(button, item.CoordsY);
                TableLayout.Children.Add(button);
            }
        }

        private async void Window_Loaded(object sender, RoutedEventArgs e)
        {
            await _serverManager.StartUdpTableStatusReceiver(_cts.Token);
        }

        private void Window_Closed(object sender, EventArgs e)
        {
            _cts.Cancel(); // Signal cancellation to stop the listener cleanly
        }
    }

}
