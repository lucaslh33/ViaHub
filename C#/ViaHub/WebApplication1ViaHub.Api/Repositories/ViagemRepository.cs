using WebApplication1ViaHub.Api.Data;
using Microsoft.Data.SqlClient;
using System.Data;
using WebApplication1ViaHub.Api.DTOs;
using WebApplication1ViaHub.Api.Models;
using WebApplication1ViaHub.Api.Interfaces;

namespace WebApplication1ViaHub.Api.Repositories
{
    public class ViagemRepository : IViagemRepository
    {
        private readonly Conexao _conexao;

        public ViagemRepository(Conexao conexao)
        {
            _conexao = conexao;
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

        public int Cadastrar(CriarViagemDto dados, int idOrganizador)
        {
            var viagem = new Viagem
            {
                Destino = dados.Destino,
                QuantidadePoltrona = dados.QuantidadePoltrona,
                IdOrganizador = idOrganizador,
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



                    conexao.Open();
                    using var transacao = conexao.BeginTransaction();
                    comando.Transaction = transacao;

                    int idViagem = (int)comando.ExecuteScalar()!;


                    GravarPontos(conexao, transacao, idViagem, dados);
                    transacao.Commit();

                    return idViagem;
                }
            }
        }

        public bool Editar(int idViagem, CriarViagemDto dados, int idOrganizador)
        {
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



                    conexao.Open();

                    using var transacao = conexao.BeginTransaction();
                    comando.Transaction = transacao;

                    if (comando.ExecuteNonQuery() == 0)
                    {
                        return false;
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

                    return true;
                }
            }
        }

        public List<Viagem> Listar(int idOrganizador)
        {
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

                    comando.Parameters.Add("@id_organizador", SqlDbType.Int).Value = idOrganizador;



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
                            viagem = new Viagem
                            {
                                IdViagem = idViagem,
                                Destino = leitor.GetString(leitor.GetOrdinal("destino")),
                                DataViagem = leitor.GetDateTime(leitor.GetOrdinal("data_viagem")),
                                QuantidadePoltrona = leitor.GetInt32(leitor.GetOrdinal("qtde_poltrona")),
                                DataTermino = leitor.IsDBNull(dataTermino) ? null : leitor.GetDateTime(dataTermino),
                                PrecoPorPessoa = leitor.IsDBNull(indicePreco) ? null : leitor.GetDecimal(indicePreco),
                                IdOrganizador = idOrganizador,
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

            return viagens;
        }

        public bool Cancelar(int idViagem, int idOrganizador)
        {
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
                        return false;

                    return true;
                }
            }
        }
    }
}