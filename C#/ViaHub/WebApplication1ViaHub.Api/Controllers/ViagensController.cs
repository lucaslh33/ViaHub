using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Authorization;
using WebApplication1ViaHub.Api.DTOs;
using System.Security.Claims;
using WebApplication1ViaHub.Api.Models;
using WebApplication1ViaHub.Api.Validadores;
using WebApplication1ViaHub.Api.Interfaces;

namespace WebApplication1ViaHub.Api.Controllers
{
    [ApiController]
    [Route("api/viagens")]
    [Authorize]
    public class ViagensController : ControllerBase
    {
        private readonly IViagemRepository _viagemRepository;
        private readonly IReservaRepository _reservaRepository;

        public ViagensController(
            IViagemRepository viagemRepository,
            IReservaRepository reservaRepository)
        {
            _viagemRepository = viagemRepository;
            _reservaRepository = reservaRepository;
        }

        [HttpPost]
        public IActionResult CadastrarViagem([FromBody] CriarViagemDto dados)
        {
            var IdOrganizadorTexto = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
            
            if (!int.TryParse(IdOrganizadorTexto, out int IdOrganizador) || IdOrganizador <= 0)
            {
                return Unauthorized("Não foi possível identificar o organizador.");
            }

            var erro = ViagemValidador.Validar(dados);

            if (erro is not  null)
            {
                return BadRequest(erro);
            }



            int idViagem = _viagemRepository.Cadastrar(dados, IdOrganizador);

            return StatusCode(201, new
            {
                mensagem = "Viagem cadastrada!",
                idViagem
            });


        }

        

        [HttpGet]
        public IActionResult ListarViagens()
        {

            var IdOrganizadorTexto = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;

            if (!int.TryParse(IdOrganizadorTexto, out int IdOrganizador) || IdOrganizador <= 0)
            {
                return Unauthorized("Não foi possível identificar o organizador.");
            }

            var viagens = _viagemRepository.Listar(IdOrganizador);

            return Ok(viagens);
        }

        [HttpPatch("{idViagem:int}/cancelar")]
        public IActionResult CancelarViagem(int idViagem)
        {
            var idOrganizadorTexto = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;

            if (!int.TryParse(idOrganizadorTexto, out int idOrganizador) || idOrganizador <= 0)
                return Unauthorized();

            bool cancelada = _viagemRepository.Cancelar(idViagem, idOrganizador);

            if (!cancelada)
            {
                return NotFound();
            }

            return NoContent();
        }

        [HttpPut("{idViagem:int}")]
        public IActionResult EditarViagem(int idViagem, [FromBody] CriarViagemDto dados)
        {
            var idOrganizadorTexto = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;

            if (!int.TryParse(idOrganizadorTexto, out int idOrganizador) || idOrganizador <= 0)
            {
                return Unauthorized();
            }

            var erro = ViagemValidador.Validar(dados);
            
            if (erro is not null)
            {
                return BadRequest(erro);
            }



            bool editado = _viagemRepository.Editar(idViagem, dados, idOrganizador);

            if (!editado)
            {
                return NotFound();
            }

            return NoContent();
        }

        [HttpPost("{idViagem:int}/reservas")]
        public IActionResult CriarReserva(int idViagem, [ FromBody] CriarReservaDto dados)
        {
            var idOrganizadorTexto = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;

            if (!int.TryParse(idOrganizadorTexto, out int idOrganizador) || idOrganizador <= 0)
            {
                return Unauthorized();
            }

            var resultado = _reservaRepository.Criar(
                idViagem, idOrganizador, dados);

                return resultado.Status switch
                {
                    StatusCriacaoReserva.Sucesso =>
                        StatusCode(201, new
                        {
                            idReserva = resultado.IdReserva,
                            valorReserva = resultado.ValorReserva
                        }),

                    StatusCriacaoReserva.ViagemNaoEncontrada =>
                        NotFound("Viagem não encontrada."),

                    StatusCriacaoReserva.PoltronaInvalida =>
                        BadRequest("Essa poltrona não existe na viagem."),

                    StatusCriacaoReserva.PoltronaOcupada =>
                        Conflict("Essa poltrona já está reservada."),

                    StatusCriacaoReserva.DadosInvalidos =>
                        BadRequest("O nome ou o telefone excede o tamanho aceito pelo banco."),

                    _ => StatusCode(500)
                };
        }

        [HttpGet("{idViagem:int}/reservas")]
        public IActionResult ListarReservas(int idViagem)
        {
            var idOrganizadorTexto = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;

            if (!int.TryParse(idOrganizadorTexto, out int idOrganizador) || idOrganizador <= 0) {
                return Unauthorized();
            }

            var reservas = _reservaRepository.Listar(idViagem, idOrganizador);

            if (reservas is null)
            {
                return NotFound("Viagem não encontrada");
            }
            return Ok (reservas);
        }

        [HttpPatch("{idViagem:int}/reservas/{idReserva:int}/cancelar")]
        public IActionResult CancelarReserva(int idViagem, int idReserva)
        {
            var idOrganizadorTexto = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;

            if(!int.TryParse(idOrganizadorTexto, out int idOrganizador) || idOrganizador <= 0)
            {
                return Unauthorized();
            }

            bool cancelada = _reservaRepository.Cancelar(idViagem, idReserva, idOrganizador);

            if (!cancelada)
            {
                return NotFound("Reserva ativa não encontrada");
            }
            return NoContent();
            
        }

        [HttpPatch("{idViagem:int}/reservas/{idreserva:int}/confirmar-pagamento")]
        public IActionResult ConfirmarPagamento(int idViagem, int idReserva)
        {
            var idOrganizadorTexto = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;

            if (!int.TryParse(idOrganizadorTexto, out int idOrganizador) || idOrganizador <= 0)
            {
                return Unauthorized();
            }

            var pagamentoConfirmadoEm = _reservaRepository.ConfirmarPagamento(
                idViagem, idReserva, idOrganizador);
            
            if(pagamentoConfirmadoEm is null)
            {
                return NotFound("Reserva ativa não encontrada.");
            }

            return Ok(new {pagamentoConfirmadoEm});
            
        }

        [HttpPatch("{idViagem:int}/reservas/{idReserva:int}/poltrona")]
        public IActionResult TrocarPoltrona(int idViagem, int idReserva, [FromBody] TrocarPoltronaDto dados)
        {
            var idOrganizadorTexto = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;

            if (!int.TryParse(idOrganizadorTexto, out int idOrganizador) || idOrganizador <= 0)
            {
                return Unauthorized();
            }

            var resultado = _reservaRepository.TrocarPoltrona(idViagem, idReserva, idOrganizador, dados);

            return resultado switch
            {
                ResultadoTrocaPoltrona.Sucesso => NoContent(),

                ResultadoTrocaPoltrona.ViagemNaoEncontrada => NotFound("Viagem agendada não encontrada."),

                ResultadoTrocaPoltrona.PoltronaInvalida => BadRequest("Essa poltrona não existe na viagem."),

                ResultadoTrocaPoltrona.ReservaNaoEncontrada => NotFound("Reserva ativa não encontrada."),

                ResultadoTrocaPoltrona.PoltronaOcupada => Conflict("Essa poltrona já está reservada."),

                _ => StatusCode(500)
            };
        }

    }
}