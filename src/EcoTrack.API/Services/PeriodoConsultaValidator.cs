using EcoTrack.API.Models.Exceptions;

namespace EcoTrack.API.Services;

internal static class PeriodoConsultaValidator
{
    public static void Validar(DateTime? dataInicioUtc, DateTime? dataFimUtc)
    {
        if (dataInicioUtc.HasValue && (dataInicioUtc.Value.Year < 1970 || dataInicioUtc.Value.Year > 2100))
        {
            throw new BusinessValidationException("A data inicial informada está fora do intervalo suportado (1970 a 2100).");
        }

        if (dataFimUtc.HasValue && (dataFimUtc.Value.Year < 1970 || dataFimUtc.Value.Year > 2100))
        {
            throw new BusinessValidationException("A data final informada está fora do intervalo suportado (1970 a 2100).");
        }

        if (dataInicioUtc.HasValue && dataFimUtc.HasValue && dataInicioUtc > dataFimUtc)
        {
            throw new BusinessValidationException("A data inicial não pode ser posterior à data final.");
        }
    }
}
