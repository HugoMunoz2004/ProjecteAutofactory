using System;
using System.Windows;
using P1_T4_DAOOracle;
using P1_T4_Model;

namespace T5Views
{
    public partial class LoginWindow : Window
    {
        public LoginWindow()
        {
            InitializeComponent();
        }

        private void btnLogin_Click(object sender, RoutedEventArgs e)
        {
            string loginInput = txtUsuari.Text;
            string passwordInput = txtPassword.Password;

            // 1. Validació bàsica
            if (string.IsNullOrWhiteSpace(loginInput) || string.IsNullOrWhiteSpace(passwordInput))
            {
                lblError.Text = "Si us plau, omple tots els camps.";
                lblError.Visibility = Visibility.Visible;
                return;
            }

            lblError.Visibility = Visibility.Collapsed;
            btnLogin.IsEnabled = false;

            try
            {
                bool loginCorrecte = false;
                string nomComplet = "";

                // 2. Connexió a BBDD mitjançant la Factory
                OracleSQLFactory.getUWO(uow =>
                {
                    // Nota: Assegura't que al DAOUsuari el mètode es digui 'GetUsuariByLogin'
                    Usuari usuariBBDD = uow.Usuaris.GetUsuariByLogin(loginInput);

                    if (usuariBBDD != null)
                    {
                        // 3. Verificació de contrasenya (Hash)
                        // Si no tens BCrypt instal·lat, fes una comparació directa: if (passwordInput == usuariBBDD.PasswordHash)
                        if (BCrypt.Net.BCrypt.Verify(passwordInput, usuariBBDD.PasswordHash))
                        {
                            loginCorrecte = true;
                            nomComplet = usuariBBDD.NomComplet;
                        }
                    }
                });

                if (loginCorrecte)
                {
                    // 4. Registrem l'accés a l'historial
                    OracleSQLFactory.getUWO(uow =>
                    {
                        uow.Usuaris.RegistrarAcces(loginInput);
                    });

                    // 5. Obrim la finestra principal
                    MainWindow main = new MainWindow(nomComplet, loginInput);
                    main.Show();
                    this.Close();
                }
                else
                {
                    lblError.Text = "Usuari o contrasenya incorrectes.";
                    lblError.Visibility = Visibility.Visible;
                    txtPassword.Clear();
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show("Error de connexió:\n" + ex.Message, "Error Crític", MessageBoxButton.OK, MessageBoxImage.Error);
            }
            finally
            {
                btnLogin.IsEnabled = true;
            }
        }
    }
}