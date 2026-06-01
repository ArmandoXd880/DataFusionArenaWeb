using Microsoft.EntityFrameworkCore;
using DataFusionArena.Models;

namespace DataFusionArena.Data
{
    public static class DbContextFactory
    {
        public static AppDbContext Create(DatabaseType dbType, string connectionString)
        {
            var optionsBuilder = new DbContextOptionsBuilder<AppDbContext>();

            switch (dbType)
            {
                case DatabaseType.SqlServer:
                    optionsBuilder.UseSqlServer(connectionString);
                    break;

                case DatabaseType.MariaDb:
                    optionsBuilder.UseMySql(
                        connectionString,
                        ServerVersion.AutoDetect(connectionString)
                    );
                    break;

                case DatabaseType.PostgreSql:
                    optionsBuilder.UseNpgsql(connectionString);
                    break;

                case DatabaseType.Sqlite:
                    optionsBuilder.UseSqlite(connectionString);
                    break;
            }

            return new AppDbContext(optionsBuilder.Options);
        }
    }
}
