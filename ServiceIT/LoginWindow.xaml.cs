using System.Windows;
using Microsoft.Data.SqlClient;
using System.Configuration;
using System.Data;

namespace ServiceIT
{
    public partial class LoginWindow : Window
    {
        public LoginWindow()
        {
            InitializeComponent();
        }

        private void btnLogin_Click(object sender, RoutedEventArgs e)
        {
            string email = txtEmail.Text;
            string pass = txtPass.Password;

            String? connString;
            SqlConnection? connection;
            SqlDataAdapter? adapter;
            DataTable table = new DataTable("Users");


            if (string.IsNullOrWhiteSpace(email) || string.IsNullOrWhiteSpace(pass))
            {
                MessageBox.Show("Introdu toate datele!");
                return;
            }

            try
            {
                connString = ConfigurationManager.ConnectionStrings["DBConnection"].ConnectionString;

                using (connection = new SqlConnection(connString))
                {
                    string query = "SELECT Role FROM dbo.Users WHERE Email = @Email AND Password = @Password";

                    using (SqlCommand command = new SqlCommand(query, connection))
                    {
                        command.Parameters.AddWithValue("@Email", email);
                        command.Parameters.AddWithValue("@Password", pass);

                        adapter = new SqlDataAdapter(command);
                        table = new DataTable("Users");

                        adapter.Fill(table);

                        if (table.Rows.Count > 0)
                        {
                            string role = table.Rows[0]["Role"].ToString();

                            if (role == "Admin")
                            {
                                AdminWindow admin = new AdminWindow();
                                admin.Show();
                            }
                            else if (role == "Angajat")
                            {
                                EmployeeWindow employee = new EmployeeWindow();
                                employee.Show();
                            }
                            else
                            {
                                ClientWindow client = new ClientWindow(txtEmail.Text);
                                client.Show();
                            }
                            this.Close();
                        }
                        else
                        {
                            MessageBox.Show("Email sau parolă incorecte!");
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show("Eroare la conectarea cu baza de date: " + ex.Message);
            }
        }

        private void btnRegister_Click(object sender, RoutedEventArgs e)
        {
            RegisterWindow register = new RegisterWindow();
            register.Show();
            this.Close();
        }

        private void btnClose_Click(object sender, RoutedEventArgs e)
        {
            Application.Current.Shutdown();
        }

        private void Window_MouseLeftButtonDown(object sender, System.Windows.Input.MouseButtonEventArgs e)
        {
            DragMove();
        }
    }
}
