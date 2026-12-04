using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Authorization;
using WebApplication1ViaHub.Api.Data;
using WebApplication1ViaHub.Api.DTOs;
using System.Security.Claims;
using WebApplication1ViaHub.Api.Models;
using System.Data;
using Microsoft.IdentityModel.Tokens;

namespace WebApplication1ViaHub.Api.Controllers
{
    [ApiController]
    [Route("api/viagens")]
    [Authorize]
    public class ViagensController : ControllerBase
    {
        private readonly Conexao _conexao;
        public ViagensController (Conexao conexao)
        {
            _conexao = conexao;
        }

        [HttpPost]
        public IActionResult CadastrarViagem([FromBody] CriarViagemDto dados)
        {
            var IdOrganizadorTexto = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
            
            if (!int.TryParse(IdOrganizadorTexto, out int IdOrganizador) || IdOrganizador <= 0)
            {
                return Unauthorized("Não foi possível identificar o organizador.");
            }

            var viagem = new Viagem
            {
                Destino = dados.Destino,
                QuantidadePoltrona = dados.QuantidadePoltrona,
                IdOrganizador = IdOrganizador,
                DataViagem = dados.DataViagem!.Value,
                
            };

            using (var conexao = _conexao.CriarConexao())
            {
                using (var comando = conexao.CreateCommand())
                {
                    comando.CommandText = "INSERT INTO tblviagem (destino, data_viagem, qtde_poltrona, id_organizador, preco_por_pessoa) VALUES (@destino, @data_viagem, @qtde_poltrona, @id_organizador, @preco_por_pessoa)";

                    comando.Parameters.Add("@destino", SqlDbType.VarChar, 100).Value = viagem.Destino;
                    comando.Parameters.Add("@data_viagem", SqlDbType.DateTime2).Value = viagem.DataViagem;
                    comando.Parameters.Add("@qtde_poltrona", SqlDbType.Int).Value = viagem.QuantidadePoltrona;
                    comando.Parameters.Add("@id_organizador", SqlDbType.Int).Value = viagem.IdOrganizador;

                    var parametroPreco = comando.Parameters.Add("@preco_por_pessoa", SqlDbType.Decimal);
                    parametroPreco.Precision = 10;
                    parametroPreco.Scale = 2;
                    parametroPreco.Value = (object?)dados.PrecoPorPessoa ?? DBNull.Value;

                    conexao.Open();
                    comando.ExecuteNonQuery();
                }
            }
            

            return StatusCode(201, new { mensagem = "Viagem cadastrada!"});
        }

        [HttpGet]
        public IActionResult ListarViagens()
        {

            var IdOrganizadorTexto = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;

            if (!int.TryParse(IdOrganizadorTexto, out int IdOrganizador) || IdOrganizador <= 0)
            {
                return Unauthorized("Não foi possível identificar o organizador.");
            }

            var viagens = new List<Viagem>();
            using (var conexao = _conexao.CriarConexao())
            {
                using (var comando = conexao.CreateCommand())
                {
                    comando.CommandText = "SELECT id_viagem, destino, data_viagem, qtde_poltrona, preco_por_pessoa FROM tblviagem WHERE id_organizador = @id_organizador AND status_viagem = 'agendada'";

                    comando.Parameters.Add("@id_organizador", SqlDbType.Int).Value = IdOrganizador;

                    conexao.Open();
                    using var leitor = comando.ExecuteReader();

                    int indicePreco = leitor.GetOrdinal("preco_por_pessoa");

                    while (leitor.Read())
                    {
                        var viagem = new Viagem {
                            IdViagem = leitor.GetInt32(leitor.GetOrdinal("id_viagem")),
                            Destino = leitor.GetString(leitor.GetOrdinal("destino")),
                            DataViagem = leitor.GetDateTime(leitor.GetOrdinal("data_viagem")),
                            QuantidadePoltrona = leitor.GetInt32(leitor.GetOrdinal("qtde_poltrona")),
                            PrecoPorPessoa = leitor.IsDBNull(indicePreco) ? null : leitor.GetDecimal(indicePreco),
                            IdOrganizador = IdOrganizador
                        };

                        viagens.Add(viagem);
                    }
                }
            }

            return Ok(viagens);
        }

        [HttpPatch("{idViagem:int}/cancelar")]
        public IActionResult CancelarViagem(int idViagem)
        {
            var idOrganizadorTexto = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;

            if (!int.TryParse(idOrganizadorTexto, out int idOrganizador) || idOrganizador <= 0)
                return Unauthorized();

            using var conexao = _conexao.CriarConexao();
            {
                using var comando = conexao.CreateCommand();
                {
                    comando.CommandText = """
                        UPDATE dbo.tblviagem
                        SET status_viagem = 'cancelada'
                        WHERE id_viagem = @id_viagem
                            AND id_organizador = @id_organizador
                            AND status_viagem = 'agendada';
                        """;

                    comando.Parameters.Add("@id_viagem", SqlDbType.Int).Value = idViagem;
                    comando.Parameters.Add("@id_organizador", SqlDbType.Int).Value = idOrganizador;

                    conexao.Open();

                    if (comando.ExecuteNonQuery() == 0)
                      return NotFound();

                    return NoContent();
                }
            }
        }

        [HttpPut("{idViagem:int}")]
        public IActionResult EditarViagem(int idViagem, [FromBody] CriarViagemDto dados)
        {
            var idOrganizadorTexto = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;

            if (!int.TryParse(idOrganizadorTexto, out int idOrganizador) || idOrganizador <= 0)
            {
                return Unauthorized();
            }

            using var conexao = _conexao.CriarConexao();
            {
                using var comando = conexao.CreateCommand();
                {
                    comando.CommandText = """
                        UPDATE dbo.tblviagem SET destino = @destino, data_viagem = @data_viagem, qtde_poltrona = @qtde_poltrona, preco_por_pessoa = @preco_por_pessoa
                        WHERE id_viagem = @id_viagem AND id_organizador = @id_organizador AND status_viagem = 'agendada';
                        """;

                    comando.Parameters.Add("@destino", SqlDbType.VarChar, 100).Value = dados.Destino.Trim();
                    comando.Parameters.Add("@data_viagem", SqlDbType.DateTime2).Value = dados.DataViagem!.Value;
                    comando.Parameters.Add("@qtde_poltrona", SqlDbType.Int).Value = dados.QuantidadePoltrona;
                    comando.Parameters.Add("@id_viagem", SqlDbType.Int).Value = idViagem;
                    comando.Parameters.Add("@id_organizador", SqlDbType.Int).Value = idOrganizador;

                    var parametroPreco = comando.Parameters.Add("@preco_por_pessoa", SqlDbType.Decimal);
                    parametroPreco.Precision = 10;
                    parametroPreco.Scale = 2;
                    parametroPreco.Value = (object?)dados.PrecoPorPessoa ?? DBNull.Value;

                    conexao.Open();

                    if (comando.ExecuteNonQuery() == 0)
                    {
                        return NotFound();
                    }

                    return NoContent();
                }
            }
        }

    }
}