using System.ComponentModel.DataAnnotations;

namespace WebApplication1ViaHub.Api.DTOs
{
    public class CriarReservaDto
    {
        [Required(ErrorMessage = "Informe o nome do passageiro.")]
        public string Nome { get; set; } = string.Empty;

        [Required(ErrorMessage = "Informe o telefone do passageiro.")]
        [StringLength(20)]
        public string Telefone { get; set; } = string.Empty;

        [Range(1, int.MaxValue, ErrorMessage = "Selecione uma poltrona válida.")]
        public int NumeroPoltrona { get; set; }
    }
}
