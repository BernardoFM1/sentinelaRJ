using SentinelaRj.Domain.Common;

namespace SentinelaRj.Domain.RiskIntelligence.ValueObjects;

public sealed record Corridor
{
    public const int MinMunicipalities = 1;
    public const int MaxMunicipalities = 8;

    private Corridor(IReadOnlyList<string> municipalityNames)
    {
        MunicipalityNames = municipalityNames;
    }

    public IReadOnlyList<string> MunicipalityNames { get; }

    public static Result<Corridor> Create(IEnumerable<string>? municipalities)
    {
        if (municipalities is null)
        {
            return Result<Corridor>.Failure(
                DomainError.Validation(
                    "CORREDOR_VAZIO",
                    "Informe entre 1 e 8 municípios para avaliar o corredor."));
        }

        var cleaned = municipalities
            .Where(m => !string.IsNullOrWhiteSpace(m))
            .Select(m => m.Trim())
            .ToList();

        if (cleaned.Count < MinMunicipalities)
        {
            return Result<Corridor>.Failure(
                DomainError.Validation(
                    "CORREDOR_VAZIO",
                    "A lista de municípios do corredor não pode ser vazia. Informe entre 1 e 8 municípios."));
        }

        if (cleaned.Count > MaxMunicipalities)
        {
            return Result<Corridor>.Failure(
                DomainError.Validation(
                    "CORREDOR_LIMITE_EXCEDIDO",
                    $"O corredor suporta no máximo {MaxMunicipalities} municípios por avaliação (recebidos: {cleaned.Count})."));
        }

        return Result<Corridor>.Success(new Corridor(cleaned));
    }
}
