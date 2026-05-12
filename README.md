# PokeApi

A small .NET 10 Web API that returns the type(s) of an original-151 Pokémon by Pokédex ID or name. It runs in a container alongside a preseeded Postgres database, is gated by a static bearer token, and ships with Swagger UI for interactive exploration.

## Endpoints

| Method | Path | Auth | Description |
| --- | --- | --- | --- |
| `GET` | `/pokemon/{idOrName}` | Bearer | Returns `{ id, name, types: [...] }`. `idOrName` is an integer (`/pokemon/25`) or a case-insensitive name (`/pokemon/charizard`). |
| `GET` | `/health` | none | Liveness check. |
| `GET` | `/swagger` | none | Swagger UI. |

The bearer token shipped with the project is **`Password1`**. Every request to `/pokemon/...` must carry `Authorization: Bearer Password1` or it returns `401 Unauthorized`.

## Run it with Docker

```bash
docker compose up --build
```

Once the API container reports `Application started.` (it waits for Postgres's `pg_isready` health check to pass first), the service is reachable on `http://localhost:8080`.

```bash
# preseeded data — should return Pikachu / Electric
curl -H 'Authorization: Bearer Password1' http://localhost:8080/pokemon/25

# case-insensitive name lookup
curl -H 'Authorization: Bearer Password1' http://localhost:8080/pokemon/charizard
# → {"id":6,"name":"Charizard","types":["Fire","Flying"]}
```

Tear down (and drop the seeded volume if you want a clean reseed next time):

```bash
docker compose down            # stop containers, keep data
docker compose down --volumes  # also delete the Postgres data volume
```

## Run it with Podman

The compose file is plain Compose v3 and works with Podman's compose support. Two equivalent options:

**Podman v4+ with the built-in compose subcommand:**

```bash
podman compose up --build
```

**Older Podman, via the `podman-compose` shim** (install once with `pip install podman-compose` or your distro's package manager):

```bash
podman-compose up --build
```

If your Podman setup runs rootless and you hit a bind-mount permission error on `./db/init`, relabel the directory for SELinux:

```bash
chcon -Rt container_file_t db/init
```

Everything else — endpoints, ports, the bearer token — is identical to the Docker flow.

## Use Swagger UI in a browser

Open <http://localhost:8080/swagger>. You'll see the Pokémon Type API with one operation.

1. Click the **Authorize** button (padlock icon, top right).
2. Paste `Password1` into the **Value** field. *Do not* prepend `Bearer ` — Swagger adds the scheme prefix itself.
3. Click **Authorize**, then **Close**.
4. Expand `GET /pokemon/{idOrName}`, click **Try it out**, type an id (e.g. `150`) or name (e.g. `mewtwo`), and **Execute**.

The "Curl" panel that Swagger shows will include the `Authorization: Bearer Password1` header — handy if you want to copy the exact request.

## Consume it from another .NET application

The API is plain JSON over HTTP with a bearer header, so any `HttpClient` works. The cleanest pattern in a modern .NET app is to register a typed `HttpClient` with the token preconfigured.

### `Program.cs` (the consumer app)

```csharp
using System.Net.Http.Headers;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddHttpClient<PokeApiClient>(client =>
{
    client.BaseAddress = new Uri(builder.Configuration["PokeApi:BaseUrl"]!);
    client.DefaultRequestHeaders.Authorization =
        new AuthenticationHeaderValue("Bearer", builder.Configuration["PokeApi:Token"]!);
});

var app = builder.Build();

app.MapGet("/lookup/{idOrName}", async (string idOrName, PokeApiClient poke) =>
{
    var result = await poke.GetTypesAsync(idOrName);
    return result is null ? Results.NotFound() : Results.Ok(result);
});

app.Run();
```

### `PokeApiClient.cs`

```csharp
using System.Net;
using System.Net.Http.Json;

public sealed class PokeApiClient(HttpClient http)
{
    public async Task<PokemonTypes?> GetTypesAsync(string idOrName, CancellationToken ct = default)
    {
        using var response = await http.GetAsync($"pokemon/{Uri.EscapeDataString(idOrName)}", ct);
        if (response.StatusCode == HttpStatusCode.NotFound) return null;
        response.EnsureSuccessStatusCode();
        return await response.Content.ReadFromJsonAsync<PokemonTypes>(cancellationToken: ct);
    }
}

public record PokemonTypes(int Id, string Name, string[] Types);
```

### `appsettings.json` (the consumer app)

```json
{
  "PokeApi": {
    "BaseUrl": "http://localhost:8080/",
    "Token": "Password1"
  }
}
```

Notes:
- `AddHttpClient<T>` puts the `HttpClient` behind `IHttpClientFactory`, which handles socket reuse and DNS refresh for you — don't `new` up a fresh `HttpClient` per call.
- The bearer header is attached as a `DefaultRequestHeaders` value, so every request the typed client makes carries the token automatically.
- The base URL has a trailing slash and request paths have no leading slash on purpose; that's the combination that makes relative URIs compose correctly under `HttpClient`.
- Keep the token out of source control in real deployments — pass it through environment variables (`PokeApi__Token`) or a secret store.

A one-off console version is the same shape minus the DI wiring:

```csharp
using var http = new HttpClient { BaseAddress = new Uri("http://localhost:8080/") };
http.DefaultRequestHeaders.Authorization = new("Bearer", "Password1");

var result = await http.GetFromJsonAsync<PokemonTypes>("pokemon/charizard");
Console.WriteLine($"{result!.Name}: {string.Join(", ", result.Types)}");
```
