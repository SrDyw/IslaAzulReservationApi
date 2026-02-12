using System.Security.AccessControl;
using IslaAzulReservationApi.Data.Models;
using Microsoft.EntityFrameworkCore;

namespace IslaAzulReservationApi.Data
{
    public class AppDbContext(DbContextOptions<AppDbContext> options) : DbContext(options)
    {
        public DbSet<Client> Clients => Set<Client>();
        public DbSet<Reservation> Reservations => Set<Reservation>();
        public DbSet<Room> Rooms => Set<Room>();
        public DbSet<HouseKeeper> HouseKeepers => Set<HouseKeeper>();
        public DbSet<HouseKeeperTurn> HouseKeeperTurns => Set<HouseKeeperTurn>();
        public DbSet<AuditLog> AuditLogs => Set<AuditLog>();

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            modelBuilder.Entity<Client>()
                .HasIndex(x => x.CI)
                .IsUnique();
            modelBuilder.Entity<Client>()
                .HasIndex(x => x.PhoneNumber)
                .IsUnique();

            modelBuilder.Entity<HouseKeeper>()
                .HasIndex(x => x.CI)
                .IsUnique();
            modelBuilder.Entity<HouseKeeper>()
                .HasIndex(x => x.PhoneNumber)
                .IsUnique();

            modelBuilder.Entity<HouseKeeperTurn>()
                .HasOne<Room>()
                .WithMany()
                .HasForeignKey(x => x.RoomId);


            modelBuilder.Entity<HouseKeeperTurn>()
                .HasOne<HouseKeeper>()
                .WithMany()
                .HasForeignKey(x => x.HouseKeeperId);


            modelBuilder.Entity<Reservation>()
                .HasOne<Client>()
                .WithMany()
                .HasForeignKey(x => x.ClientId)
                .OnDelete(DeleteBehavior.Cascade);

            modelBuilder.Entity<Reservation>()
                .HasOne<Room>()
                .WithMany()
                .HasForeignKey(x => x.RoomId)
                .OnDelete(DeleteBehavior.Restrict);

            modelBuilder.Entity<Room>()
                .HasIndex(x => x.Number);
        }

        public override async Task<int> SaveChangesAsync(CancellationToken cancellationToken = default)
        {
            // Obtener los cambios antes de guardar
            var auditEntries = OnBeforeSaveChanges();

            // Guardar los cambios principales
            var result = await base.SaveChangesAsync(cancellationToken);

            // Guardar las trazas después (para tener los IDs generados)
            await OnAfterSaveChanges(auditEntries);

            return result;
        }

        private List<AuditEntry> OnBeforeSaveChanges()
        {
            var auditEntries = new List<AuditEntry>();
            var entries = ChangeTracker.Entries()
                .Where(e => e.State == EntityState.Added ||
                           e.State == EntityState.Modified ||
                           e.State == EntityState.Deleted)
                .ToList();

            foreach (var entry in entries)
            {
                // Solo registrar entidades que hereden de IndexedElement (tienen Id)
                    var auditEntry = new AuditEntry
                    {
                        TableName = entry.Entity.GetType().Name,
                        Operation = entry.State.ToString(),
                        Timestamp = DateTime.Now,
                        User = "Admin" 
                    };

                    auditEntries.Add(auditEntry);
            }

            return auditEntries;
        }

        private async Task OnAfterSaveChanges(List<AuditEntry> auditEntries)
        {
            if (auditEntries.Any())
            {
                // Convertir AuditEntry a AuditLog y guardar
                var auditLogs = auditEntries.Select(ae => new AuditLog
                {
                    TableName = ae.TableName,
                    Operation = ae.Operation,
                    Timestamp = ae.Timestamp,
                    User = ae.User
                }).ToList();

                await AuditLogs.AddRangeAsync(auditLogs);
                await base.SaveChangesAsync(); // Guardar las trazas
            }
        }

    }

    // Clase auxiliar para manejar las entradas de auditoría
    public class AuditEntry
    {
        public string TableName { get; set; } = string.Empty;
        public string Operation { get; set; } = string.Empty;
        public DateTime Timestamp { get; set; }
        public string? User { get; set; }
    }
}
