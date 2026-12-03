using FairHire.API.Extensions;
using FairHire.Infrastructure.Data;
using FairHire.Infrastructure.Identity;
using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);

builder.WebHost.ConfigureKestrel(options => options.AddServerHeader = false);
builder.Services.AddApiServices(builder.Configuration, builder.Environment);

var app = builder.Build();

if (app.Environment.IsDevelopment() && app.Configuration.GetValue<bool>("Database:SeedOnStartup"))
{
    await using var scope = app.Services.CreateAsyncScope();
    var dbContext = scope.ServiceProvider.GetRequiredService<FairHireDbContext>();

    await dbContext.Database.MigrateAsync();
    await DatabaseSeeder.SeedAsync(dbContext);
    await IdentitySeeder.SeedAsync(
        app.Services,
        app.Configuration,
        seedDevelopmentAdmin: true);
}

app.UseApiPipeline();

app.Run();

public partial class Program
{
}

