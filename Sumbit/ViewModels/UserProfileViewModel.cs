using Sumbit.Commands;
using Sumbit.Models;
using Sumbit.Utilities;
using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Input;
using System.Windows.Media.Imaging;
using System.Windows.Media;
using MySql.Data.MySqlClient;
using System.Diagnostics;
using Sumbit.Data;
namespace Sumbit.ViewModels
{

    public class UserProfileViewModel : ObservableObject
    {
        private byte[] _staffImageBytes;
        public Staff CurrentUser { get; set; }

        public ICommand ReturnCommand { get; set; }

        public UserProfileViewModel()
        {
            ReturnCommand = new RelayCommand(Return);
        }
        public byte[] StaffImageBytes
        {
            get => _staffImageBytes;
            set
            {
                _staffImageBytes = value;
                OnPropertyChanged(nameof(StaffImageBytes));
                OnPropertyChanged(nameof(StaffImage));  // Notify that ImageSource changed too
            }
        }
      
        public ImageSource StaffImage
        {
            get
            {
                if (StaffImageBytes == null || StaffImageBytes.Length == 0)
                {
                    // Return default image from your project resources/folder
                    return new BitmapImage(new Uri("Images/staff3.jpg", UriKind.Relative));
                }

                using (var ms = new MemoryStream(StaffImageBytes))
                {
                    BitmapImage bmp = new BitmapImage();
                    bmp.BeginInit();
                    bmp.CacheOption = BitmapCacheOption.OnLoad;
                    bmp.StreamSource = ms;
                    bmp.EndInit();
                    bmp.Freeze();
                    return bmp;
                }
            }
        }
        

        private void Return()
        {
            Helpers.SwitchWindow(this, new TablesOverview());
        }
    }
}
