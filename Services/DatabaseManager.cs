using DataFusionArena.Data;
using DataFusionArena.Models;
using Microsoft.EntityFrameworkCore;

namespace DataFusionArena.Services
{
    public class DatabaseManager
    {
        private string sqlServerConnectionString = "";
        private string mariaDbConnectionString = "";
        private string postgreSqlConnectionString = "";
        private string sqliteConnectionString = "";

        private DatabaseType? bdActivaTipo = null;
        private string? bdActivaCadena = null;

        private readonly IConfiguration _config;

        public DatabaseManager(IConfiguration config)
        {
            _config = config;
            sqlServerConnectionString = _config.GetConnectionString("SqlServer") ?? "";
            mariaDbConnectionString = _config.GetConnectionString("MariaDb") ?? "";
            postgreSqlConnectionString = _config.GetConnectionString("PostgreSql") ?? "";
            sqliteConnectionString = _config.GetConnectionString("Sqlite") ?? "";
        }

        public List<Product> ObtenerTodos()
        {
            List<Product> productos = new List<Product>();
            HashSet<string> ids = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

            if (bdActivaTipo.HasValue && bdActivaCadena != null)
            {
                AgregarProductosDesdeBase(productos, ids, bdActivaTipo.Value, bdActivaCadena);
                return productos;
            }

            if (!string.IsNullOrEmpty(sqlServerConnectionString))
                AgregarProductosDesdeBase(productos, ids, DatabaseType.SqlServer, sqlServerConnectionString);
            if (!string.IsNullOrEmpty(mariaDbConnectionString))
                AgregarProductosDesdeBase(productos, ids, DatabaseType.MariaDb, mariaDbConnectionString);
            if (!string.IsNullOrEmpty(postgreSqlConnectionString))
                AgregarProductosDesdeBase(productos, ids, DatabaseType.PostgreSql, postgreSqlConnectionString);
            if (!string.IsNullOrEmpty(sqliteConnectionString))
                AgregarProductosDesdeBase(productos, ids, DatabaseType.Sqlite, sqliteConnectionString);

            return productos;
        }

        private void AgregarProductosDesdeBase(List<Product> destino, HashSet<string> ids,
            DatabaseType dbType, string connectionString)
        {
            try
            {
                using (AppDbContext db = DbContextFactory.Create(dbType, connectionString))
                {
                    foreach (Product p in db.Products)
                    {
                        if (p == null || string.IsNullOrWhiteSpace(p.id)) continue;
                        if (ids.Add(p.id.Trim()))
                            destino.Add(p);
                    }
                }
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Error cargando {dbType}: {ex.InnerException?.Message ?? ex.Message}");
            }
        }

        public void InsertarEnTodas(Product producto)
        {
            if (!string.IsNullOrEmpty(sqlServerConnectionString))
                Insertar(DatabaseType.SqlServer, sqlServerConnectionString, producto);
            if (!string.IsNullOrEmpty(mariaDbConnectionString))
                Insertar(DatabaseType.MariaDb, mariaDbConnectionString, producto);
        }

        public void InsertarMuchosEnTodas(List<Product> productos)
        {
            if (!string.IsNullOrEmpty(sqlServerConnectionString))
                InsertarMuchos(DatabaseType.SqlServer, sqlServerConnectionString, productos);
            if (!string.IsNullOrEmpty(mariaDbConnectionString))
                InsertarMuchos(DatabaseType.MariaDb, mariaDbConnectionString, productos);
        }

        public void ActualizarEnTodas(Product producto)
        {
            if (!string.IsNullOrEmpty(sqlServerConnectionString))
                Actualizar(DatabaseType.SqlServer, sqlServerConnectionString, producto);
            if (!string.IsNullOrEmpty(mariaDbConnectionString))
                Actualizar(DatabaseType.MariaDb, mariaDbConnectionString, producto);
        }

        public void EliminarEnTodas(string id)
        {
            if (!string.IsNullOrEmpty(sqlServerConnectionString))
                Eliminar(DatabaseType.SqlServer, sqlServerConnectionString, id);
            if (!string.IsNullOrEmpty(mariaDbConnectionString))
                Eliminar(DatabaseType.MariaDb, mariaDbConnectionString, id);
        }

        private void Insertar(DatabaseType dbType, string connectionString, Product producto)
        {
            try
            {
                using (AppDbContext db = DbContextFactory.Create(dbType, connectionString))
                {
                    if (db.Products.Find(producto.id) == null)
                    {
                        db.Products.Add(producto);
                        db.SaveChanges();
                    }
                }
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine("Error insertando en " + dbType + ": " + ex.Message);
            }
        }

        private void InsertarMuchos(DatabaseType dbType, string connectionString, List<Product> productos)
        {
            try
            {
                using (AppDbContext db = DbContextFactory.Create(dbType, connectionString))
                {
                    List<Product> nuevos = new List<Product>();

                    for (int i = 0; i < productos.Count; i++)
                    {
                        Product p = productos[i];
                        if (p == null || string.IsNullOrWhiteSpace(p.id)) continue;
                        if (db.Products.Find(p.id) == null)
                            nuevos.Add(p);
                    }

                    if (nuevos.Count > 0)
                    {
                        db.Products.AddRange(nuevos);
                        db.SaveChanges();
                    }
                }
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine("Error en InsertarMuchos " + dbType + ": " + ex.Message);
            }
        }

        private void Actualizar(DatabaseType dbType, string connectionString, Product producto)
        {
            try
            {
                using (AppDbContext db = DbContextFactory.Create(dbType, connectionString))
                {
                    Product? existente = db.Products.Find(producto.id);
                    if (existente != null)
                    {
                        existente.name = producto.name;
                        existente.category = producto.category;
                        existente.price = producto.price;
                        existente.rating = producto.rating;
                        existente.stock = producto.stock;
                        existente.description = producto.description;
                        existente.brand = producto.brand;
                        db.SaveChanges();
                    }
                }
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine("Error actualizando en " + dbType + ": " + ex.Message);
            }
        }

        private void Eliminar(DatabaseType dbType, string connectionString, string id)
        {
            try
            {
                using (AppDbContext db = DbContextFactory.Create(dbType, connectionString))
                {
                    Product? existente = db.Products.Find(id);
                    if (existente != null)
                    {
                        db.Products.Remove(existente);
                        db.SaveChanges();
                    }
                }
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine("Error eliminando en " + dbType + ": " + ex.Message);
            }
        }

        public (bool Exito, string Mensaje) PruebaConexion(DatabaseType dbType, string connectionString)
        {
            try
            {
                using AppDbContext db = DbContextFactory.Create(dbType, connectionString);
                db.Database.OpenConnection();
                db.Database.CloseConnection();
                return (true, $"Conexión exitosa a {dbType}");
            }
            catch (Exception ex)
            {
                string msg = ex.InnerException?.Message ?? ex.Message;
                return (false, msg);
            }
        }

        public void SetConexionActiva(DatabaseType tipo, string cadena)
        {
            bdActivaTipo = tipo;
            bdActivaCadena = cadena;

            switch (tipo)
            {
                case DatabaseType.SqlServer: sqlServerConnectionString = cadena; break;
                case DatabaseType.MariaDb: mariaDbConnectionString = cadena; break;
                case DatabaseType.PostgreSql: postgreSqlConnectionString = cadena; break;
                case DatabaseType.Sqlite: sqliteConnectionString = cadena; break;
            }
        }
    }
}
