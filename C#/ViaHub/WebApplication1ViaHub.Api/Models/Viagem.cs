namespace WebApplication1ViaHub.Api.Models
{
    public class Viagem
    {
        public int IdViagem { get; set; }
        public string Destino { get; set; } = string.Empty;
        public DateTime DataViagem { get; set; }
        public DateTime? DataTermino { get; set; }
        public int QuantidadePoltrona { get; set; }
        public int IdOrganizador { get; set; }
        public decimal? PrecoPorPessoa { get; set; }
        public string? Embarque { get; set; }
        public List<string> Paradas { get; set; } = new();
        public int QuantidadeReservasAtivas { get; set; }
    }
}