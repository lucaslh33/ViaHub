using Microsoft.AspNetCore.Mvc;
using WebApplication1ViaHub.Api.DTOs;
using Microsoft.AspNetCore.Identity;
using WebApplication1ViaHub.Api.Models;
using WebApplication1ViaHub.Api.Data;
using System.Data;
using Microsoft.Data.SqlClient;
using Microsoft.IdentityModel.Tokens;
using System.Diagnostics.Eventing.Reader;
using Microsoft.VisualBasic;
using System.Security.Claims;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authorization;


namespace WebApplication1ViaHub.Api.Controllers
{
    [ApiController]
    [Route("api/organizadores")]
    public class OrganizadoresController : ControllerBase
    {
        private readonly Conexao _conexao;
        public OrganizadoresController(Conexao conexao)
        {
            _conexao = conexao;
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
                
            
                using (var conexao = _conexao.CriarConexao())
                {
                    using (var comando = conexao.CreateCommand())
                    {
                        comando.CommandText = "INSERT INTO tblorganizador (nome, email, senha) VALUES (@nome, @email, @senha)";

                        comando.Parameters.Add("@nome", SqlDbType.VarChar, 100).Value = organizador.Nome;
                        comando.Parameters.Add("@email", SqlDbType.VarChar, 100).Value = organizador.Email;
                        comando.Parameters.Add("@senha", SqlDbType.VarChar, 255).Value = organizador.SenhaHash;

                        conexao.Open();
                        comando.ExecuteNonQuery();
                    }
                }

            
                return Ok(new { mensagem = "Organizador cadastrado!" });
            }
            
            catch (SqlException ex)
            {

                if (ex.Number == 2601 || ex.Number == 2627)
                {
                    return Conflict("E-mail já cadastrado");
                }
                return StatusCode(500, "Não foi possível cadastrar o Organizador!");
            }
        }
        [HttpPost("login")]
        public async Task<IActionResult> Login([FromBody] LoginOrganizadorDto dados)
        {
            using (var conexao = _conexao.CriarConexao())
            {
                using (var comando = conexao.CreateCommand())
                {
                    comando.CommandText = "SELECT id_organizador, email, senha FROM tblorganizador WHERE (email = @email)";


                    comando.Parameters.Add("@email", SqlDbType.VarChar, 100).Value = dados.Email;

                    conexao.Open();
                    using var leitor = comando.ExecuteReader();

                    if (!leitor.Read())
                    {
                        return Unauthorized ("E-mail ou senha inválidos");
                    }
                    var hashSalvo = leitor.GetString(leitor.GetOrdinal("senha"));

                    var organizador = new Organizador
                    {
                        Email = dados.Email,
                        SenhaHash = hashSalvo,
                        IdOrganizador = leitor.GetInt32(leitor.GetOrdinal("id_organizador"))
                    };
                    
                    var hasher = new PasswordHasher<Organizador>();

                    var resultado = hasher.VerifyHashedPassword(
                        organizador,
                        organizador.SenhaHash,
                        dados.Senha
                    );
                    Console.WriteLine(resultado);

                    if (resultado == PasswordVerificationResult.Failed)
                    {
                        return Unauthorized ("E-mail ou senha inválidos");
                    }

                    var identificador = new Claim(
                        ClaimTypes.NameIdentifier,
                        organizador.IdOrganizador.ToString()
                    );
                    var identidade = new ClaimsIdentity(
                        new[] {identificador},
                        CookieAuthenticationDefaults.AuthenticationScheme
                    );
                    await HttpContext.SignInAsync(
                        CookieAuthenticationDefaults.AuthenticationScheme,
                        new ClaimsPrincipal(identidade)
                    );
                    
                }
            }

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
