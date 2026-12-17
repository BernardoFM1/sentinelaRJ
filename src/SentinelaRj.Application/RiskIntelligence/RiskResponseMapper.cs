using SentinelaRj.Application.RiskIntelligence.DTOs;
using SentinelaRj.Domain.Common;
using SentinelaRj.Domain.RiskIntelligence.ValueObjects;

namespace SentinelaRj.Application.RiskIntelligence;

internal static class RiskResponseMapper
{
    public const string DataSourceAttribution =
        "ISP-RJ — BaseMunicipioMensal.csv (dados públicos agregados sem dados pessoais)";

    public static OfficialChannelDto ToDto(OfficialChannel channel) =>
        new(channel.Name, channel.Type, channel.Url, channel.Contact, channel.Description);

    public static MunicipalityRiskResponse ToDto(
        MunicipalityRiskAssessment assessment,
        IReadOnlyList<OfficialChannel> officialChannels) =>
        new(
            Municipio: assessment.Municipality.Name,
            Regiao: assessment.Municipality.Region,
            Perfil: assessment.Profile.Value,
            PerfilDescricao: assessment.Profile.DisplayName,
            JanelaMeses: assessment.WindowMonths,
            PeriodoAnalisado: assessment.AnalyzedPeriod,
            Score: assessment.Score.Value,
            Nivel: assessment.Score.Level.ToApiString(),
            SemRegistros: !assessment.HasRecords,
            Componentes: new RiskComponentsDto(
                assessment.Components.StatePercentile,
                assessment.Components.TrendPercentage,
                assessment.Components.LastMonthZScore),
            PrincipaisIndicadores: new MainIndicatorsDto(
                assessment.Indicators.RouboVeiculo,
                assessment.Indicators.RouboCelular,
                assessment.Indicators.RouboTranseunte,
                assessment.Indicators.RouboEmColetivo,
                assessment.Indicators.RouboCarga,
                assessment.Indicators.RouboComercio,
                assessment.Indicators.FurtoCelular,
                assessment.Indicators.Estelionato,
                assessment.Indicators.SequestroRelampago),
            Fatores: assessment.Factors.Select(f => f.Description).ToList(),
            OrientacoesPreventivas: assessment.PreventiveGuidance,
            CanaisOficiais: officialChannels.Select(ToDto).ToList(),
            FonteDados: DataSourceAttribution);
}
