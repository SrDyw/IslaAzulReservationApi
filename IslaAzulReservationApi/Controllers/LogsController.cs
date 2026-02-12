using IslaAzulReservationApi.Data;
using IslaAzulReservationApi.Data.Models;
using IslaAzulReservationApi.Extensions;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace IslaAzulReservationApi.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    public class LogsController(AppDbContext context) : ControllerBase
    {
        private readonly AppDbContext _context = context;

        // GET: api/Logs
        [HttpGet]
        public async Task<ActionResult<IEnumerable<AuditLog>>> GetAuditLogs()
        {
            return await this.TryToRun<IEnumerable<AuditLog>>(async () =>
            {
                var logs = await _context.AuditLogs
                    .OrderByDescending(l => l.Timestamp)
                    .ToListAsync();

                return Ok(logs);
            });
        }
    }
}