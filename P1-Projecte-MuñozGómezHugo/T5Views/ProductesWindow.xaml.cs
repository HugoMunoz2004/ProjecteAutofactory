using P1_T4_DAOOracle;
using P1_T4_Model;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;

namespace T5Views
{
    /// <summary>
    /// Finestra de gestió de Productes. Permet llistar, cercar, paginar i accedir a les operacions CRUD.
    /// També inclou la funcionalitat de generar informes PDF (JasperReports).
    /// </summary>
    public partial class ProductesWindow : Window
    {
        // Cache local per evitar consultes constants a BBDD durant el filtratge
        private List<Producte> _totsElsProductes;
        private List<Producte> _productesFiltrats;

        // Variables per la paginació manual (Client-Side)
        private int _paginaActual = 1;
        private int _elementsPerPagina = 12;
        private int _totalPagines = 1;

        public ProductesWindow()
        {
            InitializeComponent();
            CarregarDadesInicials();
        }

        /// <summary>
        /// Carrega tots els productes des de la BBDD a la memòria local.
        /// </summary>
        private void CarregarDadesInicials()
        {
            try
            {
                OracleSQLFactory.getUWO(uow =>
                {
                    // Obtenim la llista bàsica de productes (sense carregar el BOM profund)
                    _totsElsProductes = uow.Productes.getProductes();
                });

                // Inicialment, la llista filtrada és igual a la total
                _productesFiltrats = _totsElsProductes;
                ActualitzarDataGrid();
            }
            catch (Exception ex)
            {
                MessageBox.Show("Error carregant els productes: " + ex.Message, "Error", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        /// <summary>
        /// Aplica la lògica de paginació sobre la llista filtrada i actualitza la taula.
        /// </summary>
        private void ActualitzarDataGrid()
        {
            if (_productesFiltrats == null) return;

            // 1. Càlcul de pàgines totals (arrodoniment cap amunt)
            _totalPagines = (int)Math.Ceiling((double)_productesFiltrats.Count / _elementsPerPagina);
            if (_totalPagines == 0) _totalPagines = 1;

            // 2. Control de límits de pàgina
            if (_paginaActual < 1) _paginaActual = 1;
            if (_paginaActual > _totalPagines) _paginaActual = _totalPagines;

            // 3. Extracció dels registres de la pàgina actual (Skip/Take)
            var registresPagina = _productesFiltrats
                                    .Skip((_paginaActual - 1) * _elementsPerPagina)
                                    .Take(_elementsPerPagina)
                                    .ToList();

            dgProductes.ItemsSource = registresPagina;

            // 4. Actualització de controls visuals (etiqueta i botons)
            txtPaginacio.Text = $"{_paginaActual} / {_totalPagines}";
            btnAnterior.IsEnabled = _paginaActual > 1;
            btnSeguent.IsEnabled = _paginaActual < _totalPagines;
        }

        // --- FILTRE DE CERCA ---

        /// <summary>
        /// Filtra la llista localment cada vegada que l'usuari escriu.
        /// Cerca per Nom o per Codi.
        /// </summary>
        private void txtCerca_TextChanged(object sender, TextChangedEventArgs e)
        {
            string textCerca = txtCerca.Text.ToLower().Trim();

            if (string.IsNullOrEmpty(textCerca))
            {
                _productesFiltrats = _totsElsProductes;
            }
            else
            {
                _productesFiltrats = _totsElsProductes.Where(p =>
                    (p.Nom != null && p.Nom.ToLower().Contains(textCerca)) ||
                    p.Codi.ToString().Contains(textCerca)
                ).ToList();
            }

            _paginaActual = 1; // Tornem a la primera pàgina quan canviem el filtre
            ActualitzarDataGrid();
        }

        // --- BOTONS DE NAVEGACIÓ I PAGINACIÓ ---
        private void btnAnterior_Click(object sender, RoutedEventArgs e)
        {
            if (_paginaActual > 1) { _paginaActual--; ActualitzarDataGrid(); }
        }

        private void btnSeguent_Click(object sender, RoutedEventArgs e)
        {
            if (_paginaActual < _totalPagines) { _paginaActual++; ActualitzarDataGrid(); }
        }

        private void btnNavComponents_Click(object sender, RoutedEventArgs e)
        {
            ComponentsWindow w = new ComponentsWindow();
            w.Show();
            this.Close();
        }

        private void btnSortir_Click(object sender, RoutedEventArgs e)
        {
            if (MessageBox.Show("Vols tancar la sessió?", "Sortir", MessageBoxButton.YesNo, MessageBoxImage.Question) == MessageBoxResult.Yes)
            {
                LoginWindow login = new LoginWindow();
                login.Show();
                this.Close();
            }
        }

        // --- ACCIONS CRUD ---

        private void btnAfegir_Click(object sender, RoutedEventArgs e)
        {
            ProducteEditorWindow editor = new ProducteEditorWindow();
            editor.ShowDialog();
            CarregarDadesInicials(); // Recarreguem la taula al tornar per veure els canvis
        }

        private void btnModificar_Click(object sender, RoutedEventArgs e)
        {
            if (dgProductes.SelectedItem is Producte selected)
            {
                ProducteEditorWindow editor = new ProducteEditorWindow(selected);
                editor.ShowDialog();
                CarregarDadesInicials(); // Recarreguem la taula al tornar
            }
            else
            {
                MessageBox.Show("Selecciona un producte de la llista per modificar.", "Avís");
            }
        }

        private void btnEliminar_Click(object sender, RoutedEventArgs e)
        {
            if (dgProductes.SelectedItem is Producte selected)
            {
                // Avís important: Eliminar un producte elimina el seu BOM en cascada
                if (MessageBox.Show($"Estàs segur que vols eliminar el producte '{selected.Nom}'?\n\nATENCIÓ: S'eliminarà també la seva llista de materials (BOM).",
                                    "Confirmar Eliminació",
                                    MessageBoxButton.YesNo,
                                    MessageBoxImage.Warning) == MessageBoxResult.Yes)
                {
                    try
                    {
                        OracleSQLFactory.getUWO(uow =>
                        {
                            uow.Productes.deleteProducte(selected.Codi);
                            uow.Commit();
                        });

                        MessageBox.Show("Producte eliminat correctament.", "Informació", MessageBoxButton.OK, MessageBoxImage.Information);
                        CarregarDadesInicials();
                    }
                    catch (Exception ex)
                    {
                        MessageBox.Show("Error al eliminar el producte: " + ex.Message, "Error", MessageBoxButton.OK, MessageBoxImage.Error);
                    }
                }
            }
            else
            {
                MessageBox.Show("Selecciona un producte de la llista per eliminar.", "Avís");
            }
        }

        /// <summary>
        /// Genera l'informe PDF (Fitxa Tècnica) del producte seleccionat utilitzant JasperReports.
        /// </summary>
        private async void btnGenerarBOM_Click(object sender, RoutedEventArgs e)
        {
            // Capturem el botó per deshabilitar-lo i evitar múltiples clics
            Button btn = sender as Button;

            if (dgProductes.SelectedItem is Producte selected)
            {
                // 1. UI Feedback: Bloquegem la interfície
                if (btn != null) btn.IsEnabled = false;
                Mouse.OverrideCursor = Cursors.Wait;

                try
                {
                    // 2. Crida al servei REST (Operació Asíncrona)
                    JasperService servei = new JasperService();
                    await servei.GenerarInformeBOM(selected.Codi);
                }
                catch (Exception ex)
                {
                    MessageBox.Show(ex.Message, "Error JasperReports", MessageBoxButton.OK, MessageBoxImage.Error);
                }
                finally
                {
                    // 3. Restaurar UI: Sempre reactivem els controls
                    if (btn != null) btn.IsEnabled = true;
                    Mouse.OverrideCursor = null;
                }
            }
            else
            {
                MessageBox.Show("Selecciona un producte de la llista per generar el BOM.", "Avís", MessageBoxButton.OK, MessageBoxImage.Warning);
            }
        }
    }
}