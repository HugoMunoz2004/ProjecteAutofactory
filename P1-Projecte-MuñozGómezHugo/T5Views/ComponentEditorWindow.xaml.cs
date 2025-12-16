using Microsoft.Win32; // Necessari per OpenFileDialog
using P1_T4_DAOOracle;
using P1_T4_Model;
using System;
using System.Collections.Generic;
using System.IO;       // Necessari per MemoryStream i File
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging; // Necessari per BitmapImage

namespace T5Views
{
    public partial class ComponentEditorWindow : Window
    {
        private Component _component;
        private bool _esEdicio;
        private List<Proveidor> _totsElsProveidors;

        public ComponentEditorWindow()
        {
            InitializeComponent();
            _component = new Component();
            _esEdicio = false;
            txtTitol.Text = "Nou Component";

            // Inicialitzem llista buida per evitar errors si falla la càrrega
            _totsElsProveidors = new List<Proveidor>();

            CarregarDadesMestres();
        }

        public ComponentEditorWindow(Component c)
        {
            InitializeComponent();
            _component = c;
            _esEdicio = true;
            txtTitol.Text = "Editar Component";

            // Inicialitzem llista buida
            _totsElsProveidors = new List<Proveidor>();

            CarregarDadesMestres();
            OmplirDades();
        }

        private void CarregarDadesMestres()
        {
            try
            {
                OracleSQLFactory.getUWO(uow =>
                {
                    // 1. Carreguem les Unitats des de la BBDD
                    cboUnitat.ItemsSource = uow.Components.getUnitatsMesura();

                    // 2. Carreguem els Proveïdors (això ja ho tenies)
                    _totsElsProveidors = uow.Proveedors.getProveidors();
                });

                cboFabricant.ItemsSource = _totsElsProveidors;
            }
            catch (Exception ex)
            {
                MostrarErrorGlobal("Error carregant dades mestres: " + ex.Message);
            }
        }

        private void OmplirDades()
        {
            txtNom.Text = _component.Nom;
            txtDescripcio.Text = _component.Descripcio;
            txtPreu.Text = _component.PreuMig.ToString("N2");
            txtStock.Text = _component.Stock.ToString();

            if (_component.UnitatMesura != 0)
                cboUnitat.SelectedValue = _component.UnitatMesura;

            cboFabricant.SelectedValue = _component.CodiFabricant;

            // Carreguem la foto BLOB si n'hi ha
            if (_component.Foto != null && _component.Foto.Length > 0)
            {
                ActualitzarPreview(_component.Foto);
            }
        }

        // --- GESTIÓ DE LA FOTO (BLOB) ---

        private void btnPujarFoto_Click(object sender, RoutedEventArgs e)
        {
            OpenFileDialog dlg = new OpenFileDialog();
            dlg.Filter = "Imatges|*.jpg;*.jpeg;*.png;*.bmp";

            if (dlg.ShowDialog() == true)
            {
                try
                {
                    byte[] bytesFoto = File.ReadAllBytes(dlg.FileName);

                    if (bytesFoto.Length > 2 * 1024 * 1024)
                    {
                        MessageBox.Show("La imatge és massa gran. Màxim 2MB.", "Avís");
                        return;
                    }

                    // 3. L'assignem al component
                    _component.Foto = bytesFoto;

                    // 4. Mostrem la previsualització
                    ActualitzarPreview(bytesFoto);
                }
                catch (Exception ex)
                {
                    MessageBox.Show("Error carregant la imatge: " + ex.Message);
                }
            }
        }

        private void btnEsborrarFoto_Click(object sender, RoutedEventArgs e)
        {
            _component.Foto = null;
            imgPreview.Source = null;
        }

        private void ActualitzarPreview(byte[] foto)
        {
            if (foto == null || foto.Length == 0)
            {
                imgPreview.Source = null;
                return;
            }

            try
            {
                using (var stream = new MemoryStream(foto))
                {
                    var image = new BitmapImage();
                    image.BeginInit();
                    image.StreamSource = stream;
                    image.CacheOption = BitmapCacheOption.OnLoad; // Carrega a memòria immediatament
                    image.EndInit();
                    image.Freeze(); // Necessari per evitar problemes de threads
                    imgPreview.Source = image;
                }
            }
            catch
            {
                imgPreview.Source = null;
            }
        }

        // --- GESTIÓ DE PREUS ---

        private void btnGestioPreus_Click(object sender, RoutedEventArgs e)
        {
            // Només podem gestionar preus si el component ja existeix
            if (!_esEdicio || _component.Codi == 0)
            {
                MessageBox.Show("Primer has de guardar el component per poder assignar-li preus.", "Avís");
                return;
            }

            // Obrim la finestra de gestió
            GestioPreusWindow finestraPreus = new GestioPreusWindow(_component.Codi);
            finestraPreus.ShowDialog();

            // Al tornar, recarreguem el preu mig calculat pel trigger
            RecarregarDadesComponent();
        }

        private void RecarregarDadesComponent()
        {
            try
            {
                OracleSQLFactory.getUWO(uow =>
                {
                    var compActualitzat = uow.Components.getComponent(_component.Codi);
                    if (compActualitzat != null)
                    {
                        _component.PreuMig = compActualitzat.PreuMig;
                        txtPreu.Text = _component.PreuMig.ToString("N2");
                    }
                });
            }
            catch (Exception ex)
            {
                MostrarErrorGlobal("Error actualitzant preu: " + ex.Message);
            }
        }

        // --- LÒGICA DE FILTRATGE DEL COMBOBOX ---
        private void cboFabricant_KeyUp(object sender, KeyEventArgs e)
        {
            if (e.Key == Key.Up || e.Key == Key.Down || e.Key == Key.Enter) return;

            var cmb = (ComboBox)sender;
            string text = cmb.Text;

            if (string.IsNullOrEmpty(text))
            {
                cmb.ItemsSource = _totsElsProveidors;
                return;
            }

            var filtrats = _totsElsProveidors
                           .Where(p => p.RaoSocial != null && p.RaoSocial.ToLower().Contains(text.ToLower()))
                           .ToList();

            cmb.ItemsSource = filtrats;
            cmb.IsDropDownOpen = true;
        }

        // --- VALIDACIONS I GUARDAR ---

        private void ResetValidacions()
        {
            var colorDefecte = Brushes.Gray;
            txtNom.BorderBrush = colorDefecte;
            txtStock.BorderBrush = colorDefecte;
            cboFabricant.BorderBrush = colorDefecte;
            lblEstat.Text = "";
        }

        private void MarcarError(Control control, string missatge)
        {
            control.BorderBrush = Brushes.Red;
            lblEstat.Text = "⚠️ " + missatge;
            control.Focus();
        }

        private void MostrarErrorGlobal(string missatge)
        {
            lblEstat.Text = "❌ " + missatge;
        }

        private void btnGuardar_Click(object sender, RoutedEventArgs e)
        {
            ResetValidacions();

            // 1. Validacions de Camps
            if (string.IsNullOrWhiteSpace(txtNom.Text))
            {
                MarcarError(txtNom, "El nom és obligatori.");
                return;
            }
            if (txtNom.Text.Length > 100)
            {
                MarcarError(txtNom, "El nom és massa llarg.");
                return;
            }

            if (!int.TryParse(txtStock.Text, out int stock) || stock < 0)
            {
                MarcarError(txtStock, "L'estoc ha de ser un enter vàlid i positiu.");
                return;
            }

            if (cboFabricant.SelectedValue == null)
            {
                MarcarError(cboFabricant, "Has de seleccionar un proveïdor vàlid de la llista.");
                return;
            }

            if (cboUnitat.SelectedValue == null)
            {
                MarcarError(cboUnitat, "Has de seleccionar una unitat de mesura.");
                return;
            }

            // 2. Validació de Duplicats (BBDD) i Guardar
            try
            {
                bool nomDuplicat = false;

                // Comprovem duplicats
                OracleSQLFactory.getUWO(uow =>
                {
                    if (uow.Components.ExisteixNomComponent(txtNom.Text.Trim(), _component.Codi))
                    {
                        nomDuplicat = true;
                    }
                });

                if (nomDuplicat)
                {
                    MarcarError(txtNom, $"Ja existeix un component amb el nom '{txtNom.Text}'.");
                    return;
                }

                // 3. Assignació de dades al model
                _component.Nom = txtNom.Text.Trim();
                _component.Descripcio = txtDescripcio.Text;
                _component.Stock = stock;

                // --- CORRECCIÓ DE L'ERROR "Specified cast is not valid" ---
                // Fem servir Convert.ToInt32 perquè el SelectedValue pot venir com a decimal/long des d'Oracle
                _component.CodiFabricant = Convert.ToInt32(cboFabricant.SelectedValue);
                _component.UnitatMesura = Convert.ToInt32(cboUnitat.SelectedValue);
                // -----------------------------------------------------------

                // 4. Guardar a la BBDD
                OracleSQLFactory.getUWO(uow =>
                {
                    if (_esEdicio)
                        uow.Components.updateComponent(_component);
                    else
                        uow.Components.insertComponent(_component);

                    uow.Commit();
                });

                MessageBox.Show("Guardat correctament!", "Èxit", MessageBoxButton.OK, MessageBoxImage.Information);
                this.Close();
            }
            catch (Exception ex)
            {
                MostrarErrorGlobal("Error del sistema: " + ex.Message);
            }
        }
    }
}