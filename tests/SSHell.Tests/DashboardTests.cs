using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using SSHell.UI.Data;
using SSHell.UI.Services;

namespace SSHell.Tests;

public class DashboardTests
{
    [Fact]
    public void MissingDatabaseReturnsUnknownLocation()
    {
        var locator = new IpLocator(Path.GetRandomFileName());
        Assert.Equal("Unknown", locator.Lookup("192.0.2.1").CountryCode);
    }

    [Theory]
    [InlineData("0.0.0.9", "Unknown")]
    [InlineData("0.0.0.10", "AA")]
    [InlineData("0.0.0.20", "AA")]
    [InlineData("0.0.0.21", "Unknown")]
    [InlineData("255.255.255.255", "BB")]
    public void LookupIncludesBothRangeBoundaries(string ip, string expected)
    {
        var path = Path.GetTempFileName();
        try
        {
            File.WriteAllText(path, "10,20,AA,Example,Region,City,1.5,2.5\n4294967294,4294967295,BB,Other,Region,City,3,4\n");
            var locator = new IpLocator(path);
            Assert.Equal(expected, locator.Lookup(ip).CountryCode);
        }
        finally
        {
            File.Delete(path);
        }
    }

    [Fact]
    public async Task MigrationsCreateAnEmptySessionTable()
    {
        await using var connection = new SqliteConnection("Data Source=:memory:");
        await connection.OpenAsync();
        var options = new DbContextOptionsBuilder<AppDbContext>().UseSqlite(connection).Options;
        await using var db = new AppDbContext(options);
        await db.Database.MigrateAsync();
        Assert.Empty(await db.AttackSessions.ToListAsync());
    }
}
