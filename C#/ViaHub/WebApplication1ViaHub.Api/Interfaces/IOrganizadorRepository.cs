using WebApplication1ViaHub.Api.Models;

namespace WebApplication1ViaHub.Api.Interfaces
{
    public interface IOrganizadorRepository
    {
        bool Cadastrar(Organizador organizador);
        Organizador? BuscarPorEmail(string email);
    }
}
