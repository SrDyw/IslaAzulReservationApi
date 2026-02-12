using IslaAzulReservationApi.Data;
using IslaAzulReservationApi.Data.Models;
using IslaAzulReservationApi.Extensions;
using IslaAzulReservationApi.Libs;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace IslaAzulReservationApi.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    public class ClientController(AppDbContext context, ILogger<ClientController> logger) : ControllerBase
    {
        private readonly AppDbContext _context = context;
        private readonly ILogger _logger = logger;

        [HttpGet]
        public async Task<ActionResult<IEnumerable<Client>>> GetClients(string? name = null, string? lastnames = null, string? ci = null, string? phoneNumber = null)
        {
            return await this.TryToRun<IEnumerable<Client>>(async () =>
            {
                var query = _context.Clients.AsQueryable();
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
                _logger.LogInformation("Clients retrieved successfully");
                return Ok(data);
            });
        }

        [HttpGet("{id}")]
        public async Task<ActionResult<Client>> GetById(int id)
        {
            return await this.TryToRun<Client>(async () =>
            {
                var data = await _context.Clients.FirstAsync(x => x.Id == id);
                return Ok(data);
            });
        }

        [HttpPost]
        public async Task<ActionResult<Client>> Create(Client client)
        {
            return await this.TryToRun<Client>(async () =>
            {
                if (Utils.IsValidPhoneNumber(client.PhoneNumber) == false)
                {
                    return BadRequest("Invalid phone");
                }

                _context.Add(client);
                await _context.SaveChangesAsync();

                return CreatedAtAction(nameof(GetById), new { id = client.Id }, client);
            });
        }

        [HttpPut("{id}")]
        [ProducesResponseType(204)]
        [ProducesResponseType(404)]
        public async Task<ActionResult<Client>> Update(int id, Client client)
        {
            return await this.TryToRun<Client>(async () =>
            {
                if (id != client.Id)
                {
                    return NotFound("Client ID does not match");
                }

                if (Utils.IsValidPhoneNumber(client.PhoneNumber) == false)
                {
                    return BadRequest("Invalid phone");
                }

                _context.Entry(client).State = EntityState.Modified;
                await _context.SaveChangesAsync();

                return Ok(client);
            });
        }

        [HttpDelete("{id}")]
        [ProducesResponseType(204)]
        [ProducesResponseType(404)]
        public async Task<ActionResult<Client>> Delete(int id)
        {
            return await this.TryToRun<Client>(async () =>
            {
                var client = await _context.Clients.FirstOrDefaultAsync(x => x.Id == id);
                if (client == null)
                {
                    return NotFound("Client not found");
                }

                var hasActiveReservations = await _context.Reservations
                    .AnyAsync(x => x.ClientId == client.Id && !x.IsCancelled);

                if (hasActiveReservations)
                {
                    return BadRequest("Cannot delete client - there are active reservations");
                }

                _context.Remove(client);
                await _context.SaveChangesAsync();

                _logger.LogInformation($"Client with ID {id} deleted successfully");
                return NoContent();
            });
        }
    }
}