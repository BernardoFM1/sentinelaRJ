using SentinelaRj.Domain.Common;

namespace SentinelaRj.Domain.RiskIntelligence.ValueObjects;

public sealed record OperationalProfile
{
    public static readonly OperationalProfile EntregadorMoto = new(
        "entregador_moto",
        "Entregador / Motoboy",
        "Prioriza exposição a roubo de veículo, roubo de celular e roubo a transeunte em deslocamentos rápidos.");

    public static readonly OperationalProfile MotoristaApp = new(
        "motorista_app",
        "Motorista de Aplicativo",
        "Prioriza roubo de veículo, roubo de celular, roubo a transeunte e sequestro relâmpago.");

    public static readonly OperationalProfile CargaComercio = new(
        "carga_comercio",
        "Carga e Comércio Local",
        "Prioriza roubo de carga, roubo a estabelecimento comercial e estelionato.");

    public static readonly OperationalProfile CidadaoPedestre = new(
        "cidadao_pedestre",
        "Cidadão / Pedestre",
        "Prioriza roubo a transeunte, roubo de celular, roubo em coletivo e furto de celular.");

    public static readonly IReadOnlyList<OperationalProfile> All =
    [
        EntregadorMoto,
        MotoristaApp,
        CargaComercio,
        CidadaoPedestre
    ];

    private static readonly Dictionary<string, OperationalProfile> Lookup =
        All.ToDictionary(p => p.Value, StringComparer.OrdinalIgnoreCase);

    private OperationalProfile(string value, string displayName, string description)
    {
        Value = value;
        DisplayName = displayName;
        Description = description;
    }

    public string Value { get; }
    public string DisplayName { get; }
    public string Description { get; }

    public static Result<OperationalProfile> TryParse(string? raw)
    {
        if (string.IsNullOrWhiteSpace(raw))
        {
            return Result<OperationalProfile>.Failure(
                DomainError.Validation(
                    "PERFIL_OBRIGATORIO",
                    $"O parâmetro 'perfil' é obrigatório. Valores aceitos: {string.Join(", ", Lookup.Keys)}."));
        }

        var normalized = TextNormalizer.Normalize(raw).Replace(' ', '_').Replace('-', '_');
        if (Lookup.TryGetValue(normalized, out var profile))
            return Result<OperationalProfile>.Success(profile);

        return Result<OperationalProfile>.Failure(
            DomainError.Validation(
                "PERFIL_INVALIDO",
                $"Perfil operacional '{raw}' inválido. Valores aceitos: {string.Join(", ", Lookup.Keys)}."));
    }

    public override string ToString() => Value;
}
