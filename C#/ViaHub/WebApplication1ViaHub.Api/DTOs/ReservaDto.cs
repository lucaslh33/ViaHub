namespace WebApplication1ViaHub.Api.DTOs
{
    public class ReservaDto
    {
        public int IdReserva { get; set; }
        public int Poltrona { get; set; }
        public string Nome { get; set; } = string.Empty;
        public string Telefone { get; set; } = string.Empty;
        public bool Cancelada { get; set; }
        public DateTime? PagamentoConfirmadoEm { get; set; }
        public decimal? ValorReserva { get; set; }
    }
}