using Microsoft.Data.SqlClient;
using System.Configuration;
using System.Data;
using System.IO;
using System.Windows;
using System.Windows.Controls;

namespace ServiceIT
{
    public partial class RegisterWindow : Window
    {
        private Dictionary<string, List<string>> countyDictionary = new Dictionary<string, List<string>>();

        String? connString;
        SqlConnection? connection;
        SqlDataAdapter? adapter;
        SqlCommandBuilder? commandBuilder;
        DataTable table = new DataTable("Users");

        public RegisterWindow()
        {
            InitializeComponent();

            FileReader();

            connString = ConfigurationManager.ConnectionStrings["DBConnection"].ConnectionString;
            connection = new SqlConnection(connString);

            adapter = new SqlDataAdapter("SELECT ID, FirstName, LastName, Email, Password, Phone, County, City, Role FROM dbo.Users", connection);
            commandBuilder = new SqlCommandBuilder(adapter);

            LoadData();
        }

        public void LoadData()
        {
            if (adapter == null)
                return;
            try
            {
                table.Clear();
                adapter.Fill(table);
            }
            catch (Exception ex)
            {
                MessageBox.Show("Eroare la incarcare: " + ex.Message);
            }
        }

        private void FileReader()
        {
            try
            {
                string filePath = "judete_localitati.txt";

                string[] lines = File.ReadAllLines(filePath);

                foreach (string line in lines)
                {
                    string[] type = line.Split(';');

                    if (type.Length == 2)
                    {
                        string county = type[0];
                        string city = type[1];

                        if (!countyDictionary.ContainsKey(county))
                        {
                            countyDictionary[county] = new List<string>();

                            cmbCounty.Items.Add(county);
                        }

                        countyDictionary[county].Add(city);
                    }
                }
            }
            catch(Exception ex)
            {
                MessageBox.Show("A apărut o eroare: " + ex.Message);
            }
        }


        private void cmbCounty_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            cmbCity.Items.Clear();

            if (cmbCounty.SelectedItem != null)
            {
               string selectedCounty = cmbCounty.SelectedItem.ToString();

                foreach (string city in countyDictionary[selectedCounty])
                {
                    cmbCity.Items.Add(city);
                }
            }
        }

        private void btnRegister_Click(object sender, RoutedEventArgs e)
        { 
            string firstName = txtFirstName.Text;
            string lastName = txtLastName.Text;
            string email = txtEmail.Text;
            string pass = txtPass.Password;
            string confirm = txtConfirm.Password;
            string phone = txtPhone.Text;
            string county = "";
            string city = "";
            
            if (cmbCounty.SelectedItem != null)
            {
                county = cmbCounty.SelectedItem.ToString();
            }

            if (cmbCity.SelectedItem != null)
            {
                city = cmbCity.SelectedItem.ToString();
            }

            if (string.IsNullOrWhiteSpace(firstName) || string.IsNullOrWhiteSpace(lastName) || string.IsNullOrWhiteSpace(email) || string.IsNullOrWhiteSpace(pass) || string.IsNullOrWhiteSpace(confirm) || string.IsNullOrWhiteSpace(phone) || string.IsNullOrWhiteSpace(county) || string.IsNullOrWhiteSpace(city))
            {
                MessageBox.Show("Te rog să completezi toate câmpurile!");
                return;
            }

            if (!email.Contains('@') || !email.Contains('.'))
            {
                MessageBox.Show("Email invalid!");
                return;
            }

            if (chkPassLength.IsChecked == false || chkPassUpper.IsChecked == false || chkPassNumber.IsChecked == false)
            {
                MessageBox.Show("Parola trebuie să îndeplinească toate condițiile!");
                return;
            }

            if(pass != confirm)
            {
                MessageBox.Show("Parolele nu coincid!");
                return;
            }

            try
            {
                DataRow row = table.NewRow();
                row["FirstName"] = firstName;
                row["LastName"] = lastName;
                row["Email"] = email;
                row["Password"] = pass;
                row["Phone"] = phone;
                row["County"] = county;
                row["City"] = city;
                row["Role"] = "Client";
                table.Rows.Add(row);

                adapter!.Update(table);
                LoadData();

                MessageBox.Show("Contul a fost creat cu succes");
                LoginWindow login = new LoginWindow();
                login.Show();
                this.Close();
            }
            catch (Exception ex)
            {
                MessageBox.Show("A apărut o eroare: " + ex.Message);
            }
        }

        private void txtPass_PasswordChanged(object sender, RoutedEventArgs e)
        {
            string pass = txtPass.Password;

            chkPassLength.IsChecked = pass.Length >= 8;

            chkPassUpper.IsChecked = pass.Any(char.IsUpper);

            chkPassNumber.IsChecked = pass.Any(char.IsNumber);
        }

        private void btnBack_Click(object sender, RoutedEventArgs e)
        {
            LoginWindow login = new LoginWindow();
            login.Show();
            this.Close();
        }
        private void btnClose_Click(object sender, RoutedEventArgs e)
        {
            this.Close();
        }
        private void Window_MouseLeftButtonDown(object sender, System.Windows.Input.MouseButtonEventArgs e)
        {
            DragMove();
        }

        private void txtPhone_PreviewTextInput(object sender, System.Windows.Input.TextCompositionEventArgs e)
        {
            if (!char.IsDigit(e.Text[0]))
            {
                e.Handled = true;
            }
        }
    }
}
