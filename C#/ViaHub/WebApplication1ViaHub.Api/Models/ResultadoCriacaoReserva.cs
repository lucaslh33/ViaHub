namespace WebApplication1ViaHub.Api.Models
{
    public record ResultadoCriacaoReserva(
        StatusCriacaoReserva Status,
        int? IdReserva = null,
        decimal? ValorReserva = null
    );
}