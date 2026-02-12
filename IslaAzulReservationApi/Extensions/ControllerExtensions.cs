using System.Threading.Tasks;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;

namespace IslaAzulReservationApi.Extensions
{
    public static class ControllerExtensions
    {
        public static async Task<ActionResult<T>> TryToRun<T>(
            this ControllerBase controller,
            Func<Task<ActionResult<T>>> func)
        {
            try
            {
                return await func();
            }
            catch (DbUpdateException dbEx) when (dbEx.InnerException is SqlException sqlEx &&
                                                 (sqlEx.Number == 2601 || sqlEx.Number == 2627))
            {
                // Specific duplicate error
                return controller.Conflict("A record with these data already exists");
            }
            catch (DbUpdateException)
            {
                // Other database errors
                return controller.BadRequest("Error in database operation");
            }
            catch (Exception ex)
            {
                Console.WriteLine($"[ERROR] Internal Server Error: {ex}");
                return controller.StatusCode(500, "Internal server error");
            }
        }
    }
}