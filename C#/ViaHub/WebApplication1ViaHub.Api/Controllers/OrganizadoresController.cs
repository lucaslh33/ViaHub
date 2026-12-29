using Microsoft.AspNetCore.Mvc;
using WebApplication1ViaHub.Api.DTOs;
using Microsoft.AspNetCore.Identity;
using WebApplication1ViaHub.Api.Models;
using Microsoft.Data.SqlClient;
using System.Security.Claims;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authorization;
using WebApplication1ViaHub.Api.Interfaces;

namespace WebApplication1ViaHub.Api.Controllers
{
    [ApiController]
    [Route("api/organizadores")]
    public class OrganizadoresController : ControllerBase
    {
        private readonly IOrganizadorRepository _organizadorRepository;
        public OrganizadoresController(IOrganizadorRepository organizadorRepository)
        {
            _organizadorRepository = organizadorRepository;
        }

        [HttpPost]
        public IActionResult Cadastrar([FromBody] CadastroOrganizadorDto dados)
        {
            var organizador = new Organizador
            {
                Nome = dados.Nome,
                Email = dados.Email
            };

            var hasher = new PasswordHasher<Organizador>();
            organizador.SenhaHash = hasher.HashPassword(organizador, dados.Senha);
            try
            {

                bool cadastrado = _organizadorRepository.Cadastrar(organizador);

                if (!cadastrado)
                {
                    return Conflict("E-mail já cadastrado");
                }

                return Ok(new { mensagem = "Organizador cadastrado!" });
            }
            catch (SqlException)
            {
                return StatusCode(500, "Não foi possível cadastrar o Organizador");
            }
        }
        [HttpPost("login")]
        public async Task<IActionResult> Login([FromBody] LoginOrganizadorDto dados)
        {
            var organizador = _organizadorRepository.BuscarPorEmail(dados.Email);

            if (organizador is null)
            {
                return Unauthorized("E-mail ou senha inválidos");
            }

            var hasher = new PasswordHasher<Organizador>();

            var resultado = hasher.VerifyHashedPassword(
                organizador,
                organizador.SenhaHash,
                dados.Senha
                );

            if (resultado == PasswordVerificationResult.Failed)
            {
                return Unauthorized("E-mail ou senha inválidos");
            }

            var identificador = new Claim(
                ClaimTypes.NameIdentifier,
                organizador.IdOrganizador.ToString()
            );

            var identidade = new ClaimsIdentity(
                new[] { identificador },
                CookieAuthenticationDefaults.AuthenticationScheme
            );

            await HttpContext.SignInAsync(
                CookieAuthenticationDefaults.AuthenticationScheme,
                new ClaimsPrincipal(identidade)
            );
            return Ok("Login realizado");
        }

        [Authorize]
        [HttpGet("me")]
        public IActionResult Me()
        {
            var IdOrganizador = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;

            return Ok(new {mensagem = "Sessão reconhecida.", IdOrganizador});
        }

        [Authorize]
        [HttpPost("logout")]
        public async Task<IActionResult> Logout() 
        {
            await HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
            return NoContent();
        }
        
    }
}
