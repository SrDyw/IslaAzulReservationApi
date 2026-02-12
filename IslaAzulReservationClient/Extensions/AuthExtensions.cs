using System.Security.Claims;
using Microsoft.AspNetCore.Components.Authorization;

namespace IslaAzulReservationClient.Extensions
{
    public static class AuthExtensions
    {
        public static bool IsAdmin(this ClaimsPrincipal user)
        {
            return user?.Identity?.Name == "admin@gmail.com";
        }
    }
}
