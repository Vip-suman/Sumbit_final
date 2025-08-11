using Sumbit.Data;
using System;
using System.Collections.Generic;
using System.Configuration;
using System.Data;
using System.Linq;
using System.Threading.Tasks;
using System.Windows;
using Sumbit.ViewModels;
using System.Collections.ObjectModel;
using Sumbit.Models;
using System.Windows.Media.Animation;
//using Wpf.Ui;

namespace Sumbit
{
    /// <summary>
    /// Interaction logic for App.xaml
    /// </summary>
    public partial class App : Application
    {
        protected override void OnStartup(StartupEventArgs e)
        {
            //Wpf.Ui.Application.Initialize();
            base.OnStartup(e);
            Database.Initialize();
            
            var serverManager = new ServerManagerViewModel();
            serverManager.StartUdpMulticastReceiver();
            //serverManager.StartUdpTableStatusReceiver();
            serverManager.SendMulticastTable();

            ViewModels.Mains.Initialize();
            ViewModels.Mains.LoginVM.Initialize();
            ViewModels.Mains.AdminVM.Initialize();
            ViewModels.Mains.OrderVM.Initialize();
            ViewModels.Mains.TableOverviewVM.Initialize();
            ViewModels.Mains.TableChangeVM.Initialize();
          
        }
    }
}
