using Microsoft.AspNetCore.Identity;
using WebApplication1ViaHub.Api.DTOs;
using WebApplication1ViaHub.Api.Interfaces;
using WebApplication1ViaHub.Api.Models;

namespace WebApplication1ViaHub.Api.Services
{
    public class OrganizadorService : IOrganizadorService
    {
        private readonly IOrganizadorRepository _organizadorRepository;
        private readonly IPasswordHasher<Organizador> _hasher;

        public OrganizadorService(
            IOrganizadorRepository organizadorRepository,
            IPasswordHasher<Organizador> hasher)
        {
            _organizadorRepository = organizadorRepository;
            _hasher = hasher;
        }
        public bool Cadastrar(CadastroOrganizadorDto dados)
        {
            var organizador = new Organizador
            {
                Nome = dados.Nome,
                Email = dados.Email
            };

            organizador.SenhaHash = _hasher.HashPassword(
                organizador, dados.Senha);

            return _organizadorRepository.Cadastrar(organizador);
        }

        public int? Autenticar(LoginOrganizadorDto dados)
        {
            var organizador = _organizadorRepository.BuscarPorEmail(dados.Email);

            if (organizador is null)
            {
                return null;
            }

            var resultado = _hasher.VerifyHashedPassword(
                organizador,
                organizador.SenhaHash,
                dados.Senha);

            if (resultado == PasswordVerificationResult.Failed)
            {
                return null;
            }

            return organizador.IdOrganizador;
        }
    }

}
