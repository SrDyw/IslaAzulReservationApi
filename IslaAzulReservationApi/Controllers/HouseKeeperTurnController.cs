using IslaAzulReservationApi.Data;
using IslaAzulReservationApi.Data.Models;
using IslaAzulReservationApi.Extensions;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace IslaAzulReservationApi.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    public class HouseKeeperTurnsController(AppDbContext context, ILogger<HouseKeeperTurnsController> logger) : ControllerBase
    {
        private readonly AppDbContext _context = context;
        private readonly ILogger _logger = logger;

        private readonly string[] ValidTurns = { "morning", "afternoon", "evening" };

        // GET: api/HouseKeeperTurns/5/10 (HouseKeeperId/RoomId)
        [HttpGet("{houseKeeperId}/{roomId}")]
        public async Task<ActionResult<HouseKeeperTurn>> GetById(int houseKeeperId, int roomId)
        {
            return await this.TryToRun<HouseKeeperTurn>(async () =>
            {
                var data = await _context.HouseKeeperTurns
                    .FirstOrDefaultAsync(x => x.HouseKeeperId == houseKeeperId && x.RoomId == roomId);

                if (data == null)
                {
                    return NotFound("House keeper turn not found");
                }

                return Ok(data);
            });
        }

        // GET: api/HouseKeeperTurns/housekeeper/5
        [HttpGet("housekeeper/{houseKeeperId}")]
        public async Task<ActionResult<IEnumerable<HouseKeeperTurn>>> GetByHouseKeeperId(int houseKeeperId)
        {
            return await this.TryToRun<IEnumerable<HouseKeeperTurn>>(async () =>
            {
                var data = await _context.HouseKeeperTurns
                    .Where(x => x.HouseKeeperId == houseKeeperId)
                    .ToListAsync();

                if (data == null || !data.Any())
                {
                    return NotFound("No turns found for this housekeeper");
                }

                return Ok(data);
            });
        }

        // GET: api/HouseKeeperTurns/room/5
        [HttpGet("room/{roomId}")]
        public async Task<ActionResult<IEnumerable<HouseKeeperTurn>>> GetByRoomId(int roomId)
        {
            return await this.TryToRun<IEnumerable<HouseKeeperTurn>>(async () =>
            {
                var data = await _context.HouseKeeperTurns
                    .Where(x => x.RoomId == roomId)
                    .ToListAsync();

                if (data == null || !data.Any())
                {
                    return NotFound("No turns found for this room");
                }

                return Ok(data);
            });
        }



        // POST: api/HouseKeeperTurns
        [HttpPost]
        public async Task<ActionResult<HouseKeeperTurn>> Create(HouseKeeperTurn houseKeeperTurn)
        {
            return await this.TryToRun<HouseKeeperTurn>(async () =>
            {
                // Validar que el turno sea válido
                if (!IsValidTurn(houseKeeperTurn.Turn))
                {
                    return BadRequest($"Invalid turn value. Valid values are: {string.Join(", ", ValidTurns)}");
                }

                // Validar que el housekeeper exista
                var houseKeeperExists = await _context.HouseKeepers
                    .AnyAsync(h => h.Id == houseKeeperTurn.HouseKeeperId);

                if (!houseKeeperExists)
                {
                    return NotFound($"HouseKeeper with ID {houseKeeperTurn.HouseKeeperId} not found");
                }

                // Validar que la habitación exista
                var roomExists = await _context.Rooms
                    .AnyAsync(r => r.Id == houseKeeperTurn.RoomId);

                if (!roomExists)
                {
                    return NotFound($"Room with ID {houseKeeperTurn.RoomId} not found");
                }

                // Validar que no exista ya este turno asignado
                var turnExists = await _context.HouseKeeperTurns
                    .AnyAsync(ht => ht.HouseKeeperId == houseKeeperTurn.HouseKeeperId &&
                                    ht.RoomId == houseKeeperTurn.RoomId &&
                                    ht.Turn.ToLower() == houseKeeperTurn.Turn.ToLower());

                var otherHasThisTurn = await _context.HouseKeeperTurns
                  .Where(x => x.RoomId == houseKeeperTurn.RoomId && x.HouseKeeperId != houseKeeperTurn.Id && x.Turn == houseKeeperTurn.Turn)
                  .ToListAsync();

                if (turnExists)
                {
                    return Conflict("This turn is already assigned to the housekeeper for this room");
                }

                if (otherHasThisTurn.Count > 0)
                {
                    return Conflict("This turn is already assigned to another housekeeper");
                }

                // Validar que el housekeeper no tenga otro turno en la misma habitación en el mismo horario
                var conflictingTurn = await _context.HouseKeeperTurns
                    .AnyAsync(ht => ht.HouseKeeperId == houseKeeperTurn.HouseKeeperId &&
                                    ht.Turn.ToLower() == houseKeeperTurn.Turn.ToLower());

                if (conflictingTurn)
                {
                    return BadRequest("Housekeeper already has a turn assigned at this time");
                }

                _context.HouseKeeperTurns.Add(houseKeeperTurn);
                await _context.SaveChangesAsync();

                _logger.LogInformation($"HouseKeeperTurn created: HouseKeeperId={houseKeeperTurn.HouseKeeperId}, RoomId={houseKeeperTurn.RoomId}, Turn={houseKeeperTurn.Turn}");

                return CreatedAtAction(nameof(GetById),
                    new { houseKeeperId = houseKeeperTurn.HouseKeeperId, roomId = houseKeeperTurn.RoomId },
                    houseKeeperTurn);
            });
        }

        // PUT: api/HouseKeeperTurns/5/10 (HouseKeeperId/RoomId)
        [HttpPut("{houseKeeperId}/{roomId}")]
        public async Task<ActionResult<HouseKeeperTurn>> Update(int houseKeeperId, int roomId, HouseKeeperTurn houseKeeperTurn)
        {
            return await this.TryToRun<HouseKeeperTurn>(async () =>
            {
                if (houseKeeperId != houseKeeperTurn.HouseKeeperId || roomId != houseKeeperTurn.RoomId)
                {
                    return BadRequest("IDs in URL do not match IDs in the body");
                }

                // Validar que el turno sea válido
                if (!IsValidTurn(houseKeeperTurn.Turn))
                {
                    return BadRequest($"Invalid turn value. Valid values are: {string.Join(", ", ValidTurns)}");
                }

                // Verificar si el turno existe
                var existingTurn = await _context.HouseKeeperTurns
                    .FirstOrDefaultAsync(ht => ht.HouseKeeperId == houseKeeperId && ht.RoomId == roomId);


                if (existingTurn == null)
                {
                    return NotFound("HouseKeeperTurn not found");
                }

                var otherHasThisTurn = await _context.HouseKeeperTurns
                    .AnyAsync(x => x.RoomId == roomId && x.HouseKeeperId != houseKeeperId && x.Turn == houseKeeperTurn.Turn);
                if (otherHasThisTurn)
                {
                    return BadRequest("This turn for this rooms is already taken");
                }

                // Actualizar solo el turno (ya que HouseKeeperId y RoomId son parte de la clave)
                existingTurn.Turn = houseKeeperTurn.Turn;

                try
                {
                    await _context.SaveChangesAsync();
                }
                catch (DbUpdateConcurrencyException)
                {
                    if (!HouseKeeperTurnExists(houseKeeperId, roomId))
                    {
                        return NotFound();
                    }
                    else
                    {
                        throw;
                    }
                }

                _logger.LogInformation($"HouseKeeperTurn updated: HouseKeeperId={houseKeeperId}, RoomId={roomId}, Turn={houseKeeperTurn.Turn}");
                return Ok(existingTurn);
            });
        }

        // DELETE: api/HouseKeeperTurns/5/10 (HouseKeeperId/RoomId)
        [HttpDelete("{houseKeeperId}/{roomId}")]
        public async Task<ActionResult<HouseKeeperTurn>> Delete(int houseKeeperId, int roomId)
        {
            return await this.TryToRun<HouseKeeperTurn>(async () =>
            {
                var houseKeeperTurn = await _context.HouseKeeperTurns
                    .FirstOrDefaultAsync(x => x.HouseKeeperId == houseKeeperId && x.RoomId == roomId);

                if (houseKeeperTurn == null)
                {
                    return NotFound("HouseKeeperTurn not found");
                }

                _context.HouseKeeperTurns.Remove(houseKeeperTurn);
                await _context.SaveChangesAsync();

                _logger.LogInformation($"HouseKeeperTurn deleted: HouseKeeperId={houseKeeperId}, RoomId={roomId}");
                return NoContent();
            });
        }

        // GET: api/HouseKeeperTurns/available?date=2024-01-01&turn=morning
        [HttpGet("available")]
        public async Task<ActionResult<IEnumerable<HouseKeeper>>> GetAvailableHouseKeepers(DateTime date, string turn)
        {
            return await this.TryToRun<IEnumerable<HouseKeeper>>(async () =>
            {
                if (!IsValidTurn(turn))
                {
                    return BadRequest($"Invalid turn value. Valid values are: {string.Join(", ", ValidTurns)}");
                }

                // Obtener housekeepers que no tengan turno asignado en esta fecha y horario
                var housekeepersWithTurn = await _context.HouseKeeperTurns
                    .Where(ht => ht.Turn.ToLower() == turn.ToLower())
                    .Select(ht => ht.HouseKeeperId)
                    .Distinct()
                    .ToListAsync();

                var availableHouseKeepers = await _context.HouseKeepers
                    .Where(h => !housekeepersWithTurn.Contains(h.Id))
                    .ToListAsync();

                return Ok(availableHouseKeepers);
            });
        }

        private bool HouseKeeperTurnExists(int houseKeeperId, int roomId)
        {
            return _context.HouseKeeperTurns
                .Any(e => e.HouseKeeperId == houseKeeperId && e.RoomId == roomId);
        }

        private bool IsValidTurn(string turn)
        {
            return !string.IsNullOrWhiteSpace(turn) &&
                   ValidTurns.Contains(turn.ToLower());
        }
    }
}