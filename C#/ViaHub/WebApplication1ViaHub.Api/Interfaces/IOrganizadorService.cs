using WebApplication1ViaHub.Api.DTOs;

namespace WebApplication1ViaHub.Api.Interfaces
{
    public interface IOrganizadorService
    {
        bool Cadastrar(CadastroOrganizadorDto dados);

        int? Autenticar(LoginOrganizadorDto dados);
    }
}
