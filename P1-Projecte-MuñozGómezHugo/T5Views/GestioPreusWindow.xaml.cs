using P1_T4_DAOOracle;
using P1_T4_Model;
using System;
using System.Data;
using System.Windows;
using System.Windows.Controls;

namespace T5Views
{
    /// <summary>
    /// Finestra de diàleg per gestionar els preus que ofereixen els diferents proveïdors
    /// per a un component específic. Permet afegir nous preus i eliminar-ne d'existents.
    /// </summary>
    public partial class GestioPreusWindow : Window
    {
        // Emmagatzemem l'ID del component que estem editant (Context)
        private int _idComponent;

        /// <summary>
        /// Constructor. Rep l'ID del component per saber a qui assignar els preus.
        /// </summary>
        /// <param name="idComponent">Codi del component seleccionat a la finestra anterior.</param>
        public GestioPreusWindow(int idComponent)
        {
            InitializeComponent();
            _idComponent = idComponent;

            CarregarDades();
        }

        /// <summary>
        /// Carrega les dades necessàries:
        /// 1. Llista de proveïdors per al desplegable (ComboBox).
        /// 2. Llista de preus actuals per al DataGrid.
        /// </summary>
        private void CarregarDades()
        {
            try
            {
                OracleSQLFactory.getUWO(uow =>
                {
                    // 1. Omplim el ComboBox amb tots els proveïdors disponibles
                    cboProveidors.ItemsSource = uow.Proveedors.getProveidors();

                    // 2. Omplim el DataGrid amb els preus ja assignats.
                    // Nota: Fem servir un DataTable (.DefaultView) perquè el DAO retorna dades crues.
                    dgPreus.ItemsSource = uow.Components.getPreusProveidors(_idComponent).DefaultView;
                });
            }
            catch (Exception ex)
            {
                MessageBox.Show("Error carregant dades: " + ex.Message);
            }
        }

        /// <summary>
        /// Afegeix un nou preu a la base de dades (INSERT a PROV_COMP).
        /// </summary>
        private void btnAfegir_Click(object sender, RoutedEventArgs e)
        {
            // --- 1. Validacions d'Entrada ---
            if (cboProveidors.SelectedValue == null)
            {
                MessageBox.Show("Selecciona un proveïdor.", "Avís");
                return;
            }

            // Validem que sigui un número i positiu
            if (!decimal.TryParse(txtPreuInput.Text, out decimal preu) || preu <= 0)
            {
                MessageBox.Show("Introdueix un preu vàlid superior a 0.", "Avís");
                return;
            }

            int idProveidor = (int)cboProveidors.SelectedValue;

            // --- 2. Persistència a BBDD ---
            try
            {
                OracleSQLFactory.getUWO(uow =>
                {
                    uow.Components.InsertPreuProveidor(_idComponent, idProveidor, preu);
                    uow.Commit(); // Confirmem la transacció
                });

                // Neteja del formulari i recàrrega del grid
                txtPreuInput.Clear();
                cboProveidors.SelectedIndex = -1;
                CarregarDades();
            }
            catch (Exception ex)
            {
                // Gestió específica de l'error de clau primària duplicada (ORA-00001)
                // Això passa si intentem afegir el mateix proveïdor dues vegades al mateix component.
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

        /// <summary>
        /// Elimina un preu assignat (DELETE a PROV_COMP).
        /// S'activa des del botó "Paperera" de dins del DataGrid.
        /// </summary>
        private void btnEliminarFila_Click(object sender, RoutedEventArgs e)
        {
            // Obtenim la fila de dades (DataRowView) que correspon al botó clicat
            var fila = ((Button)sender).DataContext as DataRowView;

            if (fila != null)
            {
                // Recuperem les claus (IDs) de la fila seleccionada.
                // IMPORTANT: Els noms de les columnes han de coincidir amb la SELECT del DAO.
                // Oracle sol retornar els noms en MAJÚSCULES quan es fa servir DataTable.
                int idProveidor = Convert.ToInt32(fila["PC_PV_CODI"]);
                string nomProv = fila["PV_RAO_SOCIAL"].ToString();

                // Confirmació abans d'esborrar
                if (MessageBox.Show($"Vols eliminar el preu del proveïdor '{nomProv}'?", "Confirmar", MessageBoxButton.YesNo) == MessageBoxResult.Yes)
                {
                    try
                    {
                        OracleSQLFactory.getUWO(uow =>
                        {
                            uow.Components.DeletePreuProveidor(_idComponent, idProveidor);
                            uow.Commit();
                        });

                        // Recarreguem per veure que ha desaparegut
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