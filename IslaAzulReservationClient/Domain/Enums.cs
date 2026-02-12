namespace IslaAzulReservationClient.Domain
{
    public enum ReservationStatus
    {
        Active,
        Cancelled
    }

    public enum RoomServiceState
    {
        Active,
        OutOfOrder
    }

    public enum HouseKeeperTurnTime
    {
        Morning,
        Afternoon,
        Evening
    }
}
