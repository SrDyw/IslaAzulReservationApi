namespace IslaAzulReservationApi.Data.Models
{
    public class ReservationUpdateDTO : IndexedElement
    {
        public DateTime CheckInDate { get; set; }
        public DateTime CheckOutDate { get; set; }
        public int ClientId { get; set; }
        public int RoomId { get; set; }
    }
}
