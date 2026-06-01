namespace DataFusionArena.Models
{
    public class ProductsViewModel
    {
        public List<Product> Productos { get; set; } = new();
        public int PaginaActual { get; set; } = 1;
        public int TotalPaginas { get; set; } = 1;
        public int TotalProductos { get; set; }
        public string? Busqueda { get; set; }
        public string? Ordenamiento { get; set; }
        public string? Mensaje { get; set; }
        public string? TipoMensaje { get; set; }
    }
}
