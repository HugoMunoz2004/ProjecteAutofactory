using P1_T4_DAOOracle; // Per accedir a la Factory i UnitOfWork
using P1_T4_Model;      // Per accedir a la classe Usuari
using System;
using System.Windows;
using BCrypt.Net;       // Necessari per verificar la contrasenya

namespace P1_T5_Views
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

            lblError.Visibility = Visibility.Collapsed; // Amaguem l'error anterior
            btnLogin.IsEnabled = false; // Evitem doble clic

            try
            {
                bool loginCorrecte = false;
                string nomComplet = "";

                // 2. Connexió a BBDD mitjançant la teva Factory
                OracleSQLFactory.getUWO(uow =>
                {
                    // Busquem l'usuari pel Login (mètode que has de tenir al DAOUsuari)
                    Usuari usuariBBDD = uow.Usuaris.GetUsuariByLogin(loginInput);

                    if (usuariBBDD != null)
                    {
                        // 3. Verificació segura amb BCrypt
                        // Compara el text escrit amb el hash guardat a Oracle
                        if (BCrypt.Net.BCrypt.Verify(passwordInput, usuariBBDD.PasswordHash))
                        {
                            loginCorrecte = true;
                            nomComplet = usuariBBDD.NomComplet;
                        }
                    }
                });

                if (loginCorrecte)
                {
                    // LOGIN OK: Obrim la finestra principal
                    MainWindow main = new MainWindow();
                    main.Show();

                    // Tanquem aquesta finestra
                    this.Close();
                }
                else
                {
                    // LOGIN KO
                    lblError.Text = "Usuari o contrasenya incorrectes.";
                    lblError.Visibility = Visibility.Visible;
                    txtPassword.Clear();
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show("Error de connexió amb la base de dades:\n" + ex.Message,
                                "Error Crític",
                                MessageBoxButton.OK,
                                MessageBoxImage.Error);
            }
            finally
            {
                btnLogin.IsEnabled = true; // Reactivem el botó
            }
        }
    }
}