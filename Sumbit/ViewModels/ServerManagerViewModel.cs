using System;
using System.Collections.Generic;
using System.Linq;
using System.Net.Sockets;
using System.Text;
using System.Threading.Tasks;
using Sumbit.Models;
using Sumbit.Data;

namespace Sumbit.ViewModels
{
    using System;
    using System.Net;
    using System.Net.Sockets;
    using System.Text;
    using System.Text.Json;
    using System.Threading.Tasks;
    using System.Windows;
    using System.Windows.Threading;

    public class ServerManagerViewModel
    {
        private readonly string multicastIP = "239.0.0.222";
        private readonly int multicastPort = 15000;

        private readonly string sTmulticastIP = "239.0.0.223";
        private readonly int sTmulticastPort = 15001;

        private readonly string rTmulticastIP = "239.0.0.224";
        private readonly int rTmulticastPort = 15002;

        private readonly string orderMulticastIP = "239.0.0.225";
        private readonly int orderMulticastPort = 15005;

        public void StartAll()
        {
            StartUdpMulticastReceiver();         // Optional if Android sends dish data
           StartUdpTableStatusReceiver();       // Receive table status from Android
            SendMulticastItems();
        }

        // ✅ TCP listener for receiving table status (from Android)
        // In your ViewModel, add this field to keep track of last known statuses
        private Dictionary<string, bool> _tableStatusCache = new Dictionary<string, bool>();

        public void StartUdpTableStatusReceiver()
        {
            Task.Run(() =>
            {
                try
                {
                    using (UdpClient receiver = new UdpClient(rTmulticastPort))
                    {
                        receiver.JoinMulticastGroup(IPAddress.Parse(rTmulticastIP));
                        IPEndPoint groupEP = new IPEndPoint(IPAddress.Any, rTmulticastPort);

                        Console.WriteLine($"[UDP] Listening for table updates on {rTmulticastIP}:{rTmulticastPort}");

                        while (true)
                        {
                            byte[] bytes = receiver.Receive(ref groupEP);
                            string json = Encoding.UTF8.GetString(bytes);

                            System.Windows.Application.Current.Dispatcher.Invoke(() =>

                            {
                                System.Windows.MessageBox.Show("Received Table Update from Android (UDP): " + json);
                                try
                                {
                                    List<int> takenIds = JsonSerializer.Deserialize<List<int>>(json);
                                    if (takenIds == null || Mains.TableButtonList == null) return;

                                    foreach (var table in Mains.TableButtonList)
                                    {
                                        bool isTaken = takenIds.Contains(table.Id);

                                        // Check if status changed compared to cache
                                        if (!_tableStatusCache.TryGetValue(table.Name, out bool oldStatus) || oldStatus != isTaken)
                                        {
                                            // Update cache
                                            _tableStatusCache[table.Name] = isTaken;

                                            // Update DB and ViewModel
                                            Database.SetTableTaken(table.Name, isTaken);
                                            Mains.TableOverviewVM?.UpdateTableFromDatabase(table.Name);
                                        }
                                    }
                                }
                                catch (Exception ex)
                                {
                                    Console.WriteLine("Error in UDP update processing: " + ex.Message);
                                }
                            });
                        }
                    }
                }
                catch (Exception ex)
                {
                    Console.WriteLine("UDP Receive Error (TableStatus): " + ex.Message);
                }
            });
        }






        public void StartUdpOrderReceiver()
        {
            Task.Run(() =>
            {
                try
                {
                    using (UdpClient receiver = new UdpClient(orderMulticastPort))
                    {
                        receiver.JoinMulticastGroup(IPAddress.Parse(orderMulticastIP));
                        IPEndPoint groupEP = new IPEndPoint(IPAddress.Any, orderMulticastPort);

                        //Console.WriteLine($"[UDP] Listening for table orders on {orderMulticastIP}:{orderMulticastPort}");

                        while (true)
                        {
                            byte[] bytes = receiver.Receive(ref groupEP);
                            string json = Encoding.UTF8.GetString(bytes);

                            Application.Current.Dispatcher.Invoke(() =>
                            {
                                try
                                {
                                    TableOrder order = JsonSerializer.Deserialize<TableOrder>(json);

                                    if (order != null)
                                    {
                                        MessageBox.Show(
                                            $"Received Order:\nItem ID: {order.itemid}\nQty: {order.quantity}\nTable: {order.tableno}"
                                            
                                        );
                                        Database.InsertOrderWithLine(order.tableno, order.itemid, order.quantity);


                                    }
                                }
                                catch (Exception ex)
                                {
                                    MessageBox.Show("Error deserializing order JSON: " + ex.Message);
                                }
                            });
                        }
                    }
                }
                catch (Exception ex)
                {
                    Console.WriteLine("UDP Receive Error (OrderReceiver): " + ex.Message);
                }
            });
        }



        public void SendMulticastItems()
        {
            try
            {
                using (UdpClient client = new UdpClient())
                {
                    client.MulticastLoopback = true; // Optional
                    IPEndPoint endPoint = new IPEndPoint(IPAddress.Parse(multicastIP), multicastPort);

                    // Fetch products from DB
                    List<Product> productList = Database.GetAllVisibleProducts();
                    // Serialize to JSON
                    string json = JsonSerializer.Serialize(productList);
                    byte[] data = Encoding.UTF8.GetBytes(json);
                    System.Windows.MessageBox.Show("Serialized product list JSON: " + json);

                    // Send via multicast
                    client.Send(data, data.Length, endPoint);

                    Console.WriteLine("Sent product list to Android: " + json);
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine("Multicast Send Error: " + ex.Message);
            }
        }
        public void SendMulticastTable()
        {
            try
            {
                using (UdpClient client = new UdpClient())
                {
                    client.MulticastLoopback = true; // Optional
                    IPEndPoint endPoint = new IPEndPoint(IPAddress.Parse(sTmulticastIP), sTmulticastPort);

                    // Fetch products from DB
                    var tableList = Database.GetTables()
                        .Select(t => new
                         {
                             t.TotalBill,
                              t.Id,
                              t.Name,
                              t.IsTaken
                          }) .ToList();
                    // Serialize to JSON
                    string json = JsonSerializer.Serialize(tableList);
                    byte[] data = Encoding.UTF8.GetBytes(json);
                    

                    // Send via multicast
                    client.Send(data, data.Length, endPoint);
                    System.Windows.MessageBox.Show("Serialized Table List JSON: " + json);
                    //Console.WriteLine("Sent Table list to Android: " + json);
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine("Multicast Send Error: " + ex.Message);
            }
        }



        // ✅ Optional: Listen to dish updates via multicast (if Android sends items too)
        public void StartUdpMulticastReceiver()
        {
            Task.Run(() =>
            {
                try
                {
                    using (UdpClient receiver = new UdpClient(multicastPort))
                    {
                        receiver.JoinMulticastGroup(IPAddress.Parse(multicastIP));
                        IPEndPoint groupEP = new IPEndPoint(IPAddress.Any, multicastPort);

                        Console.WriteLine($"Joined multicast group at {multicastIP}:{multicastPort}");

                        while (true)
                        {
                            byte[] bytes = receiver.Receive(ref groupEP);
                            string json = Encoding.UTF8.GetString(bytes);
                            Console.WriteLine("Received Multicast Item: " + json);

                            // TODO: Deserialize and update dish database if needed
                            // var item = JsonSerializer.Deserialize<Item>(json);
                        }
                    }
                }
                catch (Exception ex)
                {
                    Console.WriteLine("Multicast Receive Error: " + ex.Message);
                }
            });
        }
    }

}


