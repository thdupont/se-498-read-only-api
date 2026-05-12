using Microsoft.AspNetCore.Authentication;
using Microsoft.EntityFrameworkCore;
using Microsoft.OpenApi;
using PokeApi.Auth;
using PokeApi.Data;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddDbContext<PokeDbContext>(options =>
    options.UseNpgsql(builder.Configuration.GetConnectionString("Postgres")));

builder.Services
    .AddAuthentication(StaticBearerAuthHandler.SchemeName)
    .AddScheme<AuthenticationSchemeOptions, StaticBearerAuthHandler>(
        StaticBearerAuthHandler.SchemeName, _ => { });
builder.Services.AddAuthorization();

builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(options =>
{
    options.SwaggerDoc("v1", new OpenApiInfo
    {
        Title = "Pokémon Type API",
        Version = "v1",
        Description = "Returns the type(s) of an original-151 Pokémon by name or Pokédex ID.",
    });

    options.AddSecurityDefinition("Bearer", new OpenApiSecurityScheme
    {
        Name = "Authorization",
        Type = SecuritySchemeType.Http,
        Scheme = "bearer",
        BearerFormat = "Opaque",
        In = ParameterLocation.Header,
        Description = "Paste the static bearer token. The shipped value is \"Password1\".",
    });

    options.AddSecurityRequirement(document => new OpenApiSecurityRequirement
    {
        [new OpenApiSecuritySchemeReference("Bearer", document)] = new List<string>(),
    });
});

var app = builder.Build();

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI(options => options.SwaggerEndpoint("/swagger/v1/swagger.json", "Pokémon Type API v1"));
}

app.UseAuthentication();
app.UseAuthorization();

app.MapGet("/health", () => Results.Ok(new { status = "ok" }))
    .AllowAnonymous()
    .WithTags("Diagnostics");

app.MapGet("/pokemon/{idOrName}", async (string idOrName, PokeDbContext db) =>
{
    Pokemon? entity;
    if (int.TryParse(idOrName, out var id))
    {
        entity = await db.Pokemon.AsNoTracking().FirstOrDefaultAsync(p => p.Id == id);
    }
    else
    {
        var normalized = idOrName.ToLower();
        entity = await db.Pokemon.AsNoTracking().FirstOrDefaultAsync(p => p.Name.ToLower() == normalized);
    }

    if (entity is null)
    {
        return Results.NotFound(new { error = $"Pokemon '{idOrName}' not found." });
    }

    var types = entity.Type2 is null
        ? new[] { entity.Type1 }
        : new[] { entity.Type1, entity.Type2 };

    return Results.Ok(new
    {
        id = entity.Id,
        name = entity.Name,
        types,
    });
})
.RequireAuthorization()
.WithTags("Pokemon")
.WithSummary("Get a Pokémon's type(s) by Pokédex ID or name.");

app.Run();
