using DataFusionArena.Models;
using Newtonsoft.Json.Linq;
using System.Globalization;
using System.Xml.Linq;

namespace DataFusionArena.Services
{
    public class FileImportService
    {
        public List<Product> ImportarArchivo(Stream stream, string fileName)
        {
            string extension = Path.GetExtension(fileName).ToLower();

            using var reader = new StreamReader(stream);
            string contenido = reader.ReadToEnd();

            switch (extension)
            {
                case ".csv": return LeerCsv(contenido);
                case ".json": return LeerJson(contenido);
                case ".xml": return LeerXml(contenido);
                case ".txt": return LeerTxt(contenido);
                default: return new List<Product>();
            }
        }

        public List<Product> FiltrarDuplicados(List<Product> importados, HashSet<string> idsExistentes)
        {
            List<Product> resultado = new List<Product>();
            HashSet<string> idsVistos = new HashSet<string>(idsExistentes, StringComparer.OrdinalIgnoreCase);

            for (int i = 0; i < importados.Count; i++)
            {
                Product p = importados[i];
                if (p == null || string.IsNullOrWhiteSpace(p.id)) continue;

                if (idsVistos.Add(p.id.Trim()))
                    resultado.Add(p);
            }

            return resultado;
        }
        private List<Product> LeerCsv(string contenido)
        {
            List<Product> lista = new List<Product>();
            string[] lineas = contenido.Split('\n');
            if (lineas.Length < 2) return lista;

            string[] encabezados = SepararLineaCsv(lineas[0].TrimEnd('\r'))
                .Select(h => h.Trim().ToLower()).ToArray();

            for (int i = 1; i < lineas.Length; i++)
            {
                string linea = lineas[i].TrimEnd('\r');
                if (string.IsNullOrWhiteSpace(linea)) continue;
                string[] valores = SepararLineaCsv(linea);
                Product p = MapearProducto(encabezados, valores);
                if (p != null) lista.Add(p);
            }

            return lista;
        }

        private string[] SepararLineaCsv(string linea)
        {
            List<string> valores = new List<string>();
            bool dentroComillas = false;
            string actual = "";

            foreach (char c in linea)
            {
                if (c == '"') dentroComillas = !dentroComillas;
                else if (c == ',' && !dentroComillas) { valores.Add(actual); actual = ""; }
                else actual += c;
            }

            valores.Add(actual);
            return valores.ToArray();
        }
        private List<Product> LeerTxt(string contenido)
        {
            List<Product> lista = new List<Product>();
            string[] lineas = contenido.Split('\n');
            if (lineas.Length < 2) return lista;

            string primeraLinea = lineas[0].TrimEnd('\r');
            char delimitador = DetectarDelimitador(primeraLinea);

            string[] encabezados = primeraLinea.Split(delimitador)
                .Select(h => h.Trim().ToLower()).ToArray();

            for (int i = 1; i < lineas.Length; i++)
            {
                string linea = lineas[i].TrimEnd('\r');
                if (string.IsNullOrWhiteSpace(linea)) continue;
                string[] valores = linea.Split(delimitador);
                Product p = MapearProducto(encabezados, valores);
                if (p != null) lista.Add(p);
            }

            return lista;
        }

        private char DetectarDelimitador(string linea)
        {
            if (linea.Contains("|")) return '|';
            if (linea.Contains("\t")) return '\t';
            if (linea.Contains(";")) return ';';
            return ',';
        }
        private List<Product> LeerJson(string contenido)
        {
            List<Product> lista = new List<Product>();

            JToken token;
            try
            {
                token = JToken.Parse(contenido);
            }
            catch
            {
                return lista;
            }

            try
            {
                if (token.Type == JTokenType.Array)
                {
                    foreach (JObject obj in token)
                    {
                        Product p = MapearJsonAProducto(obj);
                        if (p != null) lista.Add(p);
                    }
                }
                else if (token.Type == JTokenType.Object)
                {
                    JObject root = (JObject)token;
                    JProperty? arrayProp = root.Properties()
                        .FirstOrDefault(p => p.Value.Type == JTokenType.Array);

                    if (arrayProp != null)
                        foreach (JObject obj in arrayProp.Value)
                        {
                            Product p = MapearJsonAProducto(obj);
                            if (p != null) lista.Add(p);
                        }
                }
            }
            catch { }

            return lista;
        }

        private Product MapearJsonAProducto(JObject obj)
        {
            return new Product
            {
                id = ObtenerValorJson(obj, "id"),
                name = ObtenerValorJson(obj, "name", "title"),
                category = ObtenerValorJson(obj, "category"),
                price = ParseDecimal(ObtenerValorJson(obj, "price")),
                rating = ParseDouble(ObtenerValorJson(obj, "rating")),
                stock = ParseInt(ObtenerValorJson(obj, "stock", "quantity")),
                description = ObtenerValorJson(obj, "description"),
                brand = ObtenerValorJson(obj, "brand")
            };
        }

        private string ObtenerValorJson(JObject obj, params string[] posiblesNombres)
        {
            foreach (string nombre in posiblesNombres)
            {
                JProperty? prop = obj.Properties()
                    .FirstOrDefault(p => p.Name.Equals(nombre, StringComparison.OrdinalIgnoreCase));
                if (prop != null) return prop.Value?.ToString() ?? "";
            }
            return "";
        }
        private List<Product> LeerXml(string contenido)
        {
            List<Product> lista = new List<Product>();

            XDocument doc;
            try
            {
                doc = XDocument.Parse(contenido);
            }
            catch
            {
                return lista;
            }

            var nodosProducto = doc.Descendants()
                .Where(x =>
                    x.Name.LocalName.Equals("product", StringComparison.OrdinalIgnoreCase) ||
                    x.Name.LocalName.Equals("item", StringComparison.OrdinalIgnoreCase) ||
                    x.Name.LocalName.Equals("record", StringComparison.OrdinalIgnoreCase))
                .ToList();

            foreach (var nodo in nodosProducto)
            {
                Product p = new Product
                {
                    id = ObtenerValorXml(nodo, "id"),
                    name = ObtenerValorXml(nodo, "name", "title"),
                    category = ObtenerValorXml(nodo, "category"),
                    price = ParseDecimal(ObtenerValorXml(nodo, "price")),
                    rating = ParseDouble(ObtenerValorXml(nodo, "rating")),
                    stock = ParseInt(ObtenerValorXml(nodo, "stock", "quantity")),
                    description = ObtenerValorXml(nodo, "description"),
                    brand = ObtenerValorXml(nodo, "brand")
                };
                lista.Add(p);
            }

            return lista;
        }

        private string ObtenerValorXml(XElement elemento, params string[] posiblesNombres)
        {
            foreach (string nombre in posiblesNombres)
            {
                XElement? hijo = elemento.Elements()
                    .FirstOrDefault(x => x.Name.LocalName.Equals(nombre, StringComparison.OrdinalIgnoreCase));
                if (hijo != null) return hijo.Value;
            }
            return "";
        }
        private Product MapearProducto(string[] encabezados, string[] valores)
        {
            string[] valoresSeguros = new string[encabezados.Length];
            for (int i = 0; i < encabezados.Length; i++)
                valoresSeguros[i] = i < valores.Length ? valores[i].Trim() : "";

            string ObtenerValor(params string[] posiblesNombres)
            {
                foreach (string nombre in posiblesNombres)
                {
                    int indice = Array.FindIndex(encabezados,
                        h => h.Equals(nombre, StringComparison.OrdinalIgnoreCase));
                    if (indice >= 0 && indice < valoresSeguros.Length)
                        return valoresSeguros[indice];
                }
                return "";
            }

            return new Product
            {
                id = ObtenerValor("id"),
                name = ObtenerValor("name", "title"),
                category = ObtenerValor("category"),
                price = ParseDecimal(ObtenerValor("price")),
                rating = ParseDouble(ObtenerValor("rating")),
                stock = ParseInt(ObtenerValor("stock", "quantity")),
                description = ObtenerValor("description"),
                brand = ObtenerValor("brand")
            };
        }
        private decimal ParseDecimal(string valor)
        {
            if (string.IsNullOrWhiteSpace(valor)) return 0;
            valor = valor.Replace("$", "").Trim();
            if (decimal.TryParse(valor, NumberStyles.Any, CultureInfo.InvariantCulture, out decimal r)) return r;
            if (decimal.TryParse(valor, NumberStyles.Any, new CultureInfo("es-MX"), out r)) return r;
            return 0;
        }

        private double ParseDouble(string valor)
        {
            if (string.IsNullOrWhiteSpace(valor)) return 0;
            if (double.TryParse(valor, NumberStyles.Any, CultureInfo.InvariantCulture, out double r)) return r;
            if (double.TryParse(valor, NumberStyles.Any, new CultureInfo("es-MX"), out r)) return r;
            return 0;
        }

        private int ParseInt(string valor)
        {
            if (string.IsNullOrWhiteSpace(valor)) return 0;
            if (int.TryParse(valor, out int r)) return r;
            return 0;
        }
    }
}
