using Sumbit.Commands;
using Sumbit.Data;
using Sumbit.Models;
using Sumbit.Utilities;
using Sumbit.ViewModels;
using Sumbit;
using System;
using System.Collections;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Threading;
using System.Windows.Media.Imaging;
using System.Windows.Media;
using System.IO;

namespace Sumbit.ViewModels
{
    public class TablesOverviewViewModel : ObservableObject
    {


        public ICommand OpenTableCommand { get; set; }
        public ICommand AdminOptionsCommand { get; set; }
        public ICommand LogOutCommand { get; set; }
        public ICommand TableEditorOptionsCommand { get; set; }
        public ICommand UserProfileCommand { get; set; }
       
        public Staff CurrentUser { get; set; }

        private Dictionary<string, int> _orderIdByTable = new();
        public Dictionary<string, int> OrderIdByTable
        {
            get => _orderIdByTable;
            set { _orderIdByTable = value; OnPropertyChanged(); }
        }

        private Dictionary<string, ObservableCollection<OrderLine>> _orderlinesByTable = new();
        public Dictionary<string, ObservableCollection<OrderLine>> OrderlinesByTable
        {
            get => _orderlinesByTable;
            set { _orderlinesByTable = value; OnPropertyChanged(); }
        }

        private Dictionary<string, DateTime> _orderDateByTable = new();
        public Dictionary<string, DateTime> OrderDateByTable
        {
            get => _orderDateByTable;
            set { _orderDateByTable = value; OnPropertyChanged(); }
        }

        public string Name { get; set; }
        public byte[] ImageData { get; set; }
        private string _date;
        public string Date
        {
            get => _date;
            set
            {
                _date = value;
                Mains.AdminVM.Date = value;
                OnPropertyChanged();
            }
        }

        private string _time;
        public string Time
        {
            get => _time;
            set
            {
                _time = value;
                Mains.AdminVM.Time = value;
                if (Mains.TableChangeVM != null) { Mains.TableChangeVM.Time = value; }
                OnPropertyChanged();
            }
        }
        private double _totalBill;
        public double TotalBill
        {
            get => _totalBill;
            set { _totalBill = value; OnPropertyChanged(); }
        }

        private bool _isAdmin;
        public bool IsAdmin
        {
            // get => CurrentUser.Position == Access.Supervisor ? true : false;
            get => _isAdmin;
            set { _isAdmin = value; OnPropertyChanged(); }
        }

        public int OrderId { get; private set; }
      

        public TablesOverviewViewModel()
        {
            OpenTableCommand = new RelayCommand<string>(OpenTable);
            AdminOptionsCommand = new RelayCommand(OpenAdminOptions);
            LogOutCommand = new RelayCommand(LogOut);
            TableEditorOptionsCommand = new RelayCommand(TableEditorOptions);
            UserProfileCommand = new RelayCommand(UserProfile);

            var currentDate = DateTime.Now.Date;
            Date = DateTime.Now.Date.ToString("dddd, dd MMMM yyyy");
            Time = DateTime.Now.ToString("hh:mm:ss tt");

            #region DispatcherTimer
            DispatcherTimer timer = new DispatcherTimer
            {
                Interval = TimeSpan.FromMilliseconds(500)
            };
            timer.Tick += ((sender, e) => { Time = DateTime.Now.ToString("h:mm:ss tt"); });
            timer.Tick += ((sender, e) =>
            {
                if (DateTime.Now.Date != currentDate.Date)
                {
                    Date = DateTime.Now.Date.ToString("dddd, dd MMMM yyyy");
                }
            });
            timer.Start();
            #endregion
        }

        public void Initialize()
        {
            OrderIdByTable = Database.GetOrderIdByTable();
            OrderDateByTable = Database.GetOrderDateByTable();
            OrderlinesByTable = new Dictionary<string, ObservableCollection<OrderLine>>();
            foreach (var item in OrderIdByTable)
            {
                ObservableCollection<OrderLine> orderLines = Database.GetOrderLine(item.Value);
                OrderlinesByTable.Add(item.Key, orderLines);
            }
        }
        public ImageSource ProfileImage
        {
            get
            {
                if (ImageData == null || ImageData.Length == 0)
                {
                    return new BitmapImage(new Uri("Images/user-account.png", UriKind.Relative));
                }

                using (var ms = new MemoryStream(ImageData))
                {
                    BitmapImage img = new BitmapImage();
                    img.BeginInit();
                    img.CacheOption = BitmapCacheOption.OnLoad;
                    img.StreamSource = ms;
                    img.EndInit();
                    img.Freeze(); // improve performance
                    return img;
                }
            }
        }
        private void OpenTable(string tableName)
        {
            OrderIdByTable.TryGetValue(tableName, out int orderId);
            OrderlinesByTable.TryGetValue(tableName, out ObservableCollection<OrderLine> orderline);
            OrderDateByTable.TryGetValue(tableName, out DateTime dt);
            Mains.OrderVM.NotifyTableClicked(tableName, orderId, CurrentUser, orderline, dt);
            Helpers.SwitchWindow(this, new OrderingWindow());
        }

        private void TableEditorOptions()
        {
            Helpers.SwitchWindow(this, new TableEditor());
        }

        private void OpenAdminOptions()
        {
            Helpers.SwitchWindow(this, new AdminOverview());
        }

        private void LogOut()
        {
            Helpers.SwitchWindow(this, new MainWindow());
        }
        public void UpdateTableFromDatabase(string tableName)
        {
            // Get latest order ID for that table
            var latestOrderId = Database.GetOrderIdForTable(tableName);
            OrderIdByTable[tableName] = latestOrderId;

            // Get latest date for that table
            var latestOrderDate = Database.GetOrderDateForTable(tableName);
            OrderDateByTable[tableName] = latestOrderDate;

            // Get latest order lines
            var latestOrderLines = Database.GetOrderLine(latestOrderId);
            OrderlinesByTable[tableName] = latestOrderLines;

            // Notify that specific properties changed
            OnPropertyChanged(nameof(OrderIdByTable));
            OnPropertyChanged(nameof(OrderDateByTable));
            OnPropertyChanged(nameof(OrderlinesByTable));
        }



        private void UserProfile()
        {
            Helpers.SwitchWindow(this, new UserProfileWindow());
        }
      

    }
}
