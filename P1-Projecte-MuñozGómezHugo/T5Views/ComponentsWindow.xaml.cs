using P1_T4_DAOOracle;
using P1_T4_Model;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Controls;

namespace T5Views
{
    /// <summary>
    /// Finestra de gestió de Components. Permet llistar, cercar, paginar i accedir a les operacions CRUD.
    /// </summary>
    public partial class ComponentsWindow : Window
    {
        // Cache local per evitar consultes constants a BBDD durant el filtratge
        private List<Component> _totsElsComponents;
        private List<Component> _componentsFiltrats;

        // Variables per la paginació manual
        private int _paginaActual = 1;
        private int _elementsPerPagina = 12;
        private int _totalPagines = 1;

        public ComponentsWindow()
        {
            InitializeComponent();
            CarregarDadesInicials();
        }

        /// <summary>
        /// Carrega tots els components des de la BBDD a la memòria local.
        /// </summary>
        private void CarregarDadesInicials()
        {
            try
            {
                OracleSQLFactory.getUWO(uow =>
                {
                    _totsElsComponents = uow.Components.getComponents();
                });

                // Inicialment, els filtrats són tots
                _componentsFiltrats = _totsElsComponents;
                ActualitzarDataGrid();
            }
            catch (Exception ex)
            {
                MessageBox.Show("Error carregant dades: " + ex.Message);
            }
        }

        /// <summary>
        /// Aplica la lògica de paginació sobre la llista filtrada i actualitza la taula.
        /// </summary>
        private void ActualitzarDataGrid()
        {
            if (_componentsFiltrats == null) return;

            // 1. Càlcul de pàgines totals
            _totalPagines = (int)Math.Ceiling((double)_componentsFiltrats.Count / _elementsPerPagina);
            if (_totalPagines == 0) _totalPagines = 1;

            // 2. Control de límits de pàgina
            if (_paginaActual < 1) _paginaActual = 1;
            if (_paginaActual > _totalPagines) _paginaActual = _totalPagines;

            // 3. Extracció dels registres de la pàgina actual (Skip/Take)
            var registresPagina = _componentsFiltrats
                                  .Skip((_paginaActual - 1) * _elementsPerPagina)
                                  .Take(_elementsPerPagina)
                                  .ToList();

            // 4. Actualització de la UI
            dgComponents.ItemsSource = registresPagina;
            txtPaginacio.Text = $"{_paginaActual} / {_totalPagines}";

            // Habilitar/Deshabilitar botons segons la pàgina
            btnAnterior.IsEnabled = _paginaActual > 1;
            btnSeguent.IsEnabled = _paginaActual < _totalPagines;
        }

        /// <summary>
        /// Filtra la llista localment cada vegada que l'usuari escriu.
        /// </summary>
        private void txtCerca_TextChanged(object sender, TextChangedEventArgs e)
        {
            string textCerca = txtCerca.Text.ToLower().Trim();

            if (string.IsNullOrEmpty(textCerca))
            {
                _componentsFiltrats = _totsElsComponents;
            }
            else
            {
                // Cerca per Nom o Codi (ID)
                _componentsFiltrats = _totsElsComponents.Where(c =>
                    c.Nom.ToLower().Contains(textCerca) ||
                    c.Codi.ToString().Contains(textCerca)
                ).ToList();
            }

            // Reiniciem a la pàgina 1 quan canviem el filtre
            _paginaActual = 1;
            ActualitzarDataGrid();
        }

        // --- NAVEGACIÓ I PAGINACIÓ ---
        private void btnAnterior_Click(object sender, RoutedEventArgs e) { if (_paginaActual > 1) { _paginaActual--; ActualitzarDataGrid(); } }
        private void btnSeguent_Click(object sender, RoutedEventArgs e) { if (_paginaActual < _totalPagines) { _paginaActual++; ActualitzarDataGrid(); } }

        private void btnNavProductes_Click(object sender, RoutedEventArgs e)
        {
            ProductesWindow w = new ProductesWindow();
            w.Show();
            this.Close();
        }

        private void btnSortir_Click(object sender, RoutedEventArgs e)
        {
            if (MessageBox.Show("Vols tancar la sessió?", "Sortir", MessageBoxButton.YesNo) == MessageBoxResult.Yes)
            {
                LoginWindow login = new LoginWindow();
                login.Show();
                this.Close();
            }
        }

        // --- OPERACIONS CRUD ---

        /// <summary>
        /// Obre l'editor en mode CREACIÓ.
        /// </summary>
        private void btnAfegir_Click(object sender, RoutedEventArgs e)
        {
            ComponentEditorWindow editor = new ComponentEditorWindow();
            editor.ShowDialog(); // Espera que es tanqui
            CarregarDadesInicials(); // Recarrega la llista per veure el nou element
        }

        /// <summary>
        /// Obre l'editor en mode MODIFICACIÓ amb l'ítem seleccionat.
        /// </summary>
        private void btnModificar_Click(object sender, RoutedEventArgs e)
        {
            if (dgComponents.SelectedItem is Component selected)
            {
                ComponentEditorWindow editor = new ComponentEditorWindow(selected);
                editor.ShowDialog();
                CarregarDadesInicials();
            }
            else MessageBox.Show("Selecciona un component per modificar.");
        }

        /// <summary>
        /// Elimina un component. Inclou validacions d'integritat referencial (si s'usa en productes).
        /// </summary>
        private void btnEliminar_Click(object sender, RoutedEventArgs e)
        {
            if (dgComponents.SelectedItem is Component selected)
            {
                try
                {
                    // 1. Validació: Està en ús?
                    List<string> productesAfectats = new List<string>();
                    OracleSQLFactory.getUWO(uow =>
                    {
                        productesAfectats = uow.Components.GetNomsProductesQueUtilitzen(selected.Codi);
                    });

                    if (productesAfectats.Count > 0)
                    {
                        // Formatem la llista per mostrar-la al missatge d'error
                        string llistaNoms = string.Join("\n   • ", productesAfectats.Take(5));
                        if (productesAfectats.Count > 5)
                            llistaNoms += $"\n   ... i {productesAfectats.Count - 5} més.";

                        MessageBox.Show($"No pots eliminar el component '{selected.Nom}' perquè actualment forma part de la composició dels següents productes:\n\n" +
                                        $"   • {llistaNoms}\n\n" +
                                        "Per eliminar aquest component, primer has de treure'l de la recepta d'aquests productes.",
                                        "Operació Bloquejada",
                                        MessageBoxButton.OK,
                                        MessageBoxImage.Warning);
                        return;
                    }

                    // 2. Confirmació i Eliminació
                    if (MessageBox.Show($"Estàs segur que vols eliminar '{selected.Nom}'?",
                                        "Confirmar Eliminació",
                                        MessageBoxButton.YesNo,
                                        MessageBoxImage.Question) == MessageBoxResult.Yes)
                    {
                        OracleSQLFactory.getUWO(uow =>
                        {
                            uow.Components.deleteComponent(selected.Codi);
                            uow.Commit();
                        });

                        MessageBox.Show("Component eliminat correctament.", "Informació", MessageBoxButton.OK, MessageBoxImage.Information);
                        CarregarDadesInicials();
                    }
                }
                catch (Exception ex)
                {
                    MessageBox.Show("Error inesperat a l'intentar eliminar: " + ex.Message, "Error", MessageBoxButton.OK, MessageBoxImage.Error);
                }
            }
            else
            {
                MessageBox.Show("Selecciona un component de la llista per eliminar.", "Avís", MessageBoxButton.OK, MessageBoxImage.Information);
            }
        }
    }
}