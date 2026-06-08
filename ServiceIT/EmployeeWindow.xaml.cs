using Microsoft.Data.SqlClient;
using System.Configuration;
using System.Data;
using System.Windows;
using System.Windows.Controls;

namespace ServiceIT
{
    public partial class EmployeeWindow : Window
    {
        public EmployeeWindow()
        {
            InitializeComponent();

            LoadOrders();
            LoadDashboardStats();
        }

        private void btnClose_Click(object sender, RoutedEventArgs e)
        {
            Application.Current.Shutdown();
        }

        private void Window_MouseLeftButtonDown(object sender, System.Windows.Input.MouseButtonEventArgs e)
        {
            DragMove();
        }

        private void btnDashboard_Click(object sender, RoutedEventArgs e)
        {
            gridDashboard.Visibility = Visibility.Visible;
            gridOrders.Visibility = Visibility.Collapsed;

            LoadDashboardStats();
        }

        private void btnOrders_Click(object sender, RoutedEventArgs e)
        {
            gridDashboard.Visibility = Visibility.Collapsed;
            gridOrders.Visibility = Visibility.Visible;

            LoadOrders();
        }

        private void btnLogOut_Click(object sender, RoutedEventArgs e)
        {
            LoginWindow login = new LoginWindow();
            login.Show();
            this.Close();
        }

        private void LoadDashboardStats()
        {
            try
            {
                string connString = ConfigurationManager.ConnectionStrings["DBConnection"].ConnectionString;

                using (SqlConnection connection = new SqlConnection(connString))
                {
                    connection.Open();

                    string queryUsers = "SELECT COUNT(*) FROM dbo.Users WHERE Role='Client'";
                    using (SqlCommand cmdUsers = new SqlCommand(queryUsers, connection))
                    {
                        int totalUsers = (int)cmdUsers.ExecuteScalar();
                        if (txtTotalUsers != null) txtTotalUsers.Text = totalUsers.ToString();
                    }

                    string queryOrders = "SELECT COUNT(*) FROM dbo.Orders WHERE Status = 'Finalizat'";
                    using (SqlCommand cmdOrders = new SqlCommand(queryOrders, connection))
                    {
                        int totalOrders = (int)cmdOrders.ExecuteScalar();
                        if (txtTotalOrders != null) txtTotalOrders.Text = totalOrders.ToString();
                    }
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show("Eroare la încărcarea statisticilor: " + ex.Message);
            }
        }

        private void LoadOrders()
        {
            if (dgAllOrders == null) return;

            string searchText = txtSearch != null ? txtSearch.Text.Trim() : "";
            string statusFilter = cmbFilterStatus != null && cmbFilterStatus.SelectedItem != null ? ((System.Windows.Controls.ComboBoxItem)cmbFilterStatus.SelectedItem).Content.ToString() : "Toate";

            try
            {
                string connString = ConfigurationManager.ConnectionStrings["DBConnection"].ConnectionString;
                using (SqlConnection connection = new SqlConnection(connString))
                {
                    string query = "SELECT Id, ClientEmail, DeviceModel, ProblemDescription, OrderDate, DeliveryMethod, Status FROM dbo.Orders WHERE 1=1";

                    if (statusFilter != "Toate")
                    {
                        query += " AND Status = @Status";
                    }

                    if (!string.IsNullOrEmpty(searchText))
                    {
                        query += " AND (ClientEmail LIKE @Search OR DeviceModel LIKE @Search)";
                    }

                    query += " ORDER BY Id ASC";

                    using (SqlCommand command = new SqlCommand(query, connection))
                    {
                        if (statusFilter != "Toate")
                            command.Parameters.AddWithValue("@Status", statusFilter);

                        if (!string.IsNullOrEmpty(searchText))
                            command.Parameters.AddWithValue("@Search", "%" + searchText + "%");

                        SqlDataAdapter adapter = new SqlDataAdapter(command);
                        DataTable table = new DataTable();
                        adapter.Fill(table);
                        dgAllOrders.ItemsSource = table.DefaultView;
                    }
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show("Eroare la încărcarea comenzilor: " + ex.Message);
            }
        }

        private void btnSendMessage_Click(object sender, RoutedEventArgs e)
        {
            if (dgAllOrders.SelectedItem == null || string.IsNullOrWhiteSpace(txtClientMessage.Text))
            {
                MessageBox.Show("Selectează o comandă din tabel și scrie un mesaj!");
                return;
            }

            DataRowView row = (DataRowView)dgAllOrders.SelectedItem;
            string clientEmail = row["ClientEmail"].ToString();
            string message = txtClientMessage.Text;

            try
            {
                string connString = ConfigurationManager.ConnectionStrings["DBConnection"].ConnectionString;
                using (SqlConnection connection = new SqlConnection(connString))
                {
                    connection.Open();
                    string query = "INSERT INTO dbo.Notifications (ClientEmail, Message, CreatedAt, IsRead) VALUES (@Email, @Msg, GETDATE(), 0)";
                    using (SqlCommand command = new SqlCommand(query, connection))
                    {
                        command.Parameters.AddWithValue("@Email", clientEmail);
                        command.Parameters.AddWithValue("@Msg", message);
                        command.ExecuteNonQuery();
                    }
                }
                MessageBox.Show("Notificarea a fost trimisă clientului!");
                txtClientMessage.Clear();
            }
            catch (Exception ex) 
            { 
                MessageBox.Show("Eroare la trimiterea mesajului: " + ex.Message); 
            }
        }

        private void btnUpdateStatus_Click(object sender, RoutedEventArgs e)
        {
            if (dgAllOrders.SelectedItem == null)
            {
                MessageBox.Show("Te rog să selectezi o comandă din tabel pentru a-i schimba statusul!");
                return;
            }

            if (cmbStatus.SelectedItem == null)
            {
                MessageBox.Show("Selectează un status din listă!");
                return;
            }

            System.Data.DataRowView row = (System.Data.DataRowView)dgAllOrders.SelectedItem;
            int orderId = Convert.ToInt32(row["Id"]);
            string clientEmail = row["ClientEmail"].ToString();
            string newStatus = ((System.Windows.Controls.ComboBoxItem)cmbStatus.SelectedItem).Content.ToString();

            try
            {
                string connString = ConfigurationManager.ConnectionStrings["DBConnection"].ConnectionString;
                using (SqlConnection connection = new SqlConnection(connString))
                {
                    connection.Open();

                    string updateOrderQuery = "UPDATE dbo.Orders SET Status = @Status WHERE Id = @OrderId";
                    using (SqlCommand cmdOrder = new SqlCommand(updateOrderQuery, connection))
                    {
                        cmdOrder.Parameters.AddWithValue("@Status", newStatus);
                        cmdOrder.Parameters.AddWithValue("@OrderId", orderId);
                        cmdOrder.ExecuteNonQuery();
                    }

                    if (newStatus == "Finalizat")
                    {
                        string checkPaymentQuery = "SELECT COUNT(*) FROM dbo.Payments WHERE OrderId = @OrderId";
                        using (SqlCommand cmdCheck = new SqlCommand(checkPaymentQuery, connection))
                        {
                            cmdCheck.Parameters.AddWithValue("@OrderId", orderId);
                            int paymentExists = (int)cmdCheck.ExecuteScalar();

                            if (paymentExists == 0)
                            {
                                string insertPaymentQuery = "INSERT INTO dbo.Payments (OrderId, ClientEmail, Amount, PaymentDate) VALUES (@OrderId, @ClientEmail, 150, GETDATE())";
                                using (SqlCommand cmdPayment = new SqlCommand(insertPaymentQuery, connection))
                                {
                                    cmdPayment.Parameters.AddWithValue("@OrderId", orderId);
                                    cmdPayment.Parameters.AddWithValue("@ClientEmail", clientEmail);
                                    cmdPayment.ExecuteNonQuery();
                                }
                            }
                        }
                    }

                    MessageBox.Show("Status actualizat cu succes!");

                    LoadOrders();
                    LoadDashboardStats();
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show("Eroare la actualizarea statusului: " + ex.Message);
            }
        }

        private void FiltreazaComenzile(object sender, RoutedEventArgs e)
        {
            LoadOrders();
        }
    }
}
