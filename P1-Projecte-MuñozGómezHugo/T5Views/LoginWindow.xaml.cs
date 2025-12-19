using System;
using System.Windows;
using P1_T4_DAOOracle;
using P1_T4_Model;

namespace T5Views
{
    /// <summary>
    /// Finestra d'inici de sessió. Gestiona l'autenticació contra la base de dades
    /// i la verificació segura de contrasenyes.
    /// </summary>
    public partial class LoginWindow : Window
    {
        public LoginWindow()
        {
            InitializeComponent();
        }

        /// <summary>
        /// Gestiona l'esdeveniment de clic al botó de Login.
        /// </summary>
        private void btnLogin_Click(object sender, RoutedEventArgs e)
        {
            string loginInput = txtUsuari.Text;
            string passwordInput = txtPassword.Password;

            // 1. Validació bàsica: Comprovem que els camps no estiguin buits
            if (string.IsNullOrWhiteSpace(loginInput) || string.IsNullOrWhiteSpace(passwordInput))
            {
                lblError.Text = "Si us plau, omple tots els camps.";
                lblError.Visibility = Visibility.Visible;
                return;
            }

            // Amaguem errors previs i bloquegem el botó per evitar dobles clics
            lblError.Visibility = Visibility.Collapsed;
            btnLogin.IsEnabled = false;

            try
            {
                bool loginCorrecte = false;
                string nomComplet = "";

                // 2. Connexió a BBDD: Obrim una unitat de treball (Unit of Work)
                OracleSQLFactory.getUWO(uow =>
                {
                    // Recuperem l'usuari pel seu login (CASE INSENSITIVE habitualment gestionat pel DAO)
                    Usuari usuariBBDD = uow.Usuaris.GetUsuariByLogin(loginInput);

                    if (usuariBBDD != null)
                    {
                        // 3. Verificació de contrasenya:
                        // Comparem la contrasenya introduïda (text pla) amb el Hash emmagatzemat a la BBDD.
                        // BCrypt gestiona automàticament el 'salt' i l'algoritme de hash.
                        if (BCrypt.Net.BCrypt.Verify(passwordInput, usuariBBDD.PasswordHash))
                        {
                            loginCorrecte = true;
                            nomComplet = usuariBBDD.NomComplet;
                        }
                    }
                });

                if (loginCorrecte)
                {
                    // 4. Auditoria: Si el login és correcte, registrem l'accés a l'historial
                    OracleSQLFactory.getUWO(uow =>
                    {
                        uow.Usuaris.RegistrarAcces(loginInput);
                    });

                    // 5. Navegació: Instanciem i mostrem la finestra principal
                    // Passem les dades de l'usuari per personalitzar la interfície
                    MainWindow main = new MainWindow(nomComplet, loginInput);
                    main.Show();

                    // Tanquem la finestra de login actual
                    this.Close();
                }
                else
                {
                    // Feedback visual si l'usuari o la contrasenya fallen
                    lblError.Text = "Usuari o contrasenya incorrectes.";
                    lblError.Visibility = Visibility.Visible;
                    txtPassword.Clear();
                }
            }
            catch (Exception ex)
            {
                // Gestió d'errors de connexió o base de dades
                MessageBox.Show("Error de connexió:\n" + ex.Message, "Error Crític", MessageBoxButton.OK, MessageBoxImage.Error);
            }
            finally
            {
                // Sempre reactivem el botó, tant si ha anat bé com si ha fallat
                btnLogin.IsEnabled = true;
            }
        }
    }
}