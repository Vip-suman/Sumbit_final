using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using MySql.Data.MySqlClient;
using Newtonsoft.Json;
using System;
using System.Collections.Generic;
using System.Data;
using System.Diagnostics;
using System.Net.Http;
using System.Text;
using System.Threading.Tasks;
using System.Windows;
using MySqlX.XDevAPI.Common;

namespace Sumbit.ViewModels
{
   

    public class SalesData
    {
        public string Month { get; set; }
        public string ItemName { get; set; }
        public int UnitsSold { get; set; }
    }

    public static class ApiSender
    {
        private static MySqlConnection connection;

        public static void Initialize()
        {
            string server = "localhost";
            string port = "3306";
            string database = "sumbit";
            string uid = "root";
            string password = "";
            connection = new MySqlConnection(
                $"SERVER={server};PORT={port};DATABASE={database};UID={uid};PASSWORD={password};SSLMODE=NONE;");
        }

        private static void OpenConnection()
        {
            try
            {
                if (connection.State != ConnectionState.Open)
                    connection.Open();
            }
            catch (MySqlException e)
            {
                Debug.WriteLine($"MySQL OpenConnection Error: {e.Number} - {e.Message}");
                throw;
            }
        }

        private static void CloseConnection()
        {
            try
            {
                if (connection.State != ConnectionState.Closed)
                    connection.Close();
            }
            catch (MySqlException e)
            {
                Debug.WriteLine($"MySQL CloseConnection Error: {e.Number} - {e.Message}");
            }
        }

        public static async Task SendSalesDataToApiAsync()
        {
            try
            {
                OpenConnection();

                string query = @"
                SELECT
                    MONTHNAME(o.Receipt_Datetime) AS Month,
                    p.Product_Name AS ItemName,
                    SUM(ol.Quantity) AS UnitsSold
                FROM orders o
                JOIN orderline ol ON o.Order_ID = ol.Order_ID
                JOIN products p ON ol.Product_ID = p.Product_ID
                GROUP BY Month, ItemName
                ORDER BY Month, UnitsSold DESC;";

                var salesList = new List<SalesData>();

                using (var cmd = new MySqlCommand(query, connection))
                using (var reader = cmd.ExecuteReader())
                {
                    while (reader.Read())
                    {
                        salesList.Add(new SalesData
                        {
                            Month = reader["Month"].ToString(),
                            ItemName = reader["ItemName"].ToString(),
                            UnitsSold = Convert.ToInt32(reader["UnitsSold"])
                        });
                    }
                }

                string json = JsonConvert.SerializeObject(salesList);
                //MessageBox.Show(json);

                using (HttpClient client = new HttpClient())
                {       //change port gar mula
                    var content = new StringContent(json, Encoding.UTF8, "application/json");
                    var response = await client.PostAsync("http://192.168.1.2:5000/combo_offers", content);
                    string result = await response.Content.ReadAsStringAsync();

                    Console.WriteLine("Response from API:");
                    Console.WriteLine(result);
                    MessageBox.Show(result);
                }
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"Error: {ex.Message}");
                MessageBox.Show(ex.Message);
            }
            finally
            {
                CloseConnection();
            }
        }
    }

}
