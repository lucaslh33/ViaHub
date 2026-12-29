using WebApplication1ViaHub.Api.DTOs;
using WebApplication1ViaHub.Api.Models;

namespace WebApplication1ViaHub.Api.Interfaces
{
    public interface IViagemRepository
    {
        int Cadastrar(CriarViagemDto dados, int idOrganizador);
        bool Editar(int idViagem, CriarViagemDto dados, int idOrganizador);
        List<Viagem> Listar(int idOrganizador);
        bool Cancelar(int idViagem, int idOrganizador);
    }
}
