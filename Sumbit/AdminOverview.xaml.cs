
using Sumbit;
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Data;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Shapes;
using Sumbit.Data;
using Sumbit.Models;
using Sumbit.Utilities;
using Sumbit.ViewModels;
using Google.Protobuf.WellKnownTypes;
using System.Diagnostics;
using Microsoft.Win32;
using System.IO;
using MySql.Data.MySqlClient;
//using Sumbit.Database;

namespace Sumbit
{
    /// <summary>
    /// Interaction logic for AdminOverview.xaml
    /// </summary>
    public partial class AdminOverview : Window
    {
        private BitmapImage _selectedImage;
        private byte[] selectedImageBytes = null;
        public AdminOverview()
        {
            InitializeComponent();
            DataContext = Mains.AdminVM;
        }

        //private void passwordBox_PasswordChanged(object sender, RoutedEventArgs e)
        //{
        //    int len = ((PasswordBox)sender).Password.Length;
        //    if (len > 0)
        //    {
        //        passwordBox.Tag = true.ToString();
        //    }
        //    else
        //    {
        //        passwordBox.Tag = false.ToString();
        //    }
        //}

        //image
        private void PickImageButton_Click(object sender, RoutedEventArgs e)
        {
            OpenFileDialog openFileDialog = new OpenFileDialog
            {
                Filter = "Image files (*.png;*.jpeg;*.jpg)|*.png;*.jpeg;*.jpg|All files (*.*)|*.*"
            };

            if (openFileDialog.ShowDialog() == true)
            {
                selectedImageBytes = File.ReadAllBytes(openFileDialog.FileName);
                SelectedImageControl.Source = new BitmapImage(new Uri(openFileDialog.FileName));
            }
        }
        private async void BtnSend_Api(object sender, RoutedEventArgs e)
        {
            ApiSender.Initialize();
            await ApiSender.SendSalesDataToApiAsync();
            //MessageBox.Show("ben clicked");


        }


        private byte[] BitmapImageToByteArray(BitmapImage bitmapImage)
        {
            byte[] data;
            PngBitmapEncoder encoder = new PngBitmapEncoder();
            encoder.Frames.Add(BitmapFrame.Create(bitmapImage));

            using (MemoryStream ms = new MemoryStream())
            {
                encoder.Save(ms);
                data = ms.ToArray();
            }
            return data;
        }
        private void submitAddStaff(object sender, RoutedEventArgs e)
        {
            string user = usernameBox.Text;
            string pw = passwordBox.Password;

            if (String.IsNullOrWhiteSpace(user) ||
                String.IsNullOrWhiteSpace(pw))
            {
                Mains.AdminVM.AddStaffStatusMessage = "Data cannot be empty";
                return;
            }

            if (Helpers.IsNumericString(pw) == false)
            {
                Mains.AdminVM.AddStaffStatusMessage = "Numeric passcodes only!";
                passwordBox.Clear();
                return;
            }

            if (Mains.AdminVM.StaffList.Any(x => x.Name == user))
            {
                Mains.AdminVM.AddStaffStatusMessage = "Duplicate username";
                usernameBox.Clear();
                passwordBox.Clear();
                return;
            }



            pw = Security.GetHash(pw);

            var btn = positionBtnPanel.Children.OfType<RadioButton>()
                                      .FirstOrDefault(r => r.IsChecked == true);
            int position = (int)System.Enum.Parse(typeof(Access), (string)btn.Tag);

            DateTime joinDate = DateTime.Now;
            DateTime leaveDate = new DateTime(9999, 12, 31, 11, 59, 59);

            string unescapedName = Helpers.GetUnescapedString(usernameBox.Text);
            byte[] imageBytes;

            if (_selectedImage != null)
            {
                imageBytes = BitmapImageToByteArray(_selectedImage);
            }
            else
            {
                BitmapImage defaultImage = new BitmapImage(new Uri("Images/staff.png", UriKind.Relative));
                imageBytes = BitmapImageToByteArray(defaultImage);
            }


            string query = $@"
                INSERT INTO {Columns.STAFFS} 
                (Staff_ID, Staff_Name, Staff_Passcode, JoinedDateTime, LeaveDateTime, AccessLevel, Staff_Image) 
                VALUES 
                (NULL, @name, @passcode, @joinDate, @leaveDate, @position, @image);";

            var parameters = new MySqlParameter[]
            {
            new MySqlParameter("@name", unescapedName),
            new MySqlParameter("@passcode", pw),
            new MySqlParameter("@joinDate", joinDate),
            new MySqlParameter("@leaveDate", leaveDate),
            new MySqlParameter("@position", position),
            new MySqlParameter("@image", imageBytes)
            };

            bool status = Database.Insert(query, parameters, out int newStaffId);

            //            var data = new Dictionary<string, object>
            //{
            //    { "Name", unescapedName },
            //    { "Password", pw },
            //    { "JoinDate", joinDate },
            //    { "LeaveDate", leaveDate },
            //    { "Position", position }
            //};

            //            bool status = Database.Insert(Columns.STAFFS, data, out int newStaffId);








            if (status)
            {
                Mains.AdminVM.AddStaffStatusMessage = "Data is submitted";
                Mains.AdminVM.StaffList.Add(new Staff()
                {
                    Id = newStaffId,
                    Name = user,
                    Position = System.Enum.GetName(typeof(Access), position),
                    JoinedDate = DateTime.Now,
                    LeaveDate = new DateTime(9999, 12, 31, 6, 6, 6)
                });
                Mains.LoginVM.StaffDictionary.Add(pw, newStaffId);
            }
            else
            {
                //test
                //string values = $@"NULL, 
                //  '{unescapedName}',
                //  '{pw}', 
                //  '{joinDate:yyyy-MM-dd HH:mm:ss}',
                //  '{leaveDate:yyyy-MM-dd HH:mm:ss}',
                //   {position}";
                //System.Diagnostics.Debug.WriteLine($"INSERT INTO {Columns.STAFFS} VALUES ({values})");

                Mains.AdminVM.AddStaffStatusMessage = $"{status}";
                //Mains.AdminVM.AddStaffStatusMessage = "Duplicate data";
            }
            usernameBox.Clear();
            passwordBox.Clear();
            Keyboard.ClearFocus();
        }

        private void MenuChoiceTabChanged(object sender, SelectionChangedEventArgs e)
        {
            bool eventFiredByMenuTab = ReferenceEquals(e.OriginalSource, this.menuTab);
            if (eventFiredByMenuTab == false)
            {
                return;
            }

            int index = ((TabControl)sender).SelectedIndex;
            switch (index)
            {
                case 0:
                    Mains.AdminVM.ProductList = Mains.OrderVM.Appetizers;
                    break;

                case 1:
                    Mains.AdminVM.ProductList = Mains.OrderVM.MainDishes;
                    break;

                case 2:
                    Mains.AdminVM.ProductList = Mains.OrderVM.Beverages;
                    break;

                case 3:
                    Mains.AdminVM.ProductList = Mains.OrderVM.Desserts;
                    break;

                case 4:
                    Mains.AdminVM.ProductList = Mains.OrderVM.Others;
                    break;
            }

            // Prevents SelectionChangedEvent routed event from bubbling up to SideTab
            e.Handled = true;
        }

        private void SideTab_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            bool eventFiredBySideTab = ReferenceEquals(e.OriginalSource, this.sideTab);
            if (eventFiredBySideTab == false)
            {
                return;
            }

            int index = ((TabControl)sender).SelectedIndex;
            switch (index)
            {
                case 0:
                    Keyboard.ClearFocus();
                    break;

                case 4:
                    var window = new TablesOverview();
                    window.Show();
                    this.Close();
                    break;
            }

        }

        private void ListView_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {

        }
    }
}
