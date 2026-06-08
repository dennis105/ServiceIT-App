using Microsoft.Data.SqlClient;
using System.Configuration;
using System.Data;
using System.Windows;

namespace ServiceIT
{
    public partial class AdminWindow : Window
    {
        public AdminWindow()
        {
            InitializeComponent();

            LoadStats();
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
            gridServices.Visibility = Visibility.Collapsed;
            gridUsers.Visibility = Visibility.Collapsed;

            LoadStats();
        }

        private void btnOrders_Click(object sender, RoutedEventArgs e)
        {
            gridDashboard.Visibility = Visibility.Collapsed;
            gridOrders.Visibility = Visibility.Visible;
            gridServices.Visibility = Visibility.Collapsed;
            gridUsers.Visibility = Visibility.Collapsed;

            LoadOrders();
        }

        private void btnServices_Click(object sender, RoutedEventArgs e)
        {
            gridDashboard.Visibility = Visibility.Collapsed;
            gridOrders.Visibility = Visibility.Collapsed;
            gridServices.Visibility = Visibility.Visible;
            gridUsers.Visibility = Visibility.Collapsed;

            LoadServices();
        }

        private void btnUsers_Click(object sender, RoutedEventArgs e)
        {
            gridDashboard.Visibility = Visibility.Collapsed;
            gridOrders.Visibility = Visibility.Collapsed;
            gridServices.Visibility = Visibility.Collapsed;
            gridUsers.Visibility = Visibility.Visible;

            LoadUsers();
        }

        private void btnLogOut_Click(object sender, RoutedEventArgs e)
        {
            LoginWindow login = new LoginWindow();
            login.Show();
            this.Close();
        }

        private void LoadStats()
        {
            try
            {
                string connString = ConfigurationManager.ConnectionStrings["DBConnection"].ConnectionString;

                using (SqlConnection connection = new SqlConnection(connString))
                {
                    connection.Open();

                    string queryUsers = "SELECT COUNT(*) FROM dbo.Users WHERE ROLE='Client'";
                    using (SqlCommand cmdUsers = new SqlCommand(queryUsers, connection))
                    {
                        int totalUsers = (int)cmdUsers.ExecuteScalar();
                        txtTotalUsers.Text = totalUsers.ToString();
                    }

                    string queryOrders = "SELECT COUNT(*) FROM dbo.Orders WHERE Status = 'Finalizat'";
                    using (SqlCommand cmdOrders = new SqlCommand(queryOrders, connection))
                    {
                        int totalOrders = (int)cmdOrders.ExecuteScalar();
                        txtTotalOrders.Text = totalOrders.ToString();
                    }

                    string queryRevenue = "SELECT SUM(Amount) FROM dbo.Payments";
                    using (SqlCommand cmdRevenue = new SqlCommand(queryRevenue, connection))
                    {
                        object result = cmdRevenue.ExecuteScalar();

                        if (result != DBNull.Value)
                        {
                            txtTotalRevenue.Text = Convert.ToDecimal(result).ToString("0.00") + " Lei";
                        }
                        else
                        {
                            txtTotalRevenue.Text = "0.00 Lei";
                        }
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
            try
            {
                string connString = ConfigurationManager.ConnectionStrings["DBConnection"].ConnectionString;
                using (SqlConnection connection = new SqlConnection(connString))
                {
                    string query = "SELECT Id, ClientEmail, DeviceModel, ProblemDescription, OrderDate, DeliveryMethod, Status FROM dbo.Orders ORDER BY Id ASC";
                    SqlDataAdapter adapter = new SqlDataAdapter(query, connection);
                    DataTable table = new DataTable();
                    adapter.Fill(table);

                    dgAllOrders.ItemsSource = table.DefaultView;
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show("Eroare la încărcarea comenzilor: " + ex.Message);
            }
        }

        private void btnUpdateStatus_Click(object sender, RoutedEventArgs e)
        {
            if (dgAllOrders.SelectedItem == null || cmbStatus.SelectedItem == null)
            {
                MessageBox.Show("Te rog selectează o comandă din tabel și un status nou din listă!", "Atenție");
                return;
            }

            DataRowView row = (DataRowView)dgAllOrders.SelectedItem;
            int orderId = Convert.ToInt32(row["Id"]);
            string newStatus = ((System.Windows.Controls.ComboBoxItem)cmbStatus.SelectedItem).Content.ToString();

            try
            {
                string connString = ConfigurationManager.ConnectionStrings["DBConnection"].ConnectionString;
                using (SqlConnection connection = new SqlConnection(connString))
                {
                    connection.Open();

                    string query = "UPDATE dbo.Orders SET Status = @Status WHERE Id = @Id";
                    using (SqlCommand command = new SqlCommand(query, connection))
                    {
                        command.Parameters.AddWithValue("@Status", newStatus);
                        command.Parameters.AddWithValue("@Id", orderId);
                        command.ExecuteNonQuery();
                    }

                    if (newStatus == "Finalizat")
                    {
                        string queryPay = @"
                            IF NOT EXISTS (SELECT 1 FROM dbo.Payments WHERE OrderID = @Id)
                            BEGIN
                                INSERT INTO dbo.Payments (OrderID, ClientEmail, Amount, PaymentDate)
                                SELECT o.Id, o.ClientEmail, s.BasePrice, GETDATE()
                                FROM dbo.Orders o
                                INNER JOIN dbo.Services s ON o.ServiceName = s.ServiceName
                                WHERE o.Id = @Id
                            END";

                        using (SqlCommand cmdPay = new SqlCommand(queryPay, connection))
                        {
                            cmdPay.Parameters.AddWithValue("@Id", orderId);
                            cmdPay.ExecuteNonQuery();
                        }
                    }
                }

                MessageBox.Show("Statusul a fost actualizat cu succes!");
                LoadOrders();
                LoadStats();
            }
            catch (Exception ex)
            {
                MessageBox.Show("Eroare la actualizare: " + ex.Message);
            }
        }

        private void LoadServices()
        {
            try
            {
                string connString = ConfigurationManager.ConnectionStrings["DBConnection"].ConnectionString;
                using (SqlConnection connection = new SqlConnection(connString))
                {
                    string query = "SELECT Id, ServiceName, Description, BasePrice FROM dbo.Services";
                    SqlDataAdapter adapter = new SqlDataAdapter(query, connection);
                    DataTable table = new DataTable();
                    adapter.Fill(table);
                    dgServices.ItemsSource = table.DefaultView;
                }
            }
            catch (Exception ex)
            { 
                MessageBox.Show("Eroare la încărcarea serviciilor: " + ex.Message); 
            }
        }

        private void dgServices_SelectionChanged(object sender, System.Windows.Controls.SelectionChangedEventArgs e)
        {
            if (dgServices.SelectedItem != null)
            {
                DataRowView row = (DataRowView)dgServices.SelectedItem;

                txtEditServiceName.Text = row["ServiceName"].ToString();
                txtEditDescription.Text = row["Description"].ToString();
                txtEditPrice.Text = row["BasePrice"].ToString();
            }
        }

        private void btnUpdateService_Click(object sender, RoutedEventArgs e)
        {
            if (dgServices.SelectedItem == null)
            {
                MessageBox.Show("Selectează un serviciu din tabel mai întâi!");
                return;
            }

            if (string.IsNullOrWhiteSpace(txtEditServiceName.Text) || string.IsNullOrWhiteSpace(txtEditPrice.Text))
            {
                MessageBox.Show("Numele și prețul sunt obligatorii!");
                return;
            }

            if (!decimal.TryParse(txtEditPrice.Text, out decimal newPrice))
            {
                MessageBox.Show("Te rog introdu o valoare numerică validă pentru preț (folosește virgula pentru zecimale).");
                return;
            }

            DataRowView row = (DataRowView)dgServices.SelectedItem;
            int serviceId = Convert.ToInt32(row["Id"]);

            try
            {
                string connString = ConfigurationManager.ConnectionStrings["DBConnection"].ConnectionString;
                using (SqlConnection connection = new SqlConnection(connString))
                {
                    connection.Open();
                    string query = "UPDATE dbo.Services SET ServiceName = @Name, Description = @Desc, BasePrice = @Price WHERE Id = @Id";
                    using (SqlCommand command = new SqlCommand(query, connection))
                    {
                        command.Parameters.AddWithValue("@Name", txtEditServiceName.Text);
                        command.Parameters.AddWithValue("@Desc", txtEditDescription.Text);
                        command.Parameters.AddWithValue("@Price", newPrice);
                        command.Parameters.AddWithValue("@Id", serviceId);
                        command.ExecuteNonQuery();
                    }
                }

                MessageBox.Show("Serviciul a fost actualizat cu succes!");
                LoadServices();
            }
            catch (Exception ex)
            {
                MessageBox.Show("Eroare la actualizare: " + ex.Message);
            }
        }

        private void LoadUsers()
        {
            try
            {
                string connString = ConfigurationManager.ConnectionStrings["DBConnection"].ConnectionString;
                using (SqlConnection connection = new SqlConnection(connString))
                {
                    string query = "SELECT Id, FirstName, LastName, Email, Phone, Role FROM dbo.Users";
                    SqlDataAdapter adapter = new SqlDataAdapter(query, connection);
                    DataTable table = new DataTable();
                    adapter.Fill(table);
                    dgUsers.ItemsSource = table.DefaultView;
                }
            }
            catch (Exception ex) { MessageBox.Show("Eroare la încărcarea utilizatorilor: " + ex.Message); }
        }

        private void btnUpdateRole_Click(object sender, RoutedEventArgs e)
        {
            if (dgUsers.SelectedItem == null || cmbRole.SelectedItem == null)
            {
                MessageBox.Show("Selectează un utilizator și un rol nou!");
                return;
            }

            DataRowView row = (DataRowView)dgUsers.SelectedItem;
            int userId = Convert.ToInt32(row["Id"]);
            string newRole = ((System.Windows.Controls.ComboBoxItem)cmbRole.SelectedItem).Content.ToString();

            try
            {
                string connString = ConfigurationManager.ConnectionStrings["DBConnection"].ConnectionString;
                using (SqlConnection connection = new SqlConnection(connString))
                {
                    connection.Open();
                    string query = "UPDATE dbo.Users SET Role = @Role WHERE Id = @Id";
                    using (SqlCommand command = new SqlCommand(query, connection))
                    {
                        command.Parameters.AddWithValue("@Role", newRole);
                        command.Parameters.AddWithValue("@Id", userId);
                        command.ExecuteNonQuery();
                    }
                }
                MessageBox.Show($"Utilizatorul are acum rolul de: {newRole}");
                LoadUsers();
                LoadStats();
            }
            catch (Exception ex)
            {
                MessageBox.Show("Eroare la modificarea rolului: " + ex.Message);
            }
        }

        private void btnClearServiceFields_Click(object sender, RoutedEventArgs e)
        {
            dgServices.SelectedItem = null;
            txtEditServiceName.Clear();
            txtEditDescription.Clear();
            txtEditPrice.Clear();
        }

        private void btnAddService_Click(object sender, RoutedEventArgs e)
        {
            if (string.IsNullOrWhiteSpace(txtEditServiceName.Text) || string.IsNullOrWhiteSpace(txtEditPrice.Text))
            {
                MessageBox.Show("Numele și prețul sunt obligatorii pentru un serviciu nou!");
                return;
            }

            if (!decimal.TryParse(txtEditPrice.Text, out decimal newPrice))
            {
                MessageBox.Show("Introdu un preț valid!");
                return;
            }

            try
            {
                string connString = ConfigurationManager.ConnectionStrings["DBConnection"].ConnectionString;
                using (SqlConnection connection = new SqlConnection(connString))
                {
                    connection.Open();
                    string query = "INSERT INTO dbo.Services (ServiceName, Description, BasePrice) VALUES (@Name, @Desc, @Price)";
                    using (SqlCommand command = new SqlCommand(query, connection))
                    {
                        command.Parameters.AddWithValue("@Name", txtEditServiceName.Text);
                        command.Parameters.AddWithValue("@Desc", txtEditDescription.Text);
                        command.Parameters.AddWithValue("@Price", newPrice);
                        command.ExecuteNonQuery();
                    }
                }

                MessageBox.Show("Serviciul a fost adăugat cu succes!");
                btnClearServiceFields_Click(sender, e);
                LoadServices();
            }
            catch (Exception ex)
            {
                MessageBox.Show("Eroare la adăugare: " + ex.Message);
            }
        }

        private void btnDeleteService_Click(object sender, RoutedEventArgs e)
        {
            if (dgServices.SelectedItem == null)
            {
                MessageBox.Show("Selectează un serviciu din tabel pe care vrei să-l ștergi!", "Atenție");
                return;
            }

            MessageBoxResult result = MessageBox.Show("Ești sigur că vrei să ștergi acest serviciu definitiv?", "Confirmare Ștergere", MessageBoxButton.YesNo, MessageBoxImage.Warning);
            if (result == MessageBoxResult.Yes)
            {
                DataRowView row = (DataRowView)dgServices.SelectedItem;
                int serviceId = Convert.ToInt32(row["Id"]);

                try
                {
                    string connString = ConfigurationManager.ConnectionStrings["DBConnection"].ConnectionString;
                    using (SqlConnection connection = new SqlConnection(connString))
                    {
                        connection.Open();
                        string query = "DELETE FROM dbo.Services WHERE Id = @Id";
                        using (SqlCommand command = new SqlCommand(query, connection))
                        {
                            command.Parameters.AddWithValue("@Id", serviceId);
                            command.ExecuteNonQuery();
                        }
                    }

                    MessageBox.Show("Serviciul a fost șters!");
                    btnClearServiceFields_Click(sender, e);
                    LoadServices();
                }
                catch (Exception ex)
                {
                    MessageBox.Show("Eroare la ștergere: " + ex.Message);
                }
            }
        }
    }
}
