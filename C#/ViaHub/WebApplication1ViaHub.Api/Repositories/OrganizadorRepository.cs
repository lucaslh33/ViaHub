using Microsoft.Data.SqlClient;
using System.Data;
using WebApplication1ViaHub.Api.Data;
using WebApplication1ViaHub.Api.Interfaces;
using WebApplication1ViaHub.Api.Models;

namespace WebApplication1ViaHub.Api.Repositories
{
    public class OrganizadorRepository : IOrganizadorRepository
    {
        private readonly Conexao _conexao;

        public OrganizadorRepository(Conexao conexao)
        {
            _conexao = conexao;
        }

        public bool Cadastrar(Organizador organizador)
        {
            try
            {
                using var conexao = _conexao.CriarConexao();
                using var comando = conexao.CreateCommand();

                comando.CommandText = """
                    INSERT INTO tblorganizador (nome, email, senha) VALUES (@nome, @email, @senha);
                    """;

                comando.Parameters.Add("@nome", SqlDbType.VarChar, 100).Value = organizador.Nome;
                comando.Parameters.Add("@email", SqlDbType.VarChar, 100).Value = organizador.Email;
                comando.Parameters.Add("@senha", SqlDbType.VarChar, 255).Value = organizador.SenhaHash;

                conexao.Open();
                comando.ExecuteNonQuery();

                return true;
            }
            catch (SqlException ex) when (ex.Number is 2601 or 2627)
            {
                return false;
            }
        }

        public Organizador? BuscarPorEmail(string email)
        {
            using var conexao = _conexao.CriarConexao();
            using var comando = conexao.CreateCommand();

            comando.CommandText = """
                SELECT id_organizador, nome, email, senha
                FROM tblorganizador
                WHERE email = @email;
                """;

            comando.Parameters.Add("@email", SqlDbType.VarChar, 100).Value = email;

            conexao.Open();

            using var leitor = comando.ExecuteReader();

            if (!leitor.Read())
            {
                return null;
            }

            return new Organizador
            {
                IdOrganizador = leitor.GetInt32(0),
                Nome = leitor.GetString(1),
                Email = leitor.GetString(2),
                SenhaHash = leitor.GetString(3),
            };
        }
    }
}
