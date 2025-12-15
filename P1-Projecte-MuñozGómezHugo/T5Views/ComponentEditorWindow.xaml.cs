using P1_T4_DAOOracle;
using P1_T4_Model;
using System;
using System.Windows;

namespace T5Views
{
    public partial class ComponentEditorWindow : Window
    {
        private Component _component;
        private bool _esEdicio;

        public ComponentEditorWindow()
        {
            InitializeComponent();
            _component = new Component();
            _esEdicio = false;
            txtTitol.Text = "Nou Component";
            CarregarCombos();
        }

        public ComponentEditorWindow(Component c)
        {
            InitializeComponent();
            _component = c;
            _esEdicio = true;
            txtTitol.Text = "Editar Component";
            CarregarCombos();
            OmplirDades();
        }

        private void CarregarCombos()
        {
            cboUnitat.ItemsSource = Enum.GetValues(typeof(UnitatMesura));
        }

        private void OmplirDades()
        {
            txtNom.Text = _component.Nom;
            txtPreu.Text = _component.PreuMig.ToString();
            txtStock.Text = _component.Stock.ToString();
            txtFabricant.Text = _component.CodiFabricant.ToString();
            txtFoto.Text = _component.UrlFoto;
            cboUnitat.SelectedItem = _component.UnitatMesura;
        }

        private void btnGuardar_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                // 1. Validar dades
                if (string.IsNullOrWhiteSpace(txtNom.Text)) throw new Exception("El nom és obligatori.");

                _component.Nom = txtNom.Text;
                _component.PreuMig = decimal.TryParse(txtPreu.Text, out decimal p) ? p : 0;
                _component.Stock = int.TryParse(txtStock.Text, out int s) ? s : 0;
                _component.CodiFabricant = int.TryParse(txtFabricant.Text, out int f) ? f : 0;
                _component.UrlFoto = txtFoto.Text;

                if (cboUnitat.SelectedItem != null)
                    _component.UnitatMesura = (UnitatMesura)cboUnitat.SelectedItem;

                // 2. Guardar a la BBDD
                OracleSQLFactory.getUWO(uow =>
                {
                    if (_esEdicio)
                    {
                        // Modificar
                        uow.Components.updateComponent(_component);
                    }
                    else
                    {
                        uow.Components.insertComponent(_component);
                    }
                    uow.Commit();
                });
                MessageBox.Show("Guardat correctament!", "Èxit", MessageBoxButton.OK, MessageBoxImage.Information);
                this.Close();
            }
            catch (Exception ex)
            {
                MessageBox.Show("Error al guardar: " + ex.Message, "Error", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }
    }
}