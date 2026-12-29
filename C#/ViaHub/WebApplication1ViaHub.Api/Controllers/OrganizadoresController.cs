using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Data.SqlClient;
using System.Security.Claims;
using WebApplication1ViaHub.Api.DTOs;
using WebApplication1ViaHub.Api.Interfaces;


namespace WebApplication1ViaHub.Api.Controllers
{
    [ApiController]
    [Route("api/organizadores")]
    public class OrganizadoresController : ControllerBase
    {
        private readonly IOrganizadorService _organizadorService;

        public OrganizadoresController(
            IOrganizadorService organizadorService)
        {
            _organizadorService = organizadorService;
        }

        [HttpPost]
        public IActionResult Cadastrar([FromBody] CadastroOrganizadorDto dados)
        { 
            try
            {

                bool cadastrado = _organizadorService.Cadastrar(dados);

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
            var idOrganizador = _organizadorService.Autenticar(dados);

            if (idOrganizador is null)
            {
                return Unauthorized("E-mail ou senha inválida");
            }

            var identificador = new Claim(
                ClaimTypes.NameIdentifier,
                idOrganizador.Value.ToString()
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
