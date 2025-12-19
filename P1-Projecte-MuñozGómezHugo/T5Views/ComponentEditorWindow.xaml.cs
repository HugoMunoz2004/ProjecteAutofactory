using Microsoft.Win32;
using P1_T4_DAOOracle;
using P1_T4_Model;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace T5Views
{
    /// <summary>
    /// Finestra de formulari per crear o editar Components.
    /// Gestiona dades bàsiques, imatges (BLOB) i relacions amb proveïdors.
    /// </summary>
    public partial class ComponentEditorWindow : Window
    {
        private Component _component;
        private bool _esEdicio;
        private List<Proveidor> _totsElsProveidors;

        /// <summary>
        /// Constructor per a CREAR un nou component.
        /// </summary>
        public ComponentEditorWindow()
        {
            InitializeComponent();
            _component = new Component();
            _esEdicio = false;
            txtTitol.Text = "Nou Component";

            _totsElsProveidors = new List<Proveidor>();
            CarregarDadesMestres();
        }

        /// <summary>
        /// Constructor per a EDITAR un component existent.
        /// </summary>
        public ComponentEditorWindow(Component c)
        {
            InitializeComponent();
            _component = c;
            _esEdicio = true;
            txtTitol.Text = "Editar Component";

            _totsElsProveidors = new List<Proveidor>();
            CarregarDadesMestres();
            OmplirDades();
        }

        /// <summary>
        /// Carrega les dades necessàries per als ComboBox (Unitats i Proveïdors).
        /// </summary>
        private void CarregarDadesMestres()
        {
            try
            {
                OracleSQLFactory.getUWO(uow =>
                {
                    cboUnitat.ItemsSource = uow.Components.getUnitatsMesura();
                    _totsElsProveidors = uow.Proveedors.getProveidors();
                });

                cboFabricant.ItemsSource = _totsElsProveidors;
            }
            catch (Exception ex)
            {
                MostrarErrorGlobal("Error carregant dades mestres: " + ex.Message);
            }
        }

        /// <summary>
        /// Omple el formulari amb les dades de l'objecte que estem editant.
        /// </summary>
        private void OmplirDades()
        {
            txtNom.Text = _component.Nom;
            txtDescripcio.Text = _component.Descripcio;
            txtPreu.Text = _component.PreuMig.ToString("N2");
            txtStock.Text = _component.Stock.ToString();

            if (_component.UnitatMesura != 0)
                cboUnitat.SelectedValue = _component.UnitatMesura;

            cboFabricant.SelectedValue = _component.CodiFabricant;

            // Si té foto, la mostrem
            if (_component.Foto != null && _component.Foto.Length > 0)
            {
                ActualitzarPreview(_component.Foto);
            }
        }

        // --- GESTIÓ DE LA FOTO (BLOB) ---

        /// <summary>
        /// Obre un selector de fitxers per carregar una imatge des del disc.
        /// </summary>
        private void btnPujarFoto_Click(object sender, RoutedEventArgs e)
        {
            OpenFileDialog dlg = new OpenFileDialog();
            dlg.Filter = "Imatges|*.jpg;*.jpeg;*.png;*.bmp";

            if (dlg.ShowDialog() == true)
            {
                try
                {
                    byte[] bytesFoto = File.ReadAllBytes(dlg.FileName);

                    // Validació de mida (Ex: Max 2MB per evitar bloquejos de BBDD)
                    if (bytesFoto.Length > 2 * 1024 * 1024)
                    {
                        MessageBox.Show("La imatge és massa gran. Màxim 2MB.", "Avís");
                        return;
                    }

                    _component.Foto = bytesFoto;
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

        /// <summary>
        /// Genera un BitmapImage a partir dels bytes per mostrar-lo en la UI.
        /// </summary>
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
                    image.CacheOption = BitmapCacheOption.OnLoad; // Important per alliberar el stream
                    image.EndInit();
                    image.Freeze(); // Millora el rendiment
                    imgPreview.Source = image;
                }
            }
            catch
            {
                imgPreview.Source = null;
            }
        }

        // --- GESTIÓ DE PREUS (Finestra filla) ---
        private void btnGestioPreus_Click(object sender, RoutedEventArgs e)
        {
            if (!_esEdicio || _component.Codi == 0)
            {
                MessageBox.Show("Primer has de guardar el component per poder assignar-li preus.", "Avís");
                return;
            }

            GestioPreusWindow finestraPreus = new GestioPreusWindow(_component.Codi);
            finestraPreus.ShowDialog();

            // Recarreguem per si el trigger de BBDD ha actualitzat el preu mig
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

        // --- LÒGICA DE FILTRATGE DEL COMBOBOX (Autocomplete) ---
        private void cboFabricant_KeyUp(object sender, KeyEventArgs e)
        {
            // Ignorem tecles de navegació
            if (e.Key == Key.Up || e.Key == Key.Down || e.Key == Key.Enter) return;

            var cmb = (ComboBox)sender;
            string text = cmb.Text;

            if (string.IsNullOrEmpty(text))
            {
                cmb.ItemsSource = _totsElsProveidors;
                return;
            }

            // Filtrem la llista original per nom
            var filtrats = _totsElsProveidors
                           .Where(p => p.RaoSocial != null && p.RaoSocial.ToLower().Contains(text.ToLower()))
                           .ToList();

            cmb.ItemsSource = filtrats;
            cmb.IsDropDownOpen = true; // Despleguem automàticament per mostrar resultats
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

            // 1. Validacions Bàsiques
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

            // 2. Validació de Duplicats (Requereix BBDD)
            try
            {
                bool nomDuplicat = false;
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

                // 3. Assignació al Model
                _component.Nom = txtNom.Text.Trim();
                _component.Descripcio = txtDescripcio.Text;
                _component.Stock = stock;
                // Important: Convertim el SelectedValue que ve com a object a Int32
                _component.CodiFabricant = Convert.ToInt32(cboFabricant.SelectedValue);
                _component.UnitatMesura = Convert.ToInt32(cboUnitat.SelectedValue);

                // 4. Guardar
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