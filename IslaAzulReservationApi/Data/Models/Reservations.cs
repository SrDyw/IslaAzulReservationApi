namespace IslaAzulReservationApi.Data.Models
{
    public class Reservation : IndexedElement
    {
        public DateTime ReservationDate { get; set; }
        public DateTime CheckInDate { get; set; }
        public DateTime CheckOutDate { get; set; }
        public decimal RoomRentAmount { get; set; }
        public int ClientId { get; set; }
        public int RoomId { get; set; }
        public bool IsClientInHostel { get; set; }
        public bool IsCancelled { get; set; }
        public DateTime? CancellationDate { get; set; }
        public string? CancellationReason { get; set; }
    }
}
