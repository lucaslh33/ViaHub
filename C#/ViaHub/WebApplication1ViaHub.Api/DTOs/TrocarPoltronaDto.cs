using System.ComponentModel.DataAnnotations;

namespace WebApplication1ViaHub.Api.DTOs
{
    public class TrocarPoltronaDto
    {
        [Range(1, int.MaxValue, ErrorMessage = "Selecione uma poltrona válida.")]
        public int NumeroPoltrona { get; set; }
    }
}
