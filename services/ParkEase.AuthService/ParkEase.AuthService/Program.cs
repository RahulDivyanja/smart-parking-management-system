using ParkEase.AuthService.Extensions;
using ParkEase.AuthService.Middleware;

var builder = WebApplication.CreateBuilder(args);

// ─── Service Registration ───────────────────────────────────────────────────

builder.Services.AddDatabase(builder.Configuration);
builder.Services.AddIdentityServices();
builder.Services.AddJwtAuthentication(builder.Configuration);
builder.Services.AddApplicationServices();
builder.Services.AddDatabaseSeeder();

builder.Services.AddControllers();
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerWithJwt();

// ─── Build the App ──────────────────────────────────────────────────────────

var app = builder.Build();

// ─── Middleware Pipeline ────────────────────────────────────────────────────

// Centralized exception handling must be first so it catches all errors
app.UseMiddleware<ExceptionHandlingMiddleware>();

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI(c =>
    {
        c.SwaggerEndpoint("/swagger/v1/swagger.json", "ParkEase Auth Service v1");
        c.RoutePrefix = "swagger";
        c.DisplayRequestDuration();
    });
}

app.UseHttpsRedirection();

app.UseAuthentication();
app.UseAuthorization();

app.MapControllers();

app.Run();

// Make Program class accessible for integration testing
public partial class Program { }