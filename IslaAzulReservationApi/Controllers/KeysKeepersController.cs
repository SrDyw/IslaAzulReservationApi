using IslaAzulReservationApi.Data;
using IslaAzulReservationApi.Data.Models;
using IslaAzulReservationApi.Extensions;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace IslaAzulReservationApi.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    public class HouseKeepersController(AppDbContext context, ILogger<HouseKeepersController> logger) : ControllerBase
    {
        private readonly AppDbContext _context = context;
        private readonly ILogger _logger = logger;

        [HttpGet]
        public async Task<ActionResult<IEnumerable<HouseKeeper>>> GetHouseKeepers(
            string? name = null,
            string? lastnames = null,
            string? ci = null,
            string? phoneNumber = null)
        {
            return await this.TryToRun<IEnumerable<HouseKeeper>>(async () =>
            {
                var query = _context.HouseKeepers.AsQueryable();

                if (!string.IsNullOrWhiteSpace(name))
                {
                    query = query.Where(x => x.Name.ToLower().Contains(name.ToLower()));
                }

                if (!string.IsNullOrWhiteSpace(lastnames))
                {
                    query = query.Where(x => x.LastNames.ToLower().Contains(lastnames.ToLower()));
                }

                if (!string.IsNullOrWhiteSpace(ci))
                {
                    query = query.Where(x => x.CI.Contains(ci));
                }

                if (!string.IsNullOrWhiteSpace(phoneNumber))
                {
                    query = query.Where(x => x.PhoneNumber == phoneNumber);
                }

                var data = await query.ToListAsync();
                _logger.LogInformation("HouseKeepers retrieved successfully");
                return Ok(data);
            });
        }

        [HttpGet("{id}")]
        public async Task<ActionResult<HouseKeeper>> GetById(int id)
        {
            return await this.TryToRun<HouseKeeper>(async () =>
            {
                var data = await _context.HouseKeepers.FirstAsync(x => x.Id == id);
                return Ok(data);
            });
        }

        [HttpPost]
        public async Task<ActionResult<HouseKeeper>> Create(HouseKeeper houseKeeper)
        {
            return await this.TryToRun<HouseKeeper>(async () =>
            {
                // Validar que el CI no exista (si deseas unicidad)
                var existingWithCi = await _context.HouseKeepers
                    .AnyAsync(h => h.CI == houseKeeper.CI);

                if (existingWithCi)
                {
                    return BadRequest("A HouseKeeper with this CI already exists");
                }

                _context.Add(houseKeeper);
                await _context.SaveChangesAsync();

                _logger.LogInformation($"HouseKeeper created with ID: {houseKeeper.Id}");
                return CreatedAtAction(nameof(GetById), new { id = houseKeeper.Id }, houseKeeper);
            });
        }

        [HttpPut("{id}")]
        [ProducesResponseType(204)]
        [ProducesResponseType(404)]
        public async Task<ActionResult<HouseKeeper>> Update(int id, HouseKeeper houseKeeper)
        {
            return await this.TryToRun<HouseKeeper>(async () =>
            {
                if (id != houseKeeper.Id)
                {
                    return NotFound("HouseKeeper ID does not match");
                }

                // Validar que el CI no esté siendo usado por otro HouseKeeper
                var ciExists = await _context.HouseKeepers
                    .AnyAsync(h => h.CI == houseKeeper.CI && h.Id != id);

                if (ciExists)
                {
                    return BadRequest("CI is already assigned to another HouseKeeper");
                }

                _context.Entry(houseKeeper).State = EntityState.Modified;
                await _context.SaveChangesAsync();

                _logger.LogInformation($"HouseKeeper with ID: {id} updated successfully");
                return Ok(houseKeeper);
            });
        }

        [HttpDelete("{id}")]
        [ProducesResponseType(204)]
        [ProducesResponseType(404)]
        public async Task<ActionResult<HouseKeeper>> Delete(int id)
        {
            return await this.TryToRun<HouseKeeper>(async () =>
            {
                var houseKeeper = await _context.HouseKeepers
                    .FirstOrDefaultAsync(x => x.Id == id);

                if (houseKeeper == null)
                {
                    return NotFound("HouseKeeper not found");
                }

                // Verificar si tiene turns asignados antes de eliminar
                var hasAssignedTurns = await _context.HouseKeeperTurns
                    .AnyAsync(x => x.HouseKeeperId == id);

                if (hasAssignedTurns)
                {
                    return BadRequest("Cannot delete HouseKeeper - there are assigned turns");
                }

                _context.Remove(houseKeeper);
                await _context.SaveChangesAsync();

                _logger.LogInformation($"HouseKeeper with ID {id} deleted successfully");
                return NoContent();
            });
        }
    }
}