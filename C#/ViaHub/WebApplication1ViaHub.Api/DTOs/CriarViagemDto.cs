using System.ComponentModel.DataAnnotations;

namespace WebApplication1ViaHub.Api.DTOs
{
    public class CriarViagemDto
    {
        [Required(ErrorMessage = "Informe o Destino!")]
        [StringLength(100)]
        public string Destino { get; set; } = string.Empty;

        [Required(ErrorMessage = "Informe a data da viagem!")]
        public DateTime? DataViagem { get; set; }

        [Range(1, int.MaxValue, ErrorMessage = "informe pelo menos uma poltrona.")]
        public int QuantidadePoltrona { get; set;}
    }
}