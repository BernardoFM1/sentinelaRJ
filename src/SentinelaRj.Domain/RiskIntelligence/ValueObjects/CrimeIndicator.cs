using SentinelaRj.Domain.Common;
using SentinelaRj.Domain.RiskIntelligence.Entities;

namespace SentinelaRj.Domain.RiskIntelligence.ValueObjects;

public sealed class CrimeIndicator
{
    private CrimeIndicator(string key, string displayName, Func<MonthlyCrimeRecord, int> selector)
    {
        Key = key;
        DisplayName = displayName;
        Selector = selector;
    }

    public string Key { get; }
    public string DisplayName { get; }
    public Func<MonthlyCrimeRecord, int> Selector { get; }

    public static readonly IReadOnlyList<CrimeIndicator> Allowed =
    [
        new("estelionato", "Estelionato", r => r.Estelionato),
        new("roubo_celular", "Roubo de Celular", r => r.RouboCelular),
        new("roubo_veiculo", "Roubo de Veículo", r => r.RouboVeiculo),
        new("roubo_carga", "Roubo de Carga", r => r.RouboCarga),
        new("roubo_transeunte", "Roubo a Transeunte", r => r.RouboTranseunte),
        new("roubo_comercio", "Roubo a Comércio", r => r.RouboComercio),
        new("roubo_em_coletivo", "Roubo em Coletivo", r => r.RouboEmColetivo),
        new("roubo_rua", "Roubo de Rua", r => r.RouboRua),
        new("total_roubos", "Total de Roubos", r => r.TotalRoubos),
        new("furto_veiculos", "Furto de Veículos", r => r.FurtoVeiculos),
        new("furto_celular", "Furto de Celular", r => r.FurtoCelular),
        new("total_furtos", "Total de Furtos", r => r.TotalFurtos),
        new("extorsao", "Extorsão", r => r.Extorsao),
        new("sequestro_relampago", "Sequestro Relâmpago", r => r.SequestroRelampago),
        new("letalidade_violenta", "Letalidade Violenta", r => r.LetalidadeViolenta),
        new("recuperacao_veiculos", "Recuperação de Veículos", r => r.RecuperacaoVeiculos),
        new("registro_ocorrencias", "Registro de Ocorrências", r => r.RegistroOcorrencias)
    ];

    private static readonly Dictionary<string, CrimeIndicator> Lookup =
        Allowed.ToDictionary(i => i.Key, StringComparer.OrdinalIgnoreCase);

    public static Result<CrimeIndicator> TryParse(string? raw)
    {
        if (string.IsNullOrWhiteSpace(raw))
        {
            return Result<CrimeIndicator>.Failure(
                DomainError.Validation(
                    "INDICADOR_OBRIGATORIO",
                    $"O parâmetro 'indicador' é obrigatório. Indicadores aceitos: {string.Join(", ", Lookup.Keys)}."));
        }

        var normalized = TextNormalizer.Normalize(raw).Replace(' ', '_').Replace('-', '_');
        if (Lookup.TryGetValue(normalized, out var indicator))
            return Result<CrimeIndicator>.Success(indicator);

        return Result<CrimeIndicator>.Failure(
            DomainError.Validation(
                "INDICADOR_INVALIDO",
                $"Indicador '{raw}' não suportado. Indicadores aceitos: {string.Join(", ", Lookup.Keys)}."));
    }
}
