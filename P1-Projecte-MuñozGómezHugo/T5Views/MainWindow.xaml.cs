using P1_T4_DAOOracle;
using P1_T4_Model;
using System;
using System.Linq;
using System.Windows;

namespace T5Views
{
    public partial class MainWindow : Window
    {
        private string _loginActual;

        public MainWindow(string nomComplet, string login)
        {
            InitializeComponent();
            _loginActual = login;

            txtBenvingudaUsuari.Text = $"Usuari connectat: {nomComplet}";
            txtLastLogin.Text = "Cercant historial d'accessos...";

            CarregarEstadistiques();
        }

        private void CarregarEstadistiques()
        {
            try
            {
                OracleSQLFactory.getUWO(uow =>
                {
                    var productes = uow.Productes.getProductes();
                    txtCountProductes.Text = productes.Count.ToString();

                    var components = uow.Components.getComponents();
                    txtCountComponents.Text = components.Count.ToString();

                    if (components.Count > 0)
                    {
                        var ultim = components.Last();
                        txtLastComponent.Text = ultim.Nom;
                    }
                    else
                    {
                        txtLastComponent.Text = "Cap";
                    }

                    // C. HISTORIAL DE LOGINS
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

        private void btnProductes_Click(object sender, RoutedEventArgs e)
        {
            ProductesWindow finestra = new ProductesWindow();
            this.Close();
            finestra.ShowDialog();
            CarregarEstadistiques();
        }

        private void btnComponents_Click(object sender, RoutedEventArgs e)
        {
            ComponentsWindow finestra = new ComponentsWindow();
            this.Close();
            finestra.ShowDialog();
            CarregarEstadistiques();
        }
    }
}