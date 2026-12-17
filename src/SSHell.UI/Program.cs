using Microsoft.EntityFrameworkCore;
using MudBlazor.Services;
using SSHell.UI;
using SSHell.UI.Components;
using SSHell.UI.Data;
using SSHell.UI.Services;

var builder = WebApplication.CreateBuilder(args);

// Add services to the container.
builder.Services.AddRazorComponents()
    .AddInteractiveServerComponents();

builder.Services.AddSignalR();
builder.Services.AddSingleton(_ => new IpLocator(Path.Combine(builder.Environment.ContentRootPath, "IP2LOCATION-LITE-DB5.CSV")));
builder.Services.AddMudServices();
builder.Services.AddDbContext<AppDbContext>(options =>
    options.UseSqlite("Data Source=attacks.db"));

var app = builder.Build();

using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
    await db.Database.MigrateAsync();
}

// Configure the HTTP request pipeline.
if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Error", createScopeForErrors: true);
}

app.UseStaticFiles();
app.UseAntiforgery();

app.MapRazorComponents<App>()
   .AddInteractiveServerRenderMode(c => c.DisableWebSocketCompression = true);

app.MapHub<AttackHub>("/attackhub");

app.Run();

