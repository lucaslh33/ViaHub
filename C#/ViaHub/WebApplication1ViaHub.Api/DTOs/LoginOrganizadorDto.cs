using System.ComponentModel.DataAnnotations;

namespace WebApplication1ViaHub.Api.DTOs
{
    public class LoginOrganizadorDto
    {
        [Required(ErrorMessage ="Informe um e-mail.")]
        [EmailAddress(ErrorMessage ="Informe um e-mail válido.")]
        public string Email {  get; set; } = string.Empty;

        [Required(ErrorMessage ="Informe a senha.")]
        public string Senha {  get; set; } = string.Empty;
    }
}