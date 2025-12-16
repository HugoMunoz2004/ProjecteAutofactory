using Microsoft.Win32;      // Per OpenFileDialog
using P1_T4_DAOOracle;      // Per accedir a la BBDD
using P1_T4_Model;          // Pels objectes Producte, Component, Item
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel; // Per la llista dinàmica del DataGrid
using System.IO;            // Per MemoryStream (imatges)
using System.Linq;          // Per filtrar llistes (Where, First...)
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input; // Per detectar tecles al ComboBox
using System.Windows.Media.Imaging; // Per BitmapImage

namespace T5Views
{
    public partial class ProducteEditorWindow : Window
    {
        // Objecte principal que estem editant
        private Producte _producte;
        private bool _esEdicio;

        // Llista de TOTS els ingredients possibles (Components + Altres Productes)
        private List<Item> _totsElsIngredients;

        // Col·lecció enllaçada al DataGrid (Ingredients directes)
        private ObservableCollection<LiniaBOMDisplay> _lignesBOM;

        // --- CONSTRUCTORS ---

        public ProducteEditorWindow()
        {
            InitializeComponent();
            _producte = new Producte();
            _esEdicio = false;
            txtTitol.Text = "Nou Producte";
            Inicialitzar();
        }

        public ProducteEditorWindow(Producte p)
        {
            InitializeComponent();
            // Important: Carreguem el producte sencer (amb BOM) des de la BBDD
            CarregarProducteComplet(p.Codi);

            _esEdicio = true;
            txtTitol.Text = "Editar Producte";
            Inicialitzar();
            OmplirDades();
        }

        // --- CÀRREGA DE DADES ---

        private void CarregarProducteComplet(int id)
        {
            try
            {
                OracleSQLFactory.getUWO(uow => _producte = uow.Productes.getProducte(id));
            }
            catch (Exception ex)
            {
                MessageBox.Show("Error carregant detalls: " + ex.Message);
                _producte = new Producte();
            }
        }

        private void Inicialitzar()
        {
            _lignesBOM = new ObservableCollection<LiniaBOMDisplay>();
            dgBOM.ItemsSource = _lignesBOM;

            CarregarIngredientsDisponibles();
            ActualitzarTreeView();
        }

        private void CarregarIngredientsDisponibles()
        {
            try
            {
                OracleSQLFactory.getUWO(uow =>
                {
                    // Carreguem Components i Productes, excloent el producte actual (per evitar bucles)
                    // Assegura't que el DAO 'GetPossiblesIngredients' fa el LEFT JOIN per portar el preu!
                    _totsElsIngredients = uow.Productes.GetPossiblesIngredients(_producte.Codi);
                });
                cboComponents.ItemsSource = _totsElsIngredients;
            }
            catch (Exception ex)
            {
                MessageBox.Show("Error carregant ingredients: " + ex.Message);
            }
        }

        private void OmplirDades()
        {
            txtNom.Text = _producte.Nom;
            txtDescripcio.Text = _producte.Descripcio;
            txtStock.Text = _producte.Stock.ToString();

            if (_producte.Foto != null && _producte.Foto.Length > 0)
                MostrarFoto(_producte.Foto);

            // Passem del Model (Diccionari) a la Vista (ObservableCollection)
            foreach (var item in _producte.ComposicioBOM)
            {
                _lignesBOM.Add(new LiniaBOMDisplay
                {
                    ComponentId = item.Key.Codi,
                    ComponentNom = item.Key.Nom,
                    Quantitat = item.Value,
                    ObjComponent = item.Key,
                    IsSubProducte = (item.Key is Producte)
                });
            }

            ActualitzarTreeView();
            RecalcularCostTotal();
        }

        // --- FILTRE COMBOBOX ---

        private void cboComponents_KeyUp(object sender, KeyEventArgs e)
        {
            if (e.Key == Key.Up || e.Key == Key.Down || e.Key == Key.Enter) return;

            var cmb = (ComboBox)sender;
            string text = cmb.Text.ToLower();

            if (string.IsNullOrEmpty(text))
            {
                cmb.ItemsSource = _totsElsIngredients;
            }
            else
            {
                cmb.ItemsSource = _totsElsIngredients
                    .Where(i => (i.Nom != null && i.Nom.ToLower().Contains(text)) ||
                                i.Codi.ToString().Contains(text))
                    .ToList();
            }
            cmb.IsDropDownOpen = true;
        }

        // --- GESTIÓ BOM (AFEGIR/TREURE) ---

        private void btnAfegirComponentBOM_Click(object sender, RoutedEventArgs e)
        {
            Item seleccio = cboComponents.SelectedItem as Item;

            // Si l'usuari ha escrit el nom exacte però no ha clicat
            if (seleccio == null && !string.IsNullOrEmpty(cboComponents.Text))
            {
                seleccio = _totsElsIngredients.FirstOrDefault(i =>
                    i.Nom.Equals(cboComponents.Text, StringComparison.OrdinalIgnoreCase));
            }

            if (seleccio != null && int.TryParse(txtQuantitatBOM.Text, out int quant) && quant > 0)
            {
                // Comprovem si ja existeix a la llista
                var existent = _lignesBOM.FirstOrDefault(l => l.ComponentId == seleccio.Codi);
                if (existent != null)
                {
                    existent.Quantitat += quant;
                    dgBOM.Items.Refresh();
                }
                else
                {
                    _lignesBOM.Add(new LiniaBOMDisplay
                    {
                        ComponentId = seleccio.Codi,
                        ComponentNom = seleccio.Nom,
                        Quantitat = quant,
                        ObjComponent = seleccio,
                        IsSubProducte = (seleccio is Producte)
                    });
                }

                // Actualitzem visualitzacions i càlculs
                ActualitzarTreeView();
                RecalcularCostTotal();
            }
            else
            {
                MessageBox.Show("Selecciona un ingredient vàlid i una quantitat positiva.");
            }
        }

        private void btnEliminarLiniaBOM_Click(object sender, RoutedEventArgs e)
        {
            if (((Button)sender).DataContext is LiniaBOMDisplay linia)
            {
                _lignesBOM.Remove(linia);
                ActualitzarTreeView();
                RecalcularCostTotal();
            }
        }

        // --- CÀLCUL DE COSTOS RECURSIU ---

        private void RecalcularCostTotal()
        {
            decimal total = 0;
            try
            {
                // Usem UnitOfWork perquè potser hem de consultar preus de fills a la BBDD
                OracleSQLFactory.getUWO(uow =>
                {
                    foreach (var linia in _lignesBOM)
                    {
                        decimal costUnitari = CalcularCostItemRecursiu(uow, linia.ObjComponent);
                        total += costUnitari * linia.Quantitat;
                    }
                });

                if (lblCostTotal != null)
                    lblCostTotal.Text = $"Cost Materials: {total:N2} €";
            }
            catch (Exception ex)
            {
                Console.WriteLine("Error càlcul preu: " + ex.Message);
            }
        }

        private decimal CalcularCostItemRecursiu(UnitOfWork uow, Item item)
        {
            // CAS BASE: És un component -> Retornem el seu preu directe
            if (item is Component c)
            {
                return c.PreuMig;
            }
            // CAS RECURSIU: És un Sub-Producte -> Sumem el cost dels seus ingredients
            else if (item is Producte p)
            {
                decimal costSub = 0;
                // Consultem la composició d'aquest sub-producte a la BBDD
                var ingredients = uow.Productes.GetComposicioProducte(p.Codi);

                foreach (var ing in ingredients)
                {
                    decimal preuFill = CalcularCostItemRecursiu(uow, ing.Key);
                    costSub += preuFill * ing.Value; // Preu * Quantitat
                }
                return costSub;
            }
            return 0;
        }

        // --- TREEVIEW RECURSIU ---

        private void ActualitzarTreeView()
        {
            treeBOM.Items.Clear();
            string nomProd = string.IsNullOrWhiteSpace(txtNom.Text) ? "Producte" : txtNom.Text;

            TreeViewItem arrel = new TreeViewItem
            {
                Header = $"🏭 {nomProd}",
                FontWeight = FontWeights.Bold,
                Foreground = System.Windows.Media.Brushes.DarkBlue,
                IsExpanded = true
            };

            if (_lignesBOM.Count == 0)
            {
                arrel.Items.Add(new TreeViewItem { Header = "(Sense ingredients)", FontStyle = FontStyles.Italic, Foreground = System.Windows.Media.Brushes.Gray });
            }
            else
            {
                try
                {
                    OracleSQLFactory.getUWO(uow =>
                    {
                        foreach (var linia in _lignesBOM)
                        {
                            var nodeFill = CrearNodeItem(linia.ComponentNom, linia.Quantitat, linia.IsSubProducte);

                            // Si és sub-producte, busquem els seus fills (RECURSIÓ)
                            if (linia.IsSubProducte)
                            {
                                AfegirFillsRecursivament(uow, nodeFill, linia.ComponentId);
                            }
                            arrel.Items.Add(nodeFill);
                        }
                    });
                }
                catch (Exception ex) { MessageBox.Show("Error pintant arbre: " + ex.Message); }
            }
            treeBOM.Items.Add(arrel);
        }

        private void AfegirFillsRecursivament(UnitOfWork uow, TreeViewItem nodePare, int idPare)
        {
            var subIngredients = uow.Productes.GetComposicioProducte(idPare);
            foreach (var ing in subIngredients)
            {
                bool esSub = (ing.Key is Producte);
                var nodeFill = CrearNodeItem(ing.Key.Nom, ing.Value, esSub);

                if (esSub)
                {
                    AfegirFillsRecursivament(uow, nodeFill, ing.Key.Codi);
                }
                nodePare.Items.Add(nodeFill);
            }
        }

        private TreeViewItem CrearNodeItem(string nom, int quantitat, bool esSubProducte)
        {
            string icona = esSubProducte ? "📦" : "⚙️";
            var color = esSubProducte ? System.Windows.Media.Brushes.DarkMagenta : System.Windows.Media.Brushes.Black;
            string tipus = esSubProducte ? " [Sub-Producte]" : "";

            return new TreeViewItem
            {
                Header = $"{icona} {nom}{tipus} (x{quantitat})",
                FontWeight = FontWeights.Normal,
                Foreground = color,
                IsExpanded = true
            };
        }

        private void txtNom_TextChanged(object sender, TextChangedEventArgs e) => ActualitzarTreeView();

        // --- GUARDAR ---

        private void btnGuardar_Click(object sender, RoutedEventArgs e)
        {
            lblEstat.Text = "";
            if (string.IsNullOrWhiteSpace(txtNom.Text)) { MessageBox.Show("Nom obligatori"); return; }
            if (!int.TryParse(txtStock.Text, out int stock)) { MessageBox.Show("Stock invàlid"); return; }

            try
            {
                _producte.Nom = txtNom.Text.Trim();
                _producte.Descripcio = txtDescripcio.Text;
                _producte.Stock = stock;

                _producte.ComposicioBOM.Clear();
                foreach (var l in _lignesBOM)
                {
                    // Si l'objecte original és null, creem un dummy amb l'ID
                    Item itemClau = l.ObjComponent ?? new Component { Codi = l.ComponentId };
                    _producte.ComposicioBOM.Add(itemClau, l.Quantitat);
                }

                OracleSQLFactory.getUWO(uow =>
                {
                    if (_esEdicio) uow.Productes.updateProducte(_producte);
                    else uow.Productes.insertProducte(_producte);
                    uow.Commit();
                });

                MessageBox.Show("Guardat correctament!", "Èxit", MessageBoxButton.OK, MessageBoxImage.Information);
                this.Close();
            }
            catch (Exception ex)
            {
                MessageBox.Show("Error guardant: " + ex.Message);
            }
        }

        // --- FOTO I ALTRES ---

        private void btnPujarFoto_Click(object sender, RoutedEventArgs e)
        {
            var dlg = new OpenFileDialog { Filter = "Imatges|*.jpg;*.png" };
            if (dlg.ShowDialog() == true)
            {
                try
                {
                    byte[] b = File.ReadAllBytes(dlg.FileName);
                    if (b.Length > 2097152) { MessageBox.Show("Max 2MB"); return; }
                    _producte.Foto = b;
                    MostrarFoto(b);
                }
                catch { }
            }
        }

        private void btnEsborrarFoto_Click(object sender, RoutedEventArgs e)
        {
            _producte.Foto = null;
            imgPreview.Source = null;
        }

        private void MostrarFoto(byte[] f)
        {
            try
            {
                using (var ms = new MemoryStream(f))
                {
                    var img = new BitmapImage();
                    img.BeginInit(); img.StreamSource = ms; img.CacheOption = BitmapCacheOption.OnLoad; img.EndInit(); img.Freeze();
                    imgPreview.Source = img;
                }
            }
            catch { imgPreview.Source = null; }
        }

        private void btnCancelar_Click(object sender, RoutedEventArgs e)
        {
            this.Close();
        }

        // Classe auxiliar
        public class LiniaBOMDisplay
        {
            public int ComponentId { get; set; }
            public string ComponentNom { get; set; }
            public int Quantitat { get; set; }
            public Item ObjComponent { get; set; }
            public bool IsSubProducte { get; set; }
        }
    }
}