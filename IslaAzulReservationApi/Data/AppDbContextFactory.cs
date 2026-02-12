using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;
using Microsoft.Extensions.Configuration;
using System.IO;

namespace IslaAzulReservationApi.Data
{
    public class AppDbContextFactory : IDesignTimeDbContextFactory<AppDbContext>
    {
        public AppDbContext CreateDbContext(string[] args)
        {
            // Configurar la construcción de configuración
            IConfigurationRoot configuration = new ConfigurationBuilder()
                .SetBasePath(Directory.GetCurrentDirectory()) // Busca en la raíz del proyecto
                .AddJsonFile("appsettings.json", optional: false, reloadOnChange: true)
                .AddJsonFile($"appsettings.Development.json", optional: true) // Para entorno de desarrollo
                .Build();

            // Configurar DbContextOptions
            var builder = new DbContextOptionsBuilder<AppDbContext>();
            var connectionString = configuration.GetConnectionString("ApiDbConnection");

            // IMPORTANTE: Usa el mismo método que usas en Program.cs
            // Ejemplo para SQL Server:
            builder.UseSqlServer(connectionString);

            // Si usas otro proveedor, cambia este método:
            // builder.UseNpgsql(connectionString); // PostgreSQL
            // builder.UseSqlite(connectionString); // SQLite
            // builder.UseMySql(connectionString, ServerVersion.AutoDetect(connectionString)); // MySQL

            return new AppDbContext(builder.Options);
        }
    }
}