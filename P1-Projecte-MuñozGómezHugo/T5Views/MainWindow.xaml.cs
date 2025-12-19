using P1_T4_DAOOracle;
using P1_T4_Model;
using System;
using System.Linq;
using System.Windows;

namespace T5Views
{
    /// <summary>
    /// Finestra principal de l'aplicació (Dashboard).
    /// Mostra un resum de l'estat del sistema i botons de navegació.
    /// </summary>
    public partial class MainWindow : Window
    {
        private string _loginActual;

        /// <summary>
        /// Constructor que rep la informació de l'usuari loguejat.
        /// </summary>
        /// <param name="nomComplet">Nom per mostrar a la benvinguda.</param>
        /// <param name="login">Login per consultar l'historial.</param>
        public MainWindow(string nomComplet, string login)
        {
            InitializeComponent();
            _loginActual = login;

            // Configuració inicial de la interfície
            txtBenvingudaUsuari.Text = $"Usuari connectat: {nomComplet}";
            txtLastLogin.Text = "Cercant historial d'accessos...";

            // Carreguem les dades del dashboard
            CarregarEstadistiques();
        }

        /// <summary>
        /// Connecta amb la BBDD per obtenir recomptes i l'últim accés.
        /// </summary>
        private void CarregarEstadistiques()
        {
            try
            {
                OracleSQLFactory.getUWO(uow =>
                {
                    // A. Comptadors de registres
                    var productes = uow.Productes.getProductes();
                    txtCountProductes.Text = productes.Count.ToString();

                    var components = uow.Components.getComponents();
                    txtCountComponents.Text = components.Count.ToString();

                    // B. Obtenció de l'últim component afegit
                    if (components.Count > 0)
                    {
                        var ultim = components.Last(); // LINQ per agafar l'últim de la llista
                        txtLastComponent.Text = ultim.Nom;
                    }
                    else
                    {
                        txtLastComponent.Text = "Cap";
                    }

                    // C. Historial de Logins
                    // Obtenim l'últim accés global d'altres usuaris
                    string ultimAcces = uow.Usuaris.ObtenirUltimAccesGlobal(_loginActual);

                    Dispatcher.Invoke(() =>
                    {
                        txtLastLogin.Text = ultimAcces;
                    });
                });
            }
            catch (Exception ex)
            {
                MessageBox.Show("Error carregant dades: " + ex.Message, "Error", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        /// <summary>
        /// Navegació cap a la gestió de Productes.
        /// </summary>
        private void btnProductes_Click(object sender, RoutedEventArgs e)
        {
            ProductesWindow finestra = new ProductesWindow();

            // Tanquem la finestra actual per "netejar" la pantalla
            // Nota: Depenent de la configuració de l'App, tancar la MainWindow podria tancar l'app.
            this.Close();

            // Obrim la nova finestra en mode modal (bloqueja l'execució fins que es tanca)
            finestra.ShowDialog();

            // Quan es tanca la finestra filla, recarreguem les dades per si hi ha hagut canvis
            CarregarEstadistiques();
        }

        /// <summary>
        /// Navegació cap a la gestió de Components.
        /// </summary>
        private void btnComponents_Click(object sender, RoutedEventArgs e)
        {
            ComponentsWindow finestra = new ComponentsWindow();
            this.Close(); // Mateix comportament que a Productes
            finestra.ShowDialog();
            CarregarEstadistiques();
        }
    }
}