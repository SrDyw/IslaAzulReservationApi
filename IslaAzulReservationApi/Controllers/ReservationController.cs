using System.Diagnostics;
using System.Reflection.Metadata.Ecma335;
using System.Runtime.CompilerServices;
using System.Threading.Tasks;
using IslaAzulReservationApi.Data;
using IslaAzulReservationApi.Data.Models;
using IslaAzulReservationApi.Extensions;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace IslaAzulReservationApi.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    public class ReservationController(AppDbContext context, ILogger<ReservationController> logger) : ControllerBase
    {
        private readonly AppDbContext _context = context;
        private readonly ILogger _logger = logger;

        [HttpGet]
        public async Task<ActionResult<IEnumerable<Reservation>>> GetAll(
            DateTime? targetDate = null,
            bool? cancelledState = null)
        {
            return await this.TryToRun<IEnumerable<Reservation>>(async () =>
            {
                var query = _context.Reservations.AsQueryable();

                // Filtro por fecha activa (CheckIn <= fecha <= CheckOut)
                if (targetDate.HasValue)
                {
                    var date = targetDate.Value.Date;
                    var cs = cancelledState ?? false;
                    query = query.Where(r => r.IsCancelled == cs
                                          && r.CheckInDate.Date <= date
                                          && r.CheckOutDate.Date >= date);
                }

                // Filtro opcional por estado de cancelación
                if (cancelledState.HasValue)
                {
                    query = query.Where(r => r.IsCancelled == cancelledState.Value);
                }

                var reservations = await query.ToListAsync();
                _logger.LogInformation("Reservations retrieved. Count: {Count}", reservations.Count);
                return Ok(reservations);
            });
        }

        [HttpGet("{id}")]
        public async Task<ActionResult<Reservation>> GetById(int id)
        {
            return await this.TryToRun<Reservation>(async () =>
            {
                var reservation = await _context.Reservations.FirstOrDefaultAsync(x => x.Id == id);
                if (reservation == null)
                {
                    return NotFound("Reservation not found");
                }
                return Ok(reservation);
            });
        }

        [HttpPost]
        public async Task<ActionResult<Reservation>> Create(Reservation reservation, bool? ignoreDate = null)
        {
            var data = await this.TryToRun<Reservation>(async () =>
            {
                var requestedRoom = await _context.Rooms.FirstOrDefaultAsync(x => x.Id == reservation.RoomId);
                if (requestedRoom == null)
                {
                    return BadRequest("Room not found");
                }

                if (requestedRoom.IsOutOfService)
                {
                    return BadRequest("The requested room is out of service");
                }

                if (reservation.CheckOutDate <= reservation.CheckInDate)
                {
                    return BadRequest("Check-out date must be after check-in date");
                }

                TimeSpan reservationPeriod = reservation.CheckOutDate - reservation.CheckInDate;
                if (reservationPeriod.Days < 2) // tecnicamente son tres dias xd
                {
                    return BadRequest("Minimum reservation period is 3 days");
                }

                var shouldValidateDates = !ignoreDate.HasValue || ignoreDate.Value;
                if (shouldValidateDates && DateTime.Now.Date > reservation.CheckInDate.Date)
                {
                    return BadRequest("Check-in date cannot be in the past");
                }


                var overlappingClientReservations = await _context.Reservations
                    .Where(x => x.ClientId == reservation.ClientId &&
                               !x.IsCancelled &&
                               x.CheckOutDate > reservation.CheckInDate &&
                               x.CheckInDate < reservation.CheckOutDate)
                    .ToListAsync();

                //var data = await _context.Reservations.ToListAsync();

                //var isOverlaping = false;
                //foreach(var d in data)
                //{
                //    if (d.ClientId == reservation.ClientId &&
                //               !d.IsCancelled &&
                //               d.CheckOutDate > reservation.CheckInDate &&
                //               d.CheckInDate < reservation.CheckOutDate)
                //    {
                //        isOverlaping = true;
                //        break;
                //    }
                //}


                if (overlappingClientReservations.Count > 0)
                {
                    return BadRequest("Client already has a reservation during the requested period");
                }


                if (await IsRoomAlreadyReserved(reservation.RoomId, reservation))
                {
                    return BadRequest("The requested room is not available for the selected dates");
                }

                reservation.CheckInDate = reservation.CheckInDate.SetToCheckInHour();
                reservation.CheckOutDate = reservation.CheckOutDate.SetToCheckOutHour();

                _context.Add(reservation);
                await _context.SaveChangesAsync();
                return CreatedAtAction(nameof(GetById), new { id = reservation.Id }, reservation);
            });

            return data;
        }

        [HttpPut("{id}")]
        public async Task<ActionResult<Reservation>> Update(int id, ReservationUpdateDTO updateRequest)
        {
            return await this.TryToRun<Reservation>(async () =>
            {
                var existingReservation = await _context.Reservations.FirstOrDefaultAsync(x => x.Id == id);

                if (existingReservation == null)
                {
                    return NotFound("Reservation not found");
                }

                if (existingReservation.IsCancelled)
                {
                    return BadRequest("The reservation cannot be modified because is already cancelled");
                }

                if (existingReservation.IsClientInHostel)
                {
                    return BadRequest("The reservation cannot be modified because client is already check-in");
                }

                if (DateTime.Now > existingReservation.CheckInDate)
                {
                    return BadRequest("Error: Cannot modify reservation – check-in date has passed");

                }
                TimeSpan diff = updateRequest.CheckOutDate - updateRequest.CheckInDate;
                if (diff.Days < 2)
                {
                    return BadRequest("Minimum reservation period is 3 days");
                }

                var client = await _context.Clients.FirstOrDefaultAsync(x => x.Id == updateRequest.ClientId);
                var requestedRoom = await _context.Rooms.FirstOrDefaultAsync(x => x.Id == updateRequest.RoomId);

                if (client == null)
                {
                    return BadRequest($"Client with ID {updateRequest.ClientId} not found");
                }

                if (requestedRoom == null)
                {
                    return BadRequest("Requested room not found");
                }

                if (requestedRoom.IsOutOfService)
                {
                    return BadRequest("Requested room is out of service");
                }

                if (updateRequest.CheckInDate.Date < DateTime.Now.Date)
                {
                    return BadRequest("Reservation cannot be modified because current date is after check-in date");
                }

                if (updateRequest.CheckOutDate < updateRequest.CheckInDate)
                {
                    return BadRequest("Check-out date must be after check-in date");
                }

                existingReservation.CheckInDate = updateRequest.CheckInDate;
                existingReservation.CheckOutDate = updateRequest.CheckOutDate;

                if (await IsRoomAlreadyReserved(updateRequest.RoomId, existingReservation, existingReservation.Id))
                {
                    return BadRequest($"Room with ID {updateRequest.RoomId} is already reserved for the selected dates");
                }

                existingReservation.ClientId = updateRequest.ClientId;
                existingReservation.RoomId = updateRequest.RoomId;

                _context.Entry(existingReservation).State = EntityState.Modified;
                await _context.SaveChangesAsync();
                return NoContent();
            });
        }

        private async Task<bool> IsRoomAlreadyReserved(int roomId, int reservationToIgnoreId = -1)
        {
            var roomReservations = await _context.Reservations
                .Where(x => x.RoomId == roomId && x.Id != reservationToIgnoreId)
                .ToListAsync();

            bool isReserved = roomReservations.Any(x =>
                !x.IsCancelled &&
                !x.IsClientInHostel &&
                DateTime.Now < x.CheckInDate.AddDays(1).SetToCheckOutHour());

            return isReserved;
        }

        private async Task<bool> IsRoomAlreadyReserved(int roomId, Reservation reservation , int reservationToIgnoreId = -1)
        {
            var roomReservations = await _context.Reservations
                .Where(x => x.RoomId == roomId && x.Id != reservationToIgnoreId)
                .ToListAsync();

            bool isReserved = roomReservations.Any(existing =>
            {
                var isReserved = (!existing.IsCancelled || existing.IsClientInHostel) &&
                reservation.CheckInDate  < existing.CheckOutDate && reservation.CheckOutDate > existing.CheckInDate &&
                DateTime.Now < existing.CheckInDate.AddDays(1).SetToCheckOutHour();

                return isReserved;
            });

            return isReserved;
        }

        [HttpPost("{id}/cancel")]
        public async Task<ActionResult<Reservation>> CancelReservation(int id, CancelReservationDTO cancellationRequest)
        {
            var targetReservation = await _context.Reservations.FirstOrDefaultAsync(x => x.Id == id);

            if (targetReservation == null)
            {
                return NotFound("Reservation not found");
            }

            if (targetReservation.IsCancelled)
            {
                return BadRequest("This reservation is already cancelled");
            }
            if (targetReservation.IsClientInHostel)
            {
                return BadRequest("Cannot cancel reservation - client is already checked in");
            }
            //var limit = targetReservation.CheckInDate.AddDays(1).SetToCheckOutHour();
            //if (DateTime.Now < limit)
            //{
            //    return BadRequest($"This reservation cannot be cancelled before {limit}");
            //}

            targetReservation.CancellationDate = DateTime.Now;
            targetReservation.IsCancelled = true;
            targetReservation.CancellationReason = cancellationRequest.Reason;

            _context.Entry(targetReservation).State = EntityState.Modified;
            await _context.SaveChangesAsync();
            return Ok(targetReservation);
        }

        [HttpGet("{id}/register-client-arrival")]
        public async Task<ActionResult<Reservation>> RegisterClientArrival(int id, bool? state = null)
        {
            return await this.TryToRun<Reservation>(async () =>
            {
                var reservation = await _context.Reservations.FirstOrDefaultAsync(x => x.Id == id);
                if (reservation == null)
                {
                    return NotFound("Reservation not found");
                }

                if (reservation.IsCancelled)
                {
                    return BadRequest("Cannot toggle state - reservation has been canceled");
                }

                if (DateTime.Now < reservation.CheckInDate)
                {
                    return BadRequest("Cannot toggle state in before the reservation start date");
                }

                reservation.IsClientInHostel = state ?? true;
                _context.Entry(reservation).State = EntityState.Modified;
                await _context.SaveChangesAsync();
                return Ok(reservation);
            });
        }

        //[HttpDelete("{id}")]
        //public void Delete(int id)
        //{
        //}
    }
}