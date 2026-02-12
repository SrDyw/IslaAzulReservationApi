using System.ComponentModel.DataAnnotations;

namespace IslaAzulReservationApi.Data.Models
{
    public class AuditLog : IndexedElement
    {
        [Required]
        public string TableName { get; set; } = string.Empty;

        [Required]
        public string Operation { get; set; } = string.Empty; // "Insert", "Update", "Delete"


        public DateTime Timestamp { get; set; } = DateTime.Now;

        public string? User { get; set; } // Podrías agregar el usuario si tienes autenticación
    }
}