using System.Text.RegularExpressions;

namespace IslaAzulReservationApi.Libs
{
    public static class Utils
    {
        public static bool IsValidPhoneNumber(string phoneNumber)
        {
            if (string.IsNullOrWhiteSpace(phoneNumber))
                return false;

            string pattern = @"^[\+]?[0-9\s\-\(\)]{7,15}$";

            return Regex.IsMatch(phoneNumber, pattern);
        }
    }
}
