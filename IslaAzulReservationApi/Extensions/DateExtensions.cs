using System.Runtime.CompilerServices;

namespace IslaAzulReservationApi.Extensions
{
    public static class DateExtensions
    {
        public static DateTime SetToCheckInHour(this DateTime dateTime)
        {
            return new DateTime(dateTime.Year, dateTime.Month, dateTime.Day, 15, 0,0);
        }
        public static DateTime SetToCheckOutHour(this DateTime dateTime)
        {
            return new DateTime(dateTime.Year, dateTime.Month, dateTime.Day, 11, 0, 0);
        }
    }
}
