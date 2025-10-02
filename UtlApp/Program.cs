using System.Data;
using Microsoft.Data.SqlClient;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();

builder.Services.AddTransient<SqlConnection>(
    sp => new SqlConnection(builder.Configuration.GetConnectionString("DefaultConnection"))
);

builder.Services.AddCors(options =>
{
    options.AddPolicy("AllowAll", policy =>
    {
        policy.AllowAnyOrigin()
              .AllowAnyMethod()
              .AllowAnyHeader();
    });
});

var app = builder.Build();

// --- Configuración del Pipeline HTTP ---
if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.UseHttpsRedirection();
app.UseCors("AllowAll");

// --- Endpoints CRUD usando solo procedimientos almacenados ---

app.MapPost("/api/modelos", async (ModeloRegistro modelo, SqlConnection connection) =>
{
    await connection.OpenAsync();
    using var cmd = new SqlCommand("sp_CrearModelo", connection)
    {
        CommandType = CommandType.StoredProcedure
    };
    cmd.Parameters.AddWithValue("@Nombre", modelo.Nombre);
    cmd.Parameters.AddWithValue("@Fabricante", modelo.Fabricante);
    cmd.Parameters.AddWithValue("@Categoria", modelo.Categoria);
    cmd.Parameters.AddWithValue("@Precio", modelo.Precio);
    cmd.Parameters.AddWithValue("@Stock", modelo.Stock);
    cmd.Parameters.AddWithValue("@Activo", modelo.Activo);

    using var reader = await cmd.ExecuteReaderAsync();
    if (await reader.ReadAsync())
    {
        return Results.Created($"/api/modelos/{reader.GetInt32(0)}", new Modelo(
            reader.GetInt32(0),
            reader.GetString(1),
            reader.GetString(2),
            reader.GetString(3),
            reader.GetDecimal(4),
            reader.GetInt32(5),
            reader.GetBoolean(6),
            reader.GetDateTime(7)
        ));
    }
    return Results.Problem("No se pudo crear el modelo.");
});

app.MapGet("/api/modelos", async (SqlConnection connection) =>
{
    await connection.OpenAsync();
    using var cmd = new SqlCommand("sp_LeerTodosModelos", connection)
    {
        CommandType = CommandType.StoredProcedure
    };
    var modelos = new List<Modelo>();
    using var reader = await cmd.ExecuteReaderAsync();
    while (await reader.ReadAsync())
    {
        modelos.Add(new Modelo(
            reader.GetInt32(0),
            reader.GetString(1),
            reader.GetString(2),
            reader.GetString(3),
            reader.GetDecimal(4),
            reader.GetInt32(5),
            reader.GetBoolean(6),
            reader.GetDateTime(7)
        ));
    }
    return Results.Ok(modelos);
});

app.MapGet("/api/modelos/{id:int}", async (int id, SqlConnection connection) =>
{
    await connection.OpenAsync();
    using var cmd = new SqlCommand("sp_LeerModeloPorId", connection)
    {
        CommandType = CommandType.StoredProcedure
    };
    cmd.Parameters.AddWithValue("@Id", id);

    using var reader = await cmd.ExecuteReaderAsync();
    if (await reader.ReadAsync())
    {
        return Results.Ok(new Modelo(
            reader.GetInt32(0),
            reader.GetString(1),
            reader.GetString(2),
            reader.GetString(3),
            reader.GetDecimal(4),
            reader.GetInt32(5),
            reader.GetBoolean(6),
            reader.GetDateTime(7)
        ));
    }
    return Results.NotFound($"Modelo con ID {id} no encontrado.");
});

app.MapPut("/api/modelos/{id:int}", async (int id, ModeloRegistro modelo, SqlConnection connection) =>
{
    await connection.OpenAsync();
    using var cmd = new SqlCommand("sp_ActualizarModelo", connection)
    {
        CommandType = CommandType.StoredProcedure
    };
    cmd.Parameters.AddWithValue("@Id", id);
    cmd.Parameters.AddWithValue("@Nombre", modelo.Nombre);
    cmd.Parameters.AddWithValue("@Fabricante", modelo.Fabricante);
    cmd.Parameters.AddWithValue("@Categoria", modelo.Categoria);
    cmd.Parameters.AddWithValue("@Precio", modelo.Precio);
    cmd.Parameters.AddWithValue("@Stock", modelo.Stock);
    cmd.Parameters.AddWithValue("@Activo", modelo.Activo);

    int rowsAffected = await cmd.ExecuteNonQueryAsync();
    return rowsAffected > 0 ? Results.NoContent() : Results.NotFound($"Modelo con ID {id} no encontrado.");
});

app.MapDelete("/api/modelos/{id:int}", async (int id, SqlConnection connection) =>
{
    await connection.OpenAsync();
    using var cmd = new SqlCommand("sp_EliminarModelo", connection)
    {
        CommandType = CommandType.StoredProcedure
    };
    cmd.Parameters.AddWithValue("@Id", id);

    int rowsAffected = await cmd.ExecuteNonQueryAsync();
    return rowsAffected > 0 ? Results.NoContent() : Results.NotFound($"Modelo con ID {id} no encontrado.");
});

app.Run();

// --- Records ---
record ModeloRegistro(string Nombre, string Fabricante, string Categoria, decimal Precio, int Stock, bool Activo);
record Modelo(int Id, string Nombre, string Fabricante, string Categoria, decimal Precio, int Stock, bool Activo, DateTime UltimaActualizacion);