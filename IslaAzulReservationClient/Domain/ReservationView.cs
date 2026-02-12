using IslaAzulReservationApi.Data.Models;

namespace IslaAzulReservationClient.Domain
{
    public class ReservationView : Reservation
    {
        public string ClientName { get; set; } = "";
        public string RoomName { get; set; } = "";
        public ReservationStatus Status { get; set; }
    }
}
