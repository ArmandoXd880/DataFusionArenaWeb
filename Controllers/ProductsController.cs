using DataFusionArena.Models;
using DataFusionArena.Services;
using Microsoft.AspNetCore.Mvc;
using Newtonsoft.Json;

namespace DataFusionArena.Controllers
{
    public class ProductsController : Controller
    {
        private readonly DatabaseManager _dbManager;
        private readonly FileImportService _fileImport;
        private const int TamPagina = 30;

        public ProductsController(DatabaseManager dbManager, FileImportService fileImport)
        {
            _dbManager = dbManager;
            _fileImport = fileImport;
        }

        public IActionResult Index(int pagina = 1, string? busqueda = null, string? orden = null)
        {
            List<Product> productos = _dbManager.ObtenerTodos();
            List<Product> productosOriginal = new List<Product>(productos);
            if (!string.IsNullOrWhiteSpace(busqueda))
            {
                string termino = busqueda.Trim().ToLower();
                List<Product> filtrados = new List<Product>();
                for (int i = 0; i < productos.Count; i++)
                {
                    Product p = productos[i];
                    if ((p.name?.ToLower().Contains(termino) == true) ||
                        (p.category?.ToLower().Contains(termino) == true) ||
                        (p.brand?.ToLower().Contains(termino) == true) ||
                        (p.id?.ToLower().Contains(termino) == true))
                    {
                        filtrados.Add(p);
                    }
                }
                productos = filtrados;
            }
            if (!string.IsNullOrWhiteSpace(orden))
            {
                switch (orden)
                {
                    case "precio_asc":
                        OrdenarPorPrecio(productos, true);
                        break;
                    case "precio_desc":
                        OrdenarPorPrecio(productos, false);
                        break;
                    case "nombre_asc":
                        OrdenarPorNombre(productos, true);
                        break;
                    case "categoria":
                        OrdenarPorCategoria(productos);
                        break;
                }
            }
            int totalPaginas = productos.Count == 0 ? 1 : (int)Math.Ceiling((double)productos.Count / TamPagina);
            if (pagina < 1) pagina = 1;
            if (pagina > totalPaginas) pagina = totalPaginas;

            int inicio = (pagina - 1) * TamPagina;
            List<Product> paginaProductos = new List<Product>();
            for (int i = inicio; i < inicio + TamPagina && i < productos.Count; i++)
                paginaProductos.Add(productos[i]);
            var datosGraficas = ObtenerDatosGraficas(productosOriginal);
            ViewBag.GraficaCategorias = JsonConvert.SerializeObject(datosGraficas.categorias);
            ViewBag.GraficaPrecios = JsonConvert.SerializeObject(datosGraficas.precios);
            ViewBag.GraficaMarcas = JsonConvert.SerializeObject(datosGraficas.marcas);

            string? mensaje = TempData["Mensaje"] as string;
            string? tipoMensaje = TempData["TipoMensaje"] as string;

            var viewModel = new ProductsViewModel
            {
                Productos = paginaProductos,
                PaginaActual = pagina,
                TotalPaginas = totalPaginas,
                TotalProductos = productos.Count,
                Busqueda = busqueda,
                Ordenamiento = orden,
                Mensaje = mensaje,
                TipoMensaje = tipoMensaje
            };

            return View(viewModel);
        }

        [HttpPost]
        public IActionResult Agregar(string id, string name, string category,
            string price, string rating, string stock, string description, string brand)
        {
            try
            {
                if (string.IsNullOrWhiteSpace(id))
                {
                    TempData["Mensaje"] = "El ID es obligatorio.";
                    TempData["TipoMensaje"] = "error";
                    return RedirectToAction("Index");
                }

                var productos = _dbManager.ObtenerTodos();
                HashSet<string> idsExistentes = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
                for (int i = 0; i < productos.Count; i++)
                    if (!string.IsNullOrWhiteSpace(productos[i].id))
                        idsExistentes.Add(productos[i].id!.Trim());

                if (idsExistentes.Contains(id.Trim()))
                {
                    TempData["Mensaje"] = "Ya existe un producto con ese ID.";
                    TempData["TipoMensaje"] = "error";
                    return RedirectToAction("Index");
                }

                Product p = CrearProductoDesdeFormulario(id, name, category, price, rating, stock, description, brand);
                if (p == null)
                {
                    TempData["Mensaje"] = "Revisa que precio, rating y stock tengan valores numéricos válidos.";
                    TempData["TipoMensaje"] = "error";
                    return RedirectToAction("Index");
                }

                _dbManager.InsertarEnTodas(p);
                TempData["Mensaje"] = "Producto agregado en todas las bases.";
                TempData["TipoMensaje"] = "success";
            }
            catch (Exception ex)
            {
                TempData["Mensaje"] = "Error al agregar: " + ex.Message;
                TempData["TipoMensaje"] = "error";
            }

            return RedirectToAction("Index");
        }

        [HttpPost]
        public IActionResult Actualizar(string id, string name, string category,
            string price, string rating, string stock, string description, string brand)
        {
            try
            {
                Product? p = CrearProductoDesdeFormulario(id, name, category, price, rating, stock, description, brand);
                if (p == null)
                {
                    TempData["Mensaje"] = "Revisa que precio, rating y stock tengan valores numéricos válidos.";
                    TempData["TipoMensaje"] = "error";
                    return RedirectToAction("Index");
                }

                _dbManager.ActualizarEnTodas(p);
                TempData["Mensaje"] = "Producto actualizado en todas las bases.";
                TempData["TipoMensaje"] = "success";
            }
            catch (Exception ex)
            {
                TempData["Mensaje"] = "Error al actualizar: " + ex.Message;
                TempData["TipoMensaje"] = "error";
            }

            return RedirectToAction("Index");
        }

        [HttpPost]
        public IActionResult Eliminar(string id)
        {
            try
            {
                _dbManager.EliminarEnTodas(id);
                TempData["Mensaje"] = "Producto eliminado de todas las bases.";
                TempData["TipoMensaje"] = "success";
            }
            catch (Exception ex)
            {
                TempData["Mensaje"] = "Error al eliminar: " + ex.Message;
                TempData["TipoMensaje"] = "error";
            }

            return RedirectToAction("Index");
        }

        [HttpPost]
        public IActionResult ImportarArchivo(IFormFile archivo)
        {
            try
            {
                if (archivo == null || archivo.Length == 0)
                {
                    TempData["Mensaje"] = "No se seleccionó ningún archivo.";
                    TempData["TipoMensaje"] = "error";
                    return RedirectToAction("Index");
                }

                string ext = Path.GetExtension(archivo.FileName).ToLower();
                if (ext != ".csv" && ext != ".json" && ext != ".xml" && ext != ".txt")
                {
                    TempData["Mensaje"] = "Formato no soportado. Use CSV, JSON, XML o TXT.";
                    TempData["TipoMensaje"] = "error";
                    return RedirectToAction("Index");
                }

                using var stream = archivo.OpenReadStream();
                List<Product> importados = _fileImport.ImportarArchivo(stream, archivo.FileName);

                var productosActuales = _dbManager.ObtenerTodos();
                HashSet<string> idsExistentes = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
                for (int i = 0; i < productosActuales.Count; i++)
                    if (!string.IsNullOrWhiteSpace(productosActuales[i].id))
                        idsExistentes.Add(productosActuales[i].id!.Trim());

                List<Product> sinDuplicados = _fileImport.FiltrarDuplicados(importados, idsExistentes);

                int totalLeidos = importados.Count;
                int totalNuevos = sinDuplicados.Count;
                int omitidos = totalLeidos - totalNuevos;

                if (sinDuplicados.Count > 0)
                {
                    _dbManager.InsertarMuchosEnTodas(sinDuplicados);
                }

                TempData["Mensaje"] = $"Registros leídos: {totalLeidos} | Nuevos: {totalNuevos} | Omitidos por duplicado: {omitidos}";
                TempData["TipoMensaje"] = "success";
            }
            catch (Exception ex)
            {
                TempData["Mensaje"] = "Error al importar: " + ex.Message;
                TempData["TipoMensaje"] = "error";
            }

            return RedirectToAction("Index");
        }

        [HttpGet]
        public IActionResult BuscarPorId(string id)
        {
            if (string.IsNullOrWhiteSpace(id))
                return Json(new { encontrado = false, mensaje = "Ingresa un ID." });

            var productos = _dbManager.ObtenerTodos();
            Dictionary<string, Product> indicePorId = new Dictionary<string, Product>(StringComparer.OrdinalIgnoreCase);
            for (int i = 0; i < productos.Count; i++)
                if (!string.IsNullOrWhiteSpace(productos[i].id))
                    indicePorId[productos[i].id!.Trim()] = productos[i];

            if (indicePorId.TryGetValue(id.Trim(), out Product? encontrado))
                return Json(new { encontrado = true, producto = encontrado });
            else
                return Json(new { encontrado = false, mensaje = "No se encontró ningún producto con ese ID." });
        }

        [HttpGet]
        public IActionResult DetectarDuplicados()
        {
            var productos = _dbManager.ObtenerTodos();
            Dictionary<string, int> conteo = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);

            for (int i = 0; i < productos.Count; i++)
            {
                Product p = productos[i];
                if (string.IsNullOrWhiteSpace(p.id)) continue;

                string id = p.id.Trim();
                if (!conteo.ContainsKey(id)) conteo[id] = 0;
                conteo[id]++;
            }

            List<object> duplicados = new List<object>();
            foreach (string id in conteo.Keys)
                if (conteo[id] > 1)
                    duplicados.Add(new { id = id, veces = conteo[id] });

            return Json(new { duplicados = duplicados });
        }

        [HttpPost]
        public IActionResult ProbarConexion(string tipo, string cadena)
        {
            DatabaseType dbType = tipo switch
            {
                "MariaDb" => DatabaseType.MariaDb,
                "PostgreSql" => DatabaseType.PostgreSql,
                "Sqlite" => DatabaseType.Sqlite,
                _ => DatabaseType.SqlServer
            };

            var (exito, mensaje) = _dbManager.PruebaConexion(dbType, cadena);
            return Json(new { exito, mensaje });
        }

        [HttpPost]
        public IActionResult ConectarBD(string tipo, string cadena)
        {
            DatabaseType dbType = tipo switch
            {
                "MariaDb" => DatabaseType.MariaDb,
                "PostgreSql" => DatabaseType.PostgreSql,
                "Sqlite" => DatabaseType.Sqlite,
                _ => DatabaseType.SqlServer
            };

            _dbManager.SetConexionActiva(dbType, cadena);

            TempData["Mensaje"] = $"Conectado a {dbType} exitosamente. Datos actualizados.";
            TempData["TipoMensaje"] = "success";

            return RedirectToAction("Index");
        }

        [HttpGet]
        public IActionResult DatosGraficas()
        {
            var productos = _dbManager.ObtenerTodos();
            var datos = ObtenerDatosGraficas(productos);
            return Json(datos);
        }
        private Product? CrearProductoDesdeFormulario(string id, string name, string category,
            string price, string rating, string stock, string description, string brand)
        {
            try
            {
                return new Product
                {
                    id = id?.Trim(),
                    name = name?.Trim(),
                    category = category?.Trim(),
                    price = ParseDecimal(price),
                    rating = ParseDouble(rating),
                    stock = ParseInt(stock),
                    description = description?.Trim(),
                    brand = brand?.Trim()
                };
            }
            catch
            {
                return null;
            }
        }

        private void OrdenarPorPrecio(List<Product> lista, bool ascendente)
        {
            for (int i = 0; i < lista.Count - 1; i++)
                for (int j = 0; j < lista.Count - 1 - i; j++)
                {
                    decimal v1 = lista[j].price ?? 0m;
                    decimal v2 = lista[j + 1].price ?? 0m;
                    bool intercambiar = ascendente ? v1 > v2 : v1 < v2;
                    if (intercambiar)
                    {
                        Product temp = lista[j];
                        lista[j] = lista[j + 1];
                        lista[j + 1] = temp;
                    }
                }
        }

        private void OrdenarPorNombre(List<Product> lista, bool ascendente)
        {
            for (int i = 0; i < lista.Count - 1; i++)
            {
                int indiceMin = i;
                for (int j = i + 1; j < lista.Count; j++)
                {
                    int comp = string.Compare(lista[j].name, lista[indiceMin].name, StringComparison.OrdinalIgnoreCase);
                    if (ascendente ? comp < 0 : comp > 0)
                        indiceMin = j;
                }
                if (indiceMin != i)
                {
                    Product temp = lista[i];
                    lista[i] = lista[indiceMin];
                    lista[indiceMin] = temp;
                }
            }
        }

        private void OrdenarPorCategoria(List<Product> lista)
        {
            for (int i = 0; i < lista.Count - 1; i++)
            {
                int indiceMin = i;
                for (int j = i + 1; j < lista.Count; j++)
                {
                    string cat1 = lista[j].category ?? "Sin categoría";
                    string cat2 = lista[indiceMin].category ?? "Sin categoría";
                    if (string.Compare(cat1, cat2, StringComparison.OrdinalIgnoreCase) < 0)
                        indiceMin = j;
                }
                if (indiceMin != i)
                {
                    Product temp = lista[i];
                    lista[i] = lista[indiceMin];
                    lista[indiceMin] = temp;
                }
            }
        }

        private (List<object> categorias, List<object> precios, List<object> marcas) ObtenerDatosGraficas(List<Product> productos)
        {
            Dictionary<string, List<Product>> porCategoria = new Dictionary<string, List<Product>>(StringComparer.OrdinalIgnoreCase);
            for (int i = 0; i < productos.Count; i++)
            {
                Product p = productos[i];
                string cat = string.IsNullOrWhiteSpace(p.category) ? "Sin categoría" : p.category.Trim();
                if (!porCategoria.ContainsKey(cat))
                    porCategoria[cat] = new List<Product>();
                porCategoria[cat].Add(p);
            }
            List<string> cats = new List<string>(porCategoria.Keys);
            List<int> counts = new List<int>();
            for (int i = 0; i < cats.Count; i++)
                counts.Add(porCategoria[cats[i]].Count);
            for (int i = 0; i < cats.Count - 1; i++)
                for (int j = 0; j < cats.Count - 1 - i; j++)
                    if (counts[j] < counts[j + 1])
                    {
                        int tc = counts[j]; counts[j] = counts[j + 1]; counts[j + 1] = tc;
                        string ts = cats[j]; cats[j] = cats[j + 1]; cats[j + 1] = ts;
                    }

            List<object> categorias = new List<object>();
            for (int i = 0; i < cats.Count; i++)
                categorias.Add(new { label = cats[i], value = counts[i] });
            List<string> cats2 = new List<string>(porCategoria.Keys);
            List<double> promedios = new List<double>();
            for (int i = 0; i < cats2.Count; i++)
            {
                List<Product> prods = porCategoria[cats2[i]];
                decimal suma = 0; int count = 0;
                for (int j = 0; j < prods.Count; j++)
                    if (prods[j].price.HasValue && prods[j].price.Value > 0)
                    {
                        suma += prods[j].price.Value;
                        count++;
                    }
                promedios.Add(count > 0 ? (double)(suma / count) : 0);
            }

            for (int i = 0; i < cats2.Count - 1; i++)
                for (int j = 0; j < cats2.Count - 1 - i; j++)
                    if (promedios[j] < promedios[j + 1])
                    {
                        double td = promedios[j]; promedios[j] = promedios[j + 1]; promedios[j + 1] = td;
                        string ts = cats2[j]; cats2[j] = cats2[j + 1]; cats2[j + 1] = ts;
                    }

            List<object> precios = new List<object>();
            for (int i = 0; i < cats2.Count; i++)
                precios.Add(new { label = cats2[i], value = Math.Round(promedios[i], 2) });
            Dictionary<string, int> porMarca = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
            for (int i = 0; i < productos.Count; i++)
            {
                string marca = string.IsNullOrWhiteSpace(productos[i].brand) ? "Sin marca" : productos[i].brand!.Trim();
                if (!porMarca.ContainsKey(marca)) porMarca[marca] = 0;
                porMarca[marca]++;
            }

            List<string> marcasList = new List<string>(porMarca.Keys);
            List<int> conteosMarcas = new List<int>();
            for (int i = 0; i < marcasList.Count; i++) conteosMarcas.Add(porMarca[marcasList[i]]);

            for (int i = 0; i < marcasList.Count - 1; i++)
                for (int j = 0; j < marcasList.Count - 1 - i; j++)
                    if (conteosMarcas[j] < conteosMarcas[j + 1])
                    {
                        int tc = conteosMarcas[j]; conteosMarcas[j] = conteosMarcas[j + 1]; conteosMarcas[j + 1] = tc;
                        string ts = marcasList[j]; marcasList[j] = marcasList[j + 1]; marcasList[j + 1] = ts;
                    }

            int top = Math.Min(5, marcasList.Count);
            List<object> marcas = new List<object>();
            for (int i = 0; i < top; i++)
                marcas.Add(new { label = marcasList[i], value = conteosMarcas[i] });

            return (categorias, precios, marcas);
        }

        private decimal ParseDecimal(string? valor)
        {
            if (string.IsNullOrWhiteSpace(valor)) return 0;
            valor = valor.Replace("$", "").Trim();
            if (decimal.TryParse(valor, System.Globalization.NumberStyles.Any,
                System.Globalization.CultureInfo.InvariantCulture, out decimal r)) return r;
            return 0;
        }

        private double ParseDouble(string? valor)
        {
            if (string.IsNullOrWhiteSpace(valor)) return 0;
            if (double.TryParse(valor, System.Globalization.NumberStyles.Any,
                System.Globalization.CultureInfo.InvariantCulture, out double r)) return r;
            return 0;
        }

        private int ParseInt(string? valor)
        {
            if (string.IsNullOrWhiteSpace(valor)) return 0;
            if (int.TryParse(valor, out int r)) return r;
            return 0;
        }
    }
}
