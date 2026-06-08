using Microsoft.Data.SqlClient;
using System.Configuration;
using System.Data;
using System.Windows;
using System.Windows.Controls;

namespace ServiceIT
{
    public partial class ClientWindow : Window
    {
        private string loggedClientEmail = "";
        private string loggedFirstName = "";
        private string loggedLastName = "";
        private string loggedPhone = "";
        private string loggedPassword = "";
        private string loggedCounty = "";
        private string loggedCity = "";
        private string currentService = "";
        private string loggedExactAddress = "";

        public ClientWindow(string loggedEmail)
        {
            InitializeComponent();
            loggedClientEmail = loggedEmail;

            LoadUserData();
            VerifyNotifications();
            LoadServices();
        }

        private void LoadUserData()
        {
            try
            {
                string connString = ConfigurationManager.ConnectionStrings["DBConnection"].ConnectionString;
                using (SqlConnection connection = new SqlConnection(connString))
                {
                    string query = "SELECT * FROM dbo.Users WHERE Email = @Email";
                    using (SqlCommand command = new SqlCommand(query, connection))
                    {
                        command.Parameters.AddWithValue("@Email", loggedClientEmail);

                        SqlDataAdapter adapter = new SqlDataAdapter(command);
                        DataTable table = new DataTable();
                        adapter.Fill(table);

                        if (table.Rows.Count > 0)
                        {
                            loggedFirstName = table.Rows[0]["FirstName"].ToString();
                            loggedLastName = table.Rows[0]["LastName"].ToString();
                            loggedPhone = table.Rows[0]["Phone"].ToString();
                            loggedPassword = table.Rows[0]["Password"].ToString();
                            loggedCounty = table.Rows[0]["County"] != DBNull.Value ? table.Rows[0]["County"].ToString() : "";
                            loggedCity = table.Rows[0]["City"] != DBNull.Value ? table.Rows[0]["City"].ToString() : "";
                            loggedExactAddress = table.Rows[0]["ExactAddress"] != DBNull.Value ? table.Rows[0]["ExactAddress"].ToString() : "";
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show("Eroare la încărcarea datelor contului: " + ex.Message);
            }
        }

        private void btnClose_Click(object sender, RoutedEventArgs e)
        {
            Application.Current.Shutdown();
        }

        private void Window_MouseLeftButtonDown(object sender, System.Windows.Input.MouseButtonEventArgs e)
        {
            DragMove();
        }

        private void btnServices_Click(object sender, RoutedEventArgs e)
        {
            gridServices.Visibility = Visibility.Visible;
            gridOrder.Visibility = Visibility.Collapsed;
            gridStatus.Visibility = Visibility.Collapsed;
            gridProfile.Visibility = Visibility.Collapsed;
        }

        private void btnStatus_Click(object sender, RoutedEventArgs e)
        {
            gridServices.Visibility = Visibility.Collapsed;
            gridOrder.Visibility = Visibility.Collapsed;
            gridStatus.Visibility = Visibility.Visible;
            gridProfile.Visibility = Visibility.Collapsed;

            btnStatus.Content = "STATUS COMENZI";
            var normalBrush = new System.Windows.Media.SolidColorBrush((System.Windows.Media.Color)System.Windows.Media.ColorConverter.ConvertFromString("#C4F1BE"));
            btnStatus.Foreground = normalBrush;
            btnStatus.BorderBrush = normalBrush;

            try
            {
                string connString = ConfigurationManager.ConnectionStrings["DBConnection"].ConnectionString;
                using (SqlConnection connection = new SqlConnection(connString))
                {
                    connection.Open();
                    string updateQuery = "UPDATE dbo.Notifications SET IsRead = 1 WHERE ClientEmail = @Email AND IsRead = 0";
                    using (SqlCommand cmd = new SqlCommand(updateQuery, connection))
                    {
                        cmd.Parameters.AddWithValue("@Email", loggedClientEmail);
                        cmd.ExecuteNonQuery();
                    }
                }
            }
            catch 
            {
            }

            try
            {
                string connString = ConfigurationManager.ConnectionStrings["DBConnection"].ConnectionString;
                using (SqlConnection connection = new SqlConnection(connString))
                {
                    string query = "SELECT DeviceModel, ProblemDescription, Status FROM dbo.Orders WHERE ClientEmail = @Email ORDER BY Id DESC";
                    using (SqlCommand command = new SqlCommand(query, connection))
                    {
                        command.Parameters.AddWithValue("@Email", loggedClientEmail);
                        SqlDataAdapter adapter = new SqlDataAdapter(command);
                        DataTable table = new DataTable("");
                        adapter.Fill(table);
                        dgClientOrders.ItemsSource = table.DefaultView;
                    }
                }

                LoadNotifications();
            }
            catch (Exception ex)
            {
                MessageBox.Show("A apărut o eroare la încărcarea datelor: " + ex.Message);
            }
        }

        private void btnProfile_Click(object sender, RoutedEventArgs e)
        {
            gridServices.Visibility = Visibility.Collapsed;
            gridOrder.Visibility = Visibility.Collapsed;
            gridStatus.Visibility = Visibility.Collapsed;
            gridProfile.Visibility = Visibility.Visible;

            txtProfileEmail.Text = loggedClientEmail;
            txtProfileFirstName.Text = loggedFirstName;
            txtProfileLastName.Text = loggedLastName;
            txtProfilePhone.Text = loggedPhone;
            txtProfilePassword.Text = loggedPassword;
            txtProfileCounty.Text = loggedCounty;
            txtProfileCity.Text = loggedCity;
        }

        private void btnLogOut_Click(object sender, RoutedEventArgs e)
        {
            LoginWindow login = new LoginWindow();
            login.Show();
            this.Close();
        }

        private void btnBackToServices_Click(object sender, RoutedEventArgs e)
        {
            gridOrder.Visibility = Visibility.Collapsed;
            gridServices.Visibility = Visibility.Visible;
        }

        private void DeliveryMethod_Switched(object sender, RoutedEventArgs e)
        {
            if (panelAddress == null) return;

            if (rbCourier.IsChecked == true)
            {
                panelAddress.Visibility = Visibility.Visible;
            }
            else if (rbStore.IsChecked == true)
            {
                panelAddress.Visibility = Visibility.Collapsed;
            }
        }

        private void btnSubmit_Click(object sender, RoutedEventArgs e)
        {
            if (string.IsNullOrWhiteSpace(txtDeviceModel.Text) || string.IsNullOrWhiteSpace(txtProblemDescription.Text))
            {
                MessageBox.Show("Te rugăm să introduci detaliile dispozitivului și să descrii problema!");
                return;
            }

            string deliveryMethod = rbCourier.IsChecked == true ? "Curier" : "Predare personală";

            if (rbCourier.IsChecked == true)
            {
                if (string.IsNullOrWhiteSpace(txtCounty.Text) || string.IsNullOrWhiteSpace(txtCity.Text) || string.IsNullOrWhiteSpace(txtExactAddress.Text))
                {
                    MessageBox.Show("Pentru preluarea prin curier, te rugăm să completezi județul, localitatea și adresa exactă!");
                    return;
                }
            }

            try
            {
                string connString = ConfigurationManager.ConnectionStrings["DBConnection"].ConnectionString;

                using (SqlConnection connection = new SqlConnection(connString))
                {
                    SqlDataAdapter adapter = new SqlDataAdapter("SELECT * FROM dbo.Orders", connection);

                    SqlCommandBuilder commandBuilder = new SqlCommandBuilder(adapter);

                    DataTable table = new DataTable();
                    adapter.Fill(table);

                    DataRow row = table.NewRow();

                    row["ClientEmail"] = txtEmail.Text;
                    row["ClientFirstName"] = txtClientFirstName.Text;
                    row["ClientLastName"] = txtClientLastName.Text;
                    row["ClientPhone"] = txtPhone.Text;
                    row["ServiceName"] = currentService;
                    row["DeliveryMethod"] = deliveryMethod;
                    row["DeviceModel"] = txtDeviceModel.Text;
                    row["ProblemDescription"] = txtProblemDescription.Text;
                    row["Status"] = "În Așteptare";
                    row["OrderDate"] = DateTime.Now;

                    if (rbCourier.IsChecked == true)
                    {
                        row["County"] = txtCounty.Text;
                        row["City"] = txtCity.Text;
                        row["ExactAddress"] = txtExactAddress.Text;
                    }
                    else
                    {
                        row["County"] = DBNull.Value;
                        row["City"] = DBNull.Value;
                        row["ExactAddress"] = DBNull.Value;
                    }

                    table.Rows.Add(row);
                    adapter.Update(table);
                }

                MessageBox.Show("Comanda a fost înregistrată cu succes!");
                btnBackToServices_Click(sender, e);
            }
            catch (Exception ex)
            {
                MessageBox.Show("A apărut o eroare la salvarea comenzii: " + ex.Message);
            }
        }

        private void btnDynamicService_Click(object sender, RoutedEventArgs e)
        {
            Button clickedButton = (Button)sender;

            string serviceName = clickedButton.Tag.ToString();

            OpenForm(serviceName);
        }

        private void OpenForm(string serviceName)
        {
            currentService = serviceName;
            txtSelectedService.Text = "Serviciu ales: " + serviceName;

            txtEmail.Text = loggedClientEmail;
            txtClientFirstName.Text = loggedFirstName;
            txtClientLastName.Text = loggedLastName;
            txtPhone.Text = loggedPhone;
            txtCounty.Text = loggedCounty;
            txtCity.Text = loggedCity;
            txtExactAddress.Text = loggedExactAddress;

            txtDeviceModel.Clear();
            txtProblemDescription.Clear();

            gridServices.Visibility = Visibility.Collapsed;
            gridOrder.Visibility = Visibility.Visible;
        }

        private void btnSaveProfile_Click(object sender, RoutedEventArgs e)
        {
            string newPassword = txtProfilePassword.Text;

            if (newPassword.Length < 8 || !newPassword.Any(char.IsUpper) || !newPassword.Any(char.IsDigit))
            {
                MessageBox.Show("Parola trebuie să conțină minim 8 caractere, cel puțin o literă mare și o cifră!");
                return;
            }

            string connString = ConfigurationManager.ConnectionStrings["DBConnection"].ConnectionString;
            using (SqlConnection connection = new SqlConnection(connString))
            {
                string query = "SELECT * FROM dbo.Users WHERE Email = @Email";
                using (SqlCommand command = new SqlCommand(query, connection))
                {
                    command.Parameters.AddWithValue("@Email", loggedClientEmail);

                    SqlDataAdapter adapter = new SqlDataAdapter(command);
                    SqlCommandBuilder builder = new SqlCommandBuilder(adapter);

                    DataTable table = new DataTable();
                    adapter.Fill(table);

                    if (table.Rows.Count > 0)
                    {
                        table.Rows[0]["FirstName"] = txtProfileFirstName.Text;
                        table.Rows[0]["LastName"] = txtProfileLastName.Text;
                        table.Rows[0]["County"] = txtProfileCounty.Text;
                        table.Rows[0]["City"] = txtProfileCity.Text;
                        table.Rows[0]["Phone"] = txtProfilePhone.Text;
                        table.Rows[0]["Password"] = txtProfilePassword.Text;

                        adapter.Update(table);

                    }
                }
            }

            loggedFirstName = txtProfileFirstName.Text;
            loggedLastName = txtProfileLastName.Text;
            loggedPhone = txtProfilePhone.Text;
            loggedPassword = txtProfilePassword.Text;
            loggedCounty = txtProfileCounty.Text;
            loggedCity = txtProfileCity.Text;

            MessageBox.Show("Profilul a fost salvat cu succes!");
        }

        private void LoadServices()
        {
            try
            {
                string connString = ConfigurationManager.ConnectionStrings["DBConnection"].ConnectionString;
                using (SqlConnection connection = new SqlConnection(connString))
                {
                    string query = "SELECT ServiceName, Description, BasePrice FROM dbo.Services";
                    SqlDataAdapter adapter = new SqlDataAdapter(query, connection);
                    DataTable table = new DataTable();
                    adapter.Fill(table);

                    icServices.ItemsSource = table.DefaultView;
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show("Eroare la încărcarea serviciilor: " + ex.Message);
            }
        }

        private void txtPhone_PreviewTextInput(object sender, System.Windows.Input.TextCompositionEventArgs e)
        {
            if (!char.IsDigit(e.Text[0]))
            {
                e.Handled = true;
            }
        }

        private void LoadNotifications()
        {
            try
            {
                string connString = ConfigurationManager.ConnectionStrings["DBConnection"].ConnectionString;
                using (SqlConnection connection = new SqlConnection(connString))
                {
                    string query = "SELECT CreatedAt, Message FROM dbo.Notifications WHERE ClientEmail = @Email ORDER BY CreatedAt DESC";
                    using (SqlCommand command = new SqlCommand(query, connection))
                    {
                        command.Parameters.AddWithValue("@Email", loggedClientEmail);
                        SqlDataAdapter adapter = new SqlDataAdapter(command);
                        DataTable table = new DataTable();
                        adapter.Fill(table);
                        dgNotifications.ItemsSource = table.DefaultView;
                    }
                }
            }
            catch (Exception ex) 
            { 
                MessageBox.Show("Eroare la mesaje: " + ex.Message); 
            }
        }

        private void VerifyNotifications()
        {
            try
            {
                string connString = ConfigurationManager.ConnectionStrings["DBConnection"].ConnectionString;
                using (SqlConnection connection = new SqlConnection(connString))
                {
                    connection.Open();
                    string query = "SELECT COUNT(*) FROM dbo.Notifications WHERE ClientEmail = @Email AND IsRead = 0";
                    using (SqlCommand command = new SqlCommand(query, connection))
                    {
                        command.Parameters.AddWithValue("@Email", loggedClientEmail);
                        int mesajeNoi = (int)command.ExecuteScalar();

                        if (mesajeNoi > 0)
                        {
                            btnStatus.Content = $"STATUS ({mesajeNoi} MESAJE)";

                            var orangeBrush = new System.Windows.Media.SolidColorBrush(
                                (System.Windows.Media.Color)System.Windows.Media.ColorConverter.ConvertFromString("#F39C12"));

                            btnStatus.Foreground = orangeBrush;
                            btnStatus.BorderBrush = orangeBrush;
                        }
                    }
                }
            }
            catch 
            {
            }
        }
    }
}
