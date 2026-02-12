namespace IslaAzulReservationApi.Data.Models
{
    public class HouseKeeperTurn : IndexedElement
    {
        public int HouseKeeperId { get; set; }
        public int RoomId { get; set; } 
        public required string Turn { get; set; }
    }
}
