using System;
using System.Globalization;
using System.IO;
using System.Windows.Data;
using System.Windows.Media.Imaging;

namespace T5Views
{
    /// <summary>
    /// Convertidor de valors per a WPF. Transforma un array de bytes (byte[]) en una imatge (BitmapImage).
    /// S'utilitza en els Bindings de XAML per mostrar imatges emmagatzemades a la BBDD.
    /// </summary>
    public class ByteArrayToImageConverter : IValueConverter
    {
        /// <summary>
        /// Converteix el valor d'origen (byte[]) en el destí (ImageSource/BitmapImage).
        /// </summary>
        /// <param name="value">L'array de bytes que representa la imatge.</param>
        /// <returns>Un objecte BitmapImage llest per mostrar o null si falla.</returns>
        public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
        {
            // Validem que el valor sigui efectivament un array de bytes i que no estigui buit
            if (value is byte[] byteArray && byteArray.Length > 0)
            {
                try
                {
                    // Creem un stream en memòria a partir dels bytes
                    using (var stream = new MemoryStream(byteArray))
                    {
                        var image = new BitmapImage();

                        // Iniciem la inicialització per configurar les propietats abans de carregar
                        image.BeginInit();

                        // OnLoad és crucial: força la càrrega immediata de la imatge a memòria.
                        // Si no es posa, podria intentar llegir l'stream després que s'hagi tancat (Dispose).
                        image.CacheOption = BitmapCacheOption.OnLoad;

                        // Assignem la font de dades
                        image.StreamSource = stream;

                        // Finalitzem la inicialització
                        image.EndInit();

                        // Freeze fa que la imatge sigui immutable i es pugui compartir entre fils (threads).
                        // Vital per al rendiment i estabilitat en WPF.
                        image.Freeze();

                        return image;
                    }
                }
                catch
                {
                    // Si la imatge està corrupta o no és un format vàlid, retornem null (no es mostrarà res)
                    return null;
                }
            }
            return null;
        }

        /// <summary>
        /// Operació inversa (d'Imatge a Bytes). No necessària per a visualització (OneWay binding).
        /// </summary>
        public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
        {
            throw new NotImplementedException();
        }
    }
}