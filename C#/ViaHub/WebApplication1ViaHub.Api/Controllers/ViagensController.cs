using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Authorization;
using WebApplication1ViaHub.Api.Data;
using WebApplication1ViaHub.Api.DTOs;
using System.Security.Claims;
using WebApplication1ViaHub.Api.Models;
using System.Data;
using Microsoft.IdentityModel.Tokens;
using Microsoft.Data.SqlClient;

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

            if (dados.Embarque.Trim().Length > 100 || dados.Paradas.Any(parada => string.IsNullOrWhiteSpace(parada) || parada.Trim().Length > 100)){
                return BadRequest("Informe locais de até 100 caracteres. Remova as paradas vazias.");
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
                    comando.CommandText = "INSERT INTO dbo.tblviagem (destino, data_viagem, qtde_poltrona, id_organizador, preco_por_pessoa, data_termino) OUTPUT INSERTED.id_viagem VALUES (@destino, @data_viagem, @qtde_poltrona, @id_organizador, @preco_por_pessoa, @data_termino)";

                    comando.Parameters.Add("@destino", SqlDbType.VarChar, 100).Value = viagem.Destino;
                    comando.Parameters.Add("@data_viagem", SqlDbType.DateTime2).Value = viagem.DataViagem;
                    comando.Parameters.Add("@qtde_poltrona", SqlDbType.Int).Value = viagem.QuantidadePoltrona;
                    comando.Parameters.Add("@id_organizador", SqlDbType.Int).Value = viagem.IdOrganizador;
                    comando.Parameters.Add("@data_termino", SqlDbType.DateTime2).Value = (object?)dados.DataTermino ?? DBNull.Value;

                    var parametroPreco = comando.Parameters.Add("@preco_por_pessoa", SqlDbType.Decimal);
                    parametroPreco.Precision = 10;
                    parametroPreco.Scale = 2;
                    parametroPreco.Value = (object?)dados.PrecoPorPessoa ?? DBNull.Value;

                    if (dados.DataTermino is DateTime termino && dados.DataViagem is DateTime saida && termino <= saida){
                        return BadRequest("O término da viagem precisa ser posterior à saída");
                    }

                    conexao.Open();
                    using var transacao = conexao.BeginTransaction();
                    comando.Transaction = transacao;

                    int idViagem = (int)comando.ExecuteScalar()!;


                    GravarPontos(conexao, transacao, idViagem, dados);
                    transacao.Commit();

                    return StatusCode(201, new { mensagem = "Viagem cadastrada!", idViagem });
                }
            }
            

        }

        private static void GravarPontos(
            SqlConnection conexao,
            SqlTransaction transacao,
            int idViagem,
            CriarViagemDto dados)
        {
            using var comandoPonto = conexao.CreateCommand();
            comandoPonto.Transaction = transacao;
            comandoPonto.CommandText = """
                        INSERT INTO dbo.tblpViagem (local, tipo, data_hora_prevista, id_viagem, ordem) 
                        VALUES (@local, @tipo, @data_hora_prevista, @id_viagem, @ordem);
                        """;

            comandoPonto.Parameters.Add("@id_viagem", SqlDbType.Int).Value = idViagem;
            var local = comandoPonto.Parameters.Add("@local", SqlDbType.VarChar, 100);
            var tipo = comandoPonto.Parameters.Add("@tipo", SqlDbType.VarChar, 10);
            var horario = comandoPonto.Parameters.Add("@data_hora_prevista", SqlDbType.DateTime2);
            var ordem = comandoPonto.Parameters.Add("@ordem", SqlDbType.Int);

            local.Value = dados.Embarque.Trim();
            tipo.Value = "embarque";
            horario.Value = dados.DataViagem!.Value;
            ordem.Value = 0;
            comandoPonto.ExecuteNonQuery();

            tipo.Value = "parada";
            horario.Value = DBNull.Value;

            for (int i = 0; i < dados.Paradas.Count; i++)
            {
                local.Value = dados.Paradas[i].Trim();
                ordem.Value = i + 1;
                comandoPonto.ExecuteNonQuery();
            }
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
                    comando.CommandText = """
                        SELECT v.id_viagem, v.destino, v.data_viagem, v.qtde_poltrona, v.preco_por_pessoa, v.data_termino, p.tipo, p.local,
                        (SELECT COUNT(*) FROM dbo.tblreserva AS r WHERE r.id_viagem = v.id_viagem AND r.status_reserva = 'ativa') AS quantidade_reservas_ativas
                        FROM dbo.tblviagem AS v
                        LEFT JOIN dbo.tblpViagem AS p ON p.id_viagem = v.id_viagem
                        WHERE v.id_organizador = @id_organizador AND v.status_viagem = 'agendada'
                        AND (v.data_termino IS NULL OR v.data_termino > SYSDATETIME())
                        ORDER BY v.id_viagem, p.ordem, p.id_pViagem;
                        """;

                    comando.Parameters.Add("@id_organizador", SqlDbType.Int).Value = IdOrganizador;


                    
                    conexao.Open();
                    using var leitor = comando.ExecuteReader();

                    int indicePreco = leitor.GetOrdinal("preco_por_pessoa");
                    int dataTermino = leitor.GetOrdinal("data_termino");
                    int indiceTipo = leitor.GetOrdinal("tipo");
                    int indiceLocal = leitor.GetOrdinal("local");
                    Viagem? viagem = null;

                    while (leitor.Read())
                    {
                        int idViagem = leitor.GetInt32(leitor.GetOrdinal("id_viagem"));

                        if (viagem == null || viagem.IdViagem != idViagem)
                        {
                            viagem = new Viagem {
                                IdViagem = idViagem,
                                Destino = leitor.GetString(leitor.GetOrdinal("destino")),
                                DataViagem = leitor.GetDateTime(leitor.GetOrdinal("data_viagem")),
                                QuantidadePoltrona = leitor.GetInt32(leitor.GetOrdinal("qtde_poltrona")),
                                DataTermino = leitor.IsDBNull(dataTermino) ? null: leitor.GetDateTime(dataTermino),
                                PrecoPorPessoa = leitor.IsDBNull(indicePreco) ? null : leitor.GetDecimal(indicePreco),
                                IdOrganizador = IdOrganizador,
                                QuantidadeReservasAtivas = leitor.GetInt32(
                                    leitor.GetOrdinal("quantidade_reservas_ativas")),
                            };

                            viagens.Add(viagem);
                        }

                        if (leitor.IsDBNull(indiceTipo))
                            continue;

                        string local = leitor.GetString(indiceLocal);

                        if (leitor.GetString(indiceTipo) == "embarque")
                            viagem.Embarque = local;

                        else
                            viagem.Paradas.Add(local);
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

            if (dados.Embarque.Trim().Length > 100 || dados.Paradas is null || dados.Paradas.Any(parada => 
            string.IsNullOrWhiteSpace(parada) || parada.Trim().Length > 100))
            {
                return BadRequest("Informe locais de até 100 caracteres. remova as paradas vazias.");
            }

            using var conexao = _conexao.CriarConexao();
            {
                using var comando = conexao.CreateCommand();
                {
                    comando.CommandText = """
                        UPDATE dbo.tblviagem SET destino = @destino, data_viagem = @data_viagem, qtde_poltrona = @qtde_poltrona, preco_por_pessoa = @preco_por_pessoa, data_termino = @data_termino
                        WHERE id_viagem = @id_viagem AND id_organizador = @id_organizador AND status_viagem = 'agendada';
                        """;

                    comando.Parameters.Add("@destino", SqlDbType.VarChar, 100).Value = dados.Destino.Trim();
                    comando.Parameters.Add("@data_viagem", SqlDbType.DateTime2).Value = dados.DataViagem!.Value;
                    comando.Parameters.Add("@qtde_poltrona", SqlDbType.Int).Value = dados.QuantidadePoltrona;
                    comando.Parameters.Add("@id_viagem", SqlDbType.Int).Value = idViagem;
                    comando.Parameters.Add("@id_organizador", SqlDbType.Int).Value = idOrganizador;
                    comando.Parameters.Add("@data_termino", SqlDbType.DateTime2).Value = (object?)dados.DataTermino ?? DBNull.Value;

                    var parametroPreco = comando.Parameters.Add("@preco_por_pessoa", SqlDbType.Decimal);
                    parametroPreco.Precision = 10;
                    parametroPreco.Scale = 2;
                    parametroPreco.Value = (object?)dados.PrecoPorPessoa ?? DBNull.Value;

                    if (dados.DataTermino is DateTime termino && dados.DataViagem is DateTime saida && termino <= saida)
                    {
                        return BadRequest("O término da viagem precisa ser posterior à saída");
                    }

                    conexao.Open();

                    using var transacao = conexao.BeginTransaction();
                    comando.Transaction = transacao;

                    if (comando.ExecuteNonQuery() == 0)
                    {
                        return NotFound();
                    }

                    using var apagarPontos = conexao.CreateCommand();
                    apagarPontos.Transaction = transacao;
                    apagarPontos.CommandText = """
                        DELETE FROM dbo.tblpViagem WHERE id_viagem = @id_viagem;
                        """;
                    apagarPontos.Parameters.Add("@id_viagem", SqlDbType.Int).Value = idViagem;
                    apagarPontos.ExecuteNonQuery();

                    GravarPontos(conexao, transacao, idViagem, dados);

                    transacao.Commit();

                    return NoContent();
                }
            }
        }

        [HttpPost("{idViagem:int}/reservas")]
        public IActionResult CriarReserva(int idViagem, [ FromBody] CriarReservaDto dados)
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
                        SELECT qtde_poltrona, preco_por_pessoa FROM dbo.tblviagem 
                        WHERE id_viagem = @id_viagem AND id_organizador = @id_organizador AND status_viagem = 'agendada';
                        """;

                    comando.Parameters.Add("@id_viagem", SqlDbType.Int).Value = idViagem;
                    comando.Parameters.Add("@id_organizador", SqlDbType.Int).Value= idOrganizador;

                    conexao.Open();

                    using var transacao = conexao.BeginTransaction(IsolationLevel.RepeatableRead);
                    {
                        comando.Transaction = transacao;
                    }

                    int quantidadepoltrona;
                    decimal? valorReserva = dados.valorReserva;

                    using (var leitor = comando.ExecuteReader())
                    {
                        if (!leitor.Read())
                        {
                            return NotFound("Viagem não encontrada.");
                        }

                        quantidadepoltrona = leitor.GetInt32(0);

                        if (!leitor.IsDBNull(1))
                        {
                            valorReserva ??= leitor.GetDecimal(1);
                        }
                    }

                        if (dados.NumeroPoltrona > quantidadepoltrona)
                        {
                            return BadRequest("Essa poltrona não existe na viagem.");
                        }

                    string nome = dados.Nome.Trim();
                    string telefone = dados.Telefone.Trim();

                    try
                    {
                        using var comandoPassageiro = conexao.CreateCommand();
                        comandoPassageiro.Transaction = transacao;
                        comandoPassageiro.CommandText = """
                            INSERT INTO dbo.tblpassageiro (nome_passageiro, contato_passageiro)
                            OUTPUT INSERTED.id_passageiro
                            VALUES (@nome, @telefone);
                            """;

                        comandoPassageiro.Parameters.Add("@nome", SqlDbType.VarChar, -1).Value = nome;
                        comandoPassageiro.Parameters.Add("@telefone", SqlDbType.VarChar, -1).Value = telefone;

                        int idPassageiro = (int)comandoPassageiro.ExecuteScalar()!;

                        using var comandoReserva = conexao.CreateCommand();
                        comandoReserva.Transaction = transacao;
                        comandoReserva.CommandText = """
                            INSERT INTO dbo.tblreserva (id_passageiro, id_viagem, numero_poltrona, valor_reserva)
                            OUTPUT INSERTED.id_reserva, INSERTED.valor_reserva
                            VALUES (@id_passageiro, @id_viagem, @numero_poltrona, @valor_reserva);
                            """;

                        comandoReserva.Parameters.Add("@id_passageiro", SqlDbType.Int).Value = idPassageiro;
                        comandoReserva.Parameters.Add("@id_viagem", SqlDbType.Int).Value = idViagem;
                        comandoReserva.Parameters.Add("@numero_poltrona", SqlDbType.Int).Value = dados.NumeroPoltrona;

                        var parametroValor = comandoReserva.Parameters.Add("@valor_reserva", SqlDbType.Decimal);
                        parametroValor.Precision = 10;
                        parametroValor.Scale = 2;
                        parametroValor.Value = (object?)valorReserva ?? DBNull.Value;

                        int idReserva;
                        decimal? valorSalvo;

                        using (var leitorReserva = comandoReserva.ExecuteReader())
                        {
                            leitorReserva.Read();
                            idReserva = leitorReserva.GetInt32(0);
                            valorSalvo = leitorReserva.IsDBNull(1)
                                ? null
                                : leitorReserva.GetDecimal(1);
                        }

                        transacao.Commit();
                        return StatusCode(201, new { idReserva, valorReserva = valorSalvo });
                    }
                    catch (SqlException erro) when (erro.Number is 2601 or 2627)
                    {
                        return Conflict("Essa poltrona já está reservada.");
                    }
                    catch (SqlException erro) when (erro.Number is 8152 or 2628)
                    {
                        return BadRequest("O nome ou o telefone excede o tamanho aceito pelo banco");
                    }
                }
            }
        }

        [HttpGet("{idViagem:int}/reservas")]
        public IActionResult ListarReservas(int idViagem)
        {
            var idOrganizadorTexto = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;

            if (!int.TryParse(idOrganizadorTexto, out int idOrganizador) || idOrganizador < 0) {
                return Unauthorized();
            }

            using var conexao = _conexao.CriarConexao();
            {
                using var comando = conexao.CreateCommand();
                {
                    comando.CommandText = """
                        SELECT r.id_reserva, r.numero_poltrona, p.nome_passageiro, p.contato_passageiro, r.status_reserva, r.pagamento_confirmado_em, r.valor_reserva
                        FROM dbo.tblviagem AS v
                        LEFT JOIN dbo.tblreserva AS r
                            ON r.id_viagem = v.id_viagem
                        LEFT JOIN dbo.tblpassageiro AS p
                            ON p.id_passageiro = r.id_passageiro
                        WHERE v.id_viagem = @id_viagem
                            AND v.id_organizador = @id_organizador
                        ORDER BY r.numero_poltrona;
                        """;

                    comando.Parameters.Add("@id_viagem", SqlDbType.Int).Value = idViagem;
                    comando.Parameters.Add("@id_organizador", SqlDbType.Int).Value = idOrganizador;

                    conexao.Open();

                    using var leitor = comando.ExecuteReader();

                    if (!leitor.Read())
                    {
                        return NotFound("Viagem não encontrada.");
                    }

                    var reservas = new List<object>();

                    do
                    {
                        if (!leitor.IsDBNull(0))
                        {
                            reservas.Add(new
                            {
                                idReserva = leitor.GetInt32(0),
                                poltrona = leitor.GetInt32(1),
                                nome = leitor.GetString(2),
                                telefone = leitor.GetString(3),
                                cancelada = leitor.GetString(4) == "cancelada",
                                pagamentoConfirmadoEm = leitor.IsDBNull(5)
                                    ? (DateTime?)null
                                    : DateTime.SpecifyKind(leitor.GetDateTime(5), DateTimeKind.Utc),
                                valorReserva = leitor.IsDBNull(6)
                                    ? (decimal?)null
                                    : leitor.GetDecimal(6)
                            });
                        }
                    } while (leitor.Read());

                    return Ok(reservas);
                }
            }
        }

        [HttpPatch("{idViagem:int}/reservas/{idReserva:int}/cancelar")]
        public IActionResult CancelarReserva(int idViagem, int idReserva)
        {
            var idOrganizadorTexto = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;

            if(!int.TryParse(idOrganizadorTexto, out int idOrganizador) || idOrganizador <= 0)
            {
                return Unauthorized();
            }

            using var conexao = _conexao.CriarConexao();
            {
                using var comando = conexao.CreateCommand();
                {
                    comando.CommandText = """
                        UPDATE r
                        SET status_reserva = 'cancelada'
                        FROM dbo.tblreserva AS r
                        INNER JOIN dbo.tblviagem AS v ON v.id_viagem = r.id_viagem
                        WHERE r.id_reserva = @id_reserva
                            AND r.id_viagem = @id_viagem
                            AND v.id_organizador = @id_organizador
                            AND r.status_reserva = 'ativa';
                        """;

                    comando.Parameters.Add("@id_reserva", SqlDbType.Int).Value = idReserva;
                    comando.Parameters.Add("@id_viagem", SqlDbType.Int).Value = idViagem;
                    comando.Parameters.Add("@id_organizador", SqlDbType.Int).Value = idOrganizador;

                    conexao.Open();

                    if (comando.ExecuteNonQuery() == 0)
                    {
                        return NotFound("Reserva ativa não encontrada.");
                    }
                    return NoContent();
                }
            }
            
        }

        [HttpPatch("{idViagem:int}/reservas/{idreserva:int}/confirmar-pagamento")]
        public IActionResult ConfirmarPagamento(int idViagem, int idReserva)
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
                        UPDATE r
                        SET pagamento_confirmado_em = COALESCE(
                            r.pagamento_confirmado_em, SYSUTCDATETIME())
                        OUTPUT INSERTED.pagamento_confirmado_em
                        FROM dbo.tblreserva AS r
                        INNER JOIN dbo.tblviagem AS v ON v.id_viagem = r.id_viagem
                        WHERE r.id_reserva = @id_reserva
                            AND r.id_viagem = @id_viagem
                            AND v.id_organizador = @id_organizador
                            AND r.status_reserva = 'ativa';
                        """;

                    comando.Parameters.Add("@id_reserva", SqlDbType.Int).Value = idReserva;
                    comando.Parameters.Add("@id_viagem", SqlDbType.Int).Value = idViagem;
                    comando.Parameters.Add("@id_organizador", SqlDbType.Int).Value = idOrganizador;

                    conexao.Open();

                    if (comando.ExecuteScalar() is not DateTime confirmadoEM)
                    {
                        return NotFound("Reserva ativa não encontrada.");
                    }

                    return Ok(new
                    {
                        pagamentoConfirmadoEm = DateTime.SpecifyKind(confirmadoEM, DateTimeKind.Utc)
                    });
                }
            }
            
        }

        [HttpPatch("{idViagem:int}/reservas/{idReserva:int}/poltrona")]
        public IActionResult TrocarPoltrona(int idViagem, int idReserva, [FromBody] TrocarPoltronaDto dados)
        {
            var idOrganizadorTexto = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;

            if (!int.TryParse(idOrganizadorTexto, out int idOrganizador) || idOrganizador <= 0)
            {
                return Unauthorized();
            }

            using var conexao = _conexao.CriarConexao();
            conexao.Open();
            using var transacao = conexao.BeginTransaction(IsolationLevel.RepeatableRead);

            using var consultarViagem = conexao.CreateCommand();
            consultarViagem.Transaction = transacao;
            consultarViagem.CommandText = """
                SELECT qtde_poltrona
                FROM dbo.tblviagem
                WHERE id_viagem = @id_viagem
                    AND id_organizador = @id_organizador
                    AND status_viagem = 'agendada';
                """;

            consultarViagem.Parameters.Add("@id_viagem", SqlDbType.Int).Value = idViagem;
            consultarViagem.Parameters.Add("@id_organizador", SqlDbType.Int).Value = idOrganizador;

            if(consultarViagem.ExecuteScalar() is not int quantidadePoltronas)
            {
                return NotFound("Viagem agendada não encontrada.");
            }

            if (dados.NumeroPoltrona > quantidadePoltronas)
            {
                return BadRequest("Essa poltrona não existe na viagem");
            }

            using var atualizarReserva = conexao.CreateCommand();
            atualizarReserva.Transaction = transacao;
            atualizarReserva.CommandText = """
                UPDATE dbo.tblreserva
                SET numero_poltrona = @numero_poltrona
                WHERE id_reserva = @id_reserva
                    AND id_viagem = @id_viagem
                    AND status_reserva = 'ativa';
                """;

            atualizarReserva.Parameters.Add("@numero_poltrona", SqlDbType.Int).Value = dados.NumeroPoltrona;
            atualizarReserva.Parameters.Add("@id_reserva", SqlDbType.Int).Value = idReserva;
            atualizarReserva.Parameters.Add("@id_viagem", SqlDbType.Int).Value = idViagem;

            try
            {
                if (atualizarReserva.ExecuteNonQuery() == 0)
                {
                    return NotFound("Reserva ativa não encontrada");
                }

                transacao.Commit();
                return NoContent();
            }
            catch (SqlException erro) when (erro.Number is 2601 or 2627)
            {
                return Conflict("Essa poltrona já está reservada.");
            }
        }

    }
}