using WebApplication1ViaHub.Api.DTOs;
using WebApplication1ViaHub.Api.Models;


namespace WebApplication1ViaHub.Api.Interfaces
{
    public interface IReservaRepository
    {
        List<ReservaDto>? Listar(int idviagem, int idOrganizador);
        bool Cancelar(int idViagem, int idReserva,  int idOrganizador);
        DateTime? ConfirmarPagamento(int idviagem, int idReserva, int idOrganizador);
        ResultadoTrocaPoltrona TrocarPoltrona(int idViagem, int idReserva, int idOrganizador, TrocarPoltronaDto dados);
        ResultadoCriacaoReserva Criar(int idViagem, int idOrganizador, CriarReservaDto dados);
    }
}
