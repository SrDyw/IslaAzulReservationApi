using IslaAzulReservationApi.Data;
using IslaAzulReservationApi.Data.Models;
using IslaAzulReservationApi.Extensions;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.VisualBasic;

namespace IslaAzulReservationApi.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    public class RoomController(AppDbContext context) : ControllerBase
    {
        private readonly AppDbContext _context = context;
        [HttpGet]
        public async Task<ActionResult<IEnumerable<Room>>> Get(DateTime? startDate = null, DateTime? endDate = null)
        {
            return await this.TryToRun<IEnumerable<Room>>(async () =>
            {
                startDate ??= DateTime.MaxValue;
                endDate ??= DateTime.MinValue;

                var targetCheckIn = startDate.Value.SetToCheckInHour();
                var targetCheckOut = endDate.Value.SetToCheckOutHour();

                var roomsReserved = (await _context.Reservations
                    .Where(existing =>
                            (!existing.IsCancelled || existing.IsClientInHostel) &&
                            targetCheckIn <= existing.CheckOutDate && targetCheckOut >= existing.CheckInDate
                    ).ToListAsync())
                        .Where(x => DateTime.Now < x.CheckInDate.AddDays(1).SetToCheckInHour())
                        .Select(x => x.RoomId);

                var roomsAvailable = await _context.Rooms.Where(x => roomsReserved.Contains(x.Id) == false)
                    .ToListAsync();

                return Ok(roomsAvailable);
            });
        }

        [HttpGet("{id}")]
        public async Task<ActionResult<Room>> GetById(int id)
        {
            return await this.TryToRun<Room>(async () =>
            {
                var data = await _context.Rooms.FirstOrDefaultAsync(x => x.Id == id);
                if (data == null)
                {
                    return NotFound();
                }
                return Ok(data);
            });
        }

        [HttpGet("out/{id}")]
        public async Task<ActionResult<Room>> SetOutOfOrder(int id, bool? state)
        {
            return await this.TryToRun<Room>(async () =>
            {
                var value = state ?? true;
                var targetRoom = await _context.Rooms.FirstOrDefaultAsync(x => x.Id == id);
                if (targetRoom ==  null)
                {
                    return NotFound();
                }
                if (state == true)
                {
                    var hasActiveReservations = await _context.Reservations
                        .AnyAsync(x => x.RoomId == id && x.CheckOutDate > DateTime.Now && !x.IsCancelled);
                    if (hasActiveReservations)
                    {
                        return BadRequest("This room cannot set to out of order if is currently active");
                    }
                }

                targetRoom.IsOutOfService = value;
                _context.Entry(targetRoom).State = EntityState.Modified;
                await _context.SaveChangesAsync();
                return Ok(targetRoom);
            });
        }



        //[HttpPost]
        //public async Task<ActionResult<Room>> Create(Room room)
        //{
        //    return await this.TryToRun<Room>(async () =>
        //    {
        //        _context.Add(room);
        //        await _context.SaveChangesAsync();
        //        return CreatedAtAction(nameof(GetById), new { id = room.Id }, room);
        //    });
        //}
    }
}
