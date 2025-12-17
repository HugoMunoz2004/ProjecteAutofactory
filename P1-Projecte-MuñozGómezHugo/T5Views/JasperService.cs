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
    public class JasperService
    {
        // CONFIGURACIÓ (Canvia la IP per la del teu servidor Jasper)
        private const string BaseUrl = "http://10.2.41.246:8080/jasperserver";
        private const string User = "jasperadmin";
        private const string Pass = "jasperadmin";

        // Ruta de l'informe al servidor
        private const string ReportPath = "/reports/Projecte/FitxaTecnicaBOM";

        public async Task GenerarInformeBOM(int idProducte)
        {
            try
            {
                var handler = new HttpClientHandler();
                using (var client = new HttpClient(handler))
                {
                    var authValue = System.Text.Encoding.ASCII.GetBytes($"{User}:{Pass}");
                    client.DefaultRequestHeaders.Authorization =
                        new AuthenticationHeaderValue("Basic", Convert.ToBase64String(authValue));

                    // Construcció URL
                    string url = $"{BaseUrl}/rest_v2/reports{ReportPath}.pdf?p_id_producte={idProducte}";

                    var response = await client.GetAsync(url);

                    if (response.IsSuccessStatusCode)
                    {
                        var bytes = await response.Content.ReadAsByteArrayAsync();

                        string nomFitxer = $"BOM_{idProducte}_{DateTime.Now:yyyyMMdd_HHmmss}.pdf";
                        string ruta = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Desktop), nomFitxer);

                        File.WriteAllBytes(ruta, bytes);
                        Process.Start(new ProcessStartInfo(ruta) { UseShellExecute = true });
                    }
                    else
                    {
                        throw new Exception($"Error Jasper ({response.StatusCode}): {await response.Content.ReadAsStringAsync()}");
                    }
                }
            }
            catch (Exception ex)
            {
                throw new Exception("Error generant PDF: " + ex.Message);
            }
        }
    }
}
