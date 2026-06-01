using Microsoft.EntityFrameworkCore;
using DataFusionArena.Models;

namespace DataFusionArena.Data
{
    public class AppDbContext : DbContext
    {
        public DbSet<Product> Products { get; set; }

        public AppDbContext(DbContextOptions<AppDbContext> options)
            : base(options)
        {
        }

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            modelBuilder.Entity<Product>(entity =>
            {
                entity.ToTable("Products");
                entity.HasKey(e => e.id);

                entity.Property(e => e.id).HasColumnName("id");
                entity.Property(e => e.name).HasColumnName("name");
                entity.Property(e => e.category).HasColumnName("category");
                entity.Property(e => e.price).HasColumnName("price");
                entity.Property(e => e.rating).HasColumnName("rating");
                entity.Property(e => e.stock).HasColumnName("stock");
                entity.Property(e => e.description).HasColumnName("description");
                entity.Property(e => e.brand).HasColumnName("brand");
            });
        }
    }
}
