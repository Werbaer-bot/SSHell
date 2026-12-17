using Microsoft.EntityFrameworkCore;
using SSHell.Shared;
using System.Collections.Generic;

namespace SSHell.UI.Data
{

    public class AppDbContext : DbContext
    {
        public AppDbContext(DbContextOptions<AppDbContext> options) : base(options) { }

        public DbSet<AttackSession> AttackSessions => Set<AttackSession>();
    }
}