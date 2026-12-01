namespace WebApplication1ViaHub.Api.Models
{
    public class Viagem
    {
        public int IdViagem { get; set; }
        public string Destino { get; set; } = string.Empty;
        public DateTime DataViagem { get; set; }
        public int QuantidadePoltrona { get; set; }
        public int IdOrganizador { get; set; }
    }
}