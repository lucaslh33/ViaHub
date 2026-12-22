using WebApplication1ViaHub.Api.DTOs;

namespace WebApplication1ViaHub.Api.Validadores
{
    public static class ViagemValidador
    {
        public static string? Validar(CriarViagemDto dados)
        {
            if (dados.DataViagem is null || dados.DataTermino is null)
            {
                return "Informe as datas da viagem.";
            }
            if (dados.DataTermino <= dados.DataViagem)
            {
                return "O término da viagem precisa ser posterior à saída";
            }

            if (string.IsNullOrWhiteSpace(dados.Embarque) ||
                dados.Embarque.Trim().Length > 100 ||
                dados.Paradas is null ||
                dados.Paradas.Any(parada =>
                    string.IsNullOrWhiteSpace(parada) ||
                    parada.Trim().Length > 100))
            {
                return "Informe locais de até 100 caracteres. Remova as paradas vazias.";
            }

            return null;
        }
    }
}
