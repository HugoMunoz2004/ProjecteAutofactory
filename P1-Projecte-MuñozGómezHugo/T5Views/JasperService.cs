using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Net.Http.Headers;
using System.Net.Http;
using System.Text;
using System.Threading.Tasks;
using System.IO;

namespace T5Views
{
    /// <summary>
    /// Servei per gestionar la comunicació amb el servidor d'informes JasperReports.
    /// Permet descarregar informes en format PDF.
    /// </summary>
    public class JasperService
    {
        // --- CONSTANTS DE CONFIGURACIÓ ---
        // IP i port del servidor Jasper
        private const string BaseUrl = "http://10.2.41.246:8080/jasperserver";
        // Credencials per defecte (Basic Auth)
        private const string User = "jasperadmin";
        private const string Pass = "jasperadmin";

        // Ruta relativa on es troba l'informe dins del repositori del servidor
        private const string ReportPath = "/reports/Projecte/FitxaTecnicaBOM";

        /// <summary>
        /// Genera el BOM (Bill of Materials) per a un producte específic, el descarrega i l'obre.
        /// </summary>
        /// <param name="idProducte">L'identificador del producte per filtrar l'informe.</param>
        public async Task GenerarInformeBOM(int idProducte)
        {
            try
            {
                // Handler per gestionar la connexió HTTP (cookies, proxy, etc.)
                var handler = new HttpClientHandler();

                // Instanciem el client HTTP per fer la petició
                using (var client = new HttpClient(handler))
                {
                    // 1. AUTENTICACIÓ
                    // Jasper fa servir Basic Auth. Cal codificar "usuari:contrasenya" en Base64.
                    var authValue = System.Text.Encoding.ASCII.GetBytes($"{User}:{Pass}");
                    client.DefaultRequestHeaders.Authorization =
                        new AuthenticationHeaderValue("Basic", Convert.ToBase64String(authValue));

                    // 2. CONSTRUCCIÓ DE LA URL
                    // Apuntem al servei REST_v2 i passem el paràmetre del producte a la query string.
                    string url = $"{BaseUrl}/rest_v2/reports{ReportPath}.pdf?p_id_producte={idProducte}";

                    // 3. EXECUCIÓ DE LA PETICIÓ (GET)
                    // await allibera el fil de la interfície mentre espera la resposta del servidor.
                    var response = await client.GetAsync(url);

                    if (response.IsSuccessStatusCode)
                    {
                        // 4. LECTURA I GUARDAT
                        // Si tot va bé (Codi 200), llegim els bytes del PDF.
                        var bytes = await response.Content.ReadAsByteArrayAsync();

                        // Generem un nom únic amb data i hora per no sobreescriure fitxers anteriors.
                        string nomFitxer = $"BOM_{idProducte}_{DateTime.Now:yyyyMMdd_HHmmss}.pdf";

                        // Ruta de destinació: L'escriptori de l'usuari actual.
                        string ruta = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Desktop), nomFitxer);

                        // Escrivim el fitxer al disc dur.
                        File.WriteAllBytes(ruta, bytes);

                        // 5. OBERTURA AUTOMÀTICA
                        // Llancem un procés per obrir el PDF amb el visor predeterminat del sistema (Acrobat, Edge, etc.)
                        Process.Start(new ProcessStartInfo(ruta) { UseShellExecute = true });
                    }
                    else
                    {
                        // Si falla (404, 500, 401...), llegim el missatge d'error del servidor per saber què ha passat.
                        throw new Exception($"Error Jasper ({response.StatusCode}): {await response.Content.ReadAsStringAsync()}");
                    }
                }
            }
            catch (Exception ex)
            {
                // Capturem qualsevol error (de xarxa o del servidor) i el rellancem amb un missatge clar.
                throw new Exception("Error generant PDF: " + ex.Message);
            }
        }
    }
}