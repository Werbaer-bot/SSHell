using Microsoft.AspNetCore.SignalR;
using SSHell.Shared;
using SSHell.UI.Data;
using SSHell.UI.Services;

namespace SSHell.UI
{
    public class AttackHub(AppDbContext db, IpLocator locator) : Hub
    {
        private readonly AppDbContext _db = db;
        private readonly IpLocator _locator = locator;

        public async Task SendAttack(AttackData attack)
        {
            if (!System.Net.IPAddress.TryParse(attack.Ip, out var address) ||
                address.AddressFamily != System.Net.Sockets.AddressFamily.InterNetwork ||
                attack.Duration < TimeSpan.Zero)
                throw new HubException("Invalid session.");

            var location = _locator.Lookup(address.ToString());

            var session = new AttackSession
            {
                Ip = address.ToString(),
                CountryCode = location.CountryCode,
                Country = location.Country,
                Region = location.Region,
                City = location.City,
                Lat = location.Lat,
                Lon = location.Lon,
                Timestamp = DateTime.UtcNow,
                Duration = attack.Duration
            };

            _db.AttackSessions.Add(session);
            await _db.SaveChangesAsync();

            await Clients.All.SendAsync("ReceiveAttack", session);
        }
    }
}
