
using System.ComponentModel.DataAnnotations;

namespace WebApplication1ViaHub.Api.DTOs
{
    public class CriarViagemDto
    {
        [Required(ErrorMessage = "Informe o Destino!")]
        [StringLength(100)]
        public string Destino { get; set; } = string.Empty;

        [Required(ErrorMessage = "Informe o local de embarque.")]
        public string Embarque { get; set; } = string.Empty;
        [Required]
        public List<string> Paradas { get; set; } = new(); 
        [Required(ErrorMessage = "Informe a data da viagem!")]
        public DateTime? DataViagem { get; set; }
        [Required(ErrorMessage = "Informe a data de término da viagem!")]
        public DateTime? DataTermino { get; set; }

        [Range(1, int.MaxValue, ErrorMessage = "informe pelo menos uma poltrona.")]
        public int QuantidadePoltrona { get; set;}

        [Range(typeof(decimal), "0", "99999999.99",
            ParseLimitsInInvariantCulture = true,
            ErrorMessage = "Informe um preço entre zero e R$ 99.999.999,99.")]
        public decimal? PrecoPorPessoa { get; set; }
    }
}