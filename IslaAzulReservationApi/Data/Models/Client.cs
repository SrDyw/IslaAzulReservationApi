namespace IslaAzulReservationApi.Data.Models
{
    public class Client : BasePerson
    {
        public bool IsVip { get; set; } = true;
        public UserType UserType { get; set; }
    }

    public enum UserType
    {
        Basic,
        VIP
    }
}
