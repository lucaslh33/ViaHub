using WebApplication1ViaHub.Api.Data;
using Microsoft.AspNetCore.Authentication.Cookies;
using WebApplication1ViaHub.Api.Repositories;
using WebApplication1ViaHub.Api.Interfaces;
using Microsoft.AspNetCore.Identity;
using WebApplication1ViaHub.Api.Models;
using WebApplication1ViaHub.Api.Services;

var builder = WebApplication.CreateBuilder(args);

// Add services to the container.

builder.Services.AddControllers();
builder.Services.AddAuthentication(CookieAuthenticationDefaults.AuthenticationScheme).AddCookie();
builder.Services.AddScoped<Conexao>();
builder.Services.AddScoped<IViagemRepository, ViagemRepository>();
builder.Services.AddScoped<IReservaRepository, ReservaRepository>();
builder.Services.AddScoped<IOrganizadorRepository, OrganizadorRepository>();
builder.Services.AddScoped<IPasswordHasher<Organizador>, PasswordHasher<Organizador>>();
builder.Services.AddScoped<IOrganizadorService, OrganizadorService>();
// Learn more about configuring OpenAPI at https://aka.ms/aspnet/openapi
builder.Services.AddOpenApi();

var app = builder.Build();

// Configure the HTTP request pipeline.
if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();

    app.MapGet("/teste-banco", async (Conexao fabrica) =>
    {
        await using var conexao = fabrica.CriarConexao();
        await conexao.OpenAsync();

        return Results.Ok(new
        {
            mensagem = "Conexão realizada com sucesso!",
            banco = conexao.Database
        });
    });
}

app.UseHttpsRedirection();

app.UseStaticFiles();

app.UseAuthentication();

app.UseAuthorization();

app.MapControllers();

app.Run();
