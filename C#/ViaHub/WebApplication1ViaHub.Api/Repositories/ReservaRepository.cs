using Microsoft.Data.SqlClient;
using System.Data;
using WebApplication1ViaHub.Api.Data;
using WebApplication1ViaHub.Api.DTOs;
using WebApplication1ViaHub.Api.Models;

namespace WebApplication1ViaHub.Api.Repositories
{
    public class ReservaRepository
    {
        private readonly Conexao _conexao;

        public ReservaRepository(Conexao conexao)
        {
            _conexao = conexao;
        }

        public List<ReservaDto>? Listar(int idViagem, int idOrganizador)
        {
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
                        return null;
                    }

                    var reservas = new List<ReservaDto>();

                    do
                    {
                        if (!leitor.IsDBNull(0))
                        {
                            reservas.Add(new ReservaDto
                            {
                                IdReserva = leitor.GetInt32(0),
                                Poltrona = leitor.GetInt32(1),
                                Nome = leitor.GetString(2),
                                Telefone = leitor.GetString(3),
                                Cancelada = leitor.GetString(4) == "cancelada",
                                PagamentoConfirmadoEm = leitor.IsDBNull(5)
                                    ? (DateTime?)null
                                    : DateTime.SpecifyKind(leitor.GetDateTime(5), DateTimeKind.Utc),
                                ValorReserva = leitor.IsDBNull(6)
                                    ? (decimal?)null
                                    : leitor.GetDecimal(6)
                            });
                        }
                    } while (leitor.Read());

                    return reservas;
                }
            }
        }

        public bool Cancelar(int idViagem, int idReserva, int idOrganizador)
        {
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
                        return false;
                    }
                    return true;
                }
            }
        }

        public DateTime? ConfirmarPagamento(int idViagem, int idReserva, int idOrganizador)
        {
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
                        return null;
                    }

                    return DateTime.SpecifyKind(confirmadoEM, DateTimeKind.Utc);
                }
            }
        }

        public ResultadoTrocaPoltrona TrocarPoltrona(
        int idViagem, int idReserva, int idOrganizador, TrocarPoltronaDto dados)
        {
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

            if (consultarViagem.ExecuteScalar() is not int quantidadePoltronas)
            {
                return ResultadoTrocaPoltrona.ViagemNaoEncontrada;
            }

            if (dados.NumeroPoltrona > quantidadePoltronas)
            {
                return ResultadoTrocaPoltrona.PoltronaInvalida;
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
                    return ResultadoTrocaPoltrona.ReservaNaoEncontrada;
                }

                transacao.Commit();
                return ResultadoTrocaPoltrona.Sucesso;
            }
            catch (SqlException erro) when (erro.Number is 2601 or 2627)
            {
                return ResultadoTrocaPoltrona.PoltronaOcupada;
            }
        }
    }
}