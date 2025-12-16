using P1_T4_DAOOracle;
using P1_T4_Model;
using System;
using System.Data; 
using System.Windows;
using System.Windows.Controls;

namespace T5Views
{
    public partial class GestioPreusWindow : Window
    {
        private int _idComponent;
        public GestioPreusWindow(int idComponent)
        {
            InitializeComponent();
            _idComponent = idComponent;

            CarregarDades();
        }

        private void CarregarDades()
        {
            try
            {
                OracleSQLFactory.getUWO(uow =>
                {
                    cboProveidors.ItemsSource = uow.Proveedors.getProveidors();
                    dgPreus.ItemsSource = uow.Components.getPreusProveidors(_idComponent).DefaultView;
                });
            }
            catch (Exception ex)
            {
                MessageBox.Show("Error carregant dades: " + ex.Message);
            }
        }

        private void btnAfegir_Click(object sender, RoutedEventArgs e)
        {
            if (cboProveidors.SelectedValue == null)
            {
                MessageBox.Show("Selecciona un proveïdor.", "Avís");
                return;
            }

            if (!decimal.TryParse(txtPreuInput.Text, out decimal preu) || preu <= 0)
            {
                MessageBox.Show("Introdueix un preu vàlid superior a 0.", "Avís");
                return;
            }

            int idProveidor = (int)cboProveidors.SelectedValue;

            try
            {
                OracleSQLFactory.getUWO(uow =>
                {
                    uow.Components.InsertPreuProveidor(_idComponent, idProveidor, preu);
                    uow.Commit();
                });
                txtPreuInput.Clear();
                cboProveidors.SelectedIndex = -1;
                CarregarDades();
            }
            catch (Exception ex)
            {
                if (ex.Message.Contains("ORA-00001"))
                {
                    MessageBox.Show("Aquest proveïdor ja té un preu assignat per a aquest component.\nEsborra'l primer si el vols canviar.", "Duplicat");
                }
                else
                {
                    MessageBox.Show("Error al guardar: " + ex.Message);
                }
            }
        }

        private void btnEliminarFila_Click(object sender, RoutedEventArgs e)
        {
            var fila = ((Button)sender).DataContext as DataRowView;

            if (fila != null)
            {
                // CANVI: Keys en majúscules ("PC_PV_CODI" i "PV_RAO_SOCIAL")
                // Segons el teu esquema: PC_PV_CODI és la FK del proveïdor a la taula PROV_COMP
                int idProveidor = Convert.ToInt32(fila["PC_PV_CODI"]);
                string nomProv = fila["PV_RAO_SOCIAL"].ToString();

                if (MessageBox.Show($"Vols eliminar el preu del proveïdor '{nomProv}'?", "Confirmar", MessageBoxButton.YesNo) == MessageBoxResult.Yes)
                {
                    try
                    {
                        OracleSQLFactory.getUWO(uow =>
                        {
                            uow.Components.DeletePreuProveidor(_idComponent, idProveidor);
                            uow.Commit();
                        });

                        CarregarDades();
                    }
                    catch (Exception ex)
                    {
                        MessageBox.Show("Error eliminant: " + ex.Message);
                    }
                }
            }
        }
        private void btnTancar_Click(object sender, RoutedEventArgs e)
        {
            this.Close();
        }
    }
}