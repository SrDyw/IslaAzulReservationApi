namespace IslaAzulReservationApi.Data.Models
{
    public class BasePerson : IndexedElement
    {
        public required string Name { get; set; }
        public required string LastNames { get; set; }
        public required string CI { get; set; }
        public required string PhoneNumber { get; set; }
    }
}
