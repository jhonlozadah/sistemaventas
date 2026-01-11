using Inventario.Filters;
using Inventario.Models;
using Inventario.Services;
using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);
builder.Configuration
    .AddJsonFile("appsettings.json", optional: false)
    .AddJsonFile($"appsettings.{builder.Environment.EnvironmentName}.json", optional: true)
    .AddEnvironmentVariables();

builder.Services.AddDbContext<InventarioContext>(options =>
    options.UseSqlServer(builder.Configuration.GetConnectionString("InventarioDB")));

builder.Services.AddScoped<BitacoraService>();

builder.Services.AddScoped<AdminDataFilter>();

builder.Services.AddDistributedMemoryCache();

// Valor por defecto
int sessionMinutes = 30;

try
{
    using var temp = builder.Services.BuildServiceProvider().CreateScope();
    var ctx = temp.ServiceProvider.GetRequiredService<InventarioContext>();

    var cfg = ctx.Configuracion.FirstOrDefault(c => c.NombreParametro == "SesionTimeout");

    if (cfg != null && int.TryParse(cfg.Valor, out int minutos)
        && minutos > 0 && minutos <= 1440)
    {
        sessionMinutes = minutos;
    }
}
catch
{

}

builder.Services.AddSession(options =>
{
    options.IdleTimeout = TimeSpan.FromMinutes(sessionMinutes);
    options.Cookie.HttpOnly = true;
    options.Cookie.IsEssential = true;
});

builder.Services.AddControllersWithViews(options =>
{
    options.Filters.Add<AdminDataFilter>();  
});
var app = builder.Build();

app.UseHttpsRedirection();
app.UseStaticFiles();

app.UseRouting();

app.UseSession();

app.UseAuthorization();
app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Login}/{action=Index}/{id?}");

app.Run();
