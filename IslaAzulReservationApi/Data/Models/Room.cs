namespace IslaAzulReservationApi.Data.Models
{
    public class Room : IndexedElement
    {
        public required string Number { get; set; }
        public bool IsOutOfService { get; set; }
    }

}
