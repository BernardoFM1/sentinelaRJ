using SentinelaRj.Domain.RiskIntelligence.Entities;
using SentinelaRj.Domain.RiskIntelligence.ValueObjects;

namespace SentinelaRj.Domain.RiskIntelligence.Strategies;

public sealed class EntregadorMotoStrategy : IRiskWeightStrategy
{
    public OperationalProfile Profile => OperationalProfile.EntregadorMoto;

    public double CalculateMonthlyIndex(MonthlyCrimeRecord record) =>
        0.40 * record.RouboVeiculo +
        0.35 * record.RouboCelular +
        0.25 * record.RouboTranseunte;

    public IReadOnlyList<(string Label, Func<MonthlyCrimeRecord, int> Selector, double Weight)> WeightedIndicators { get; } =
    [
        ("roubo de veículo", r => r.RouboVeiculo, 0.40),
        ("roubo de celular", r => r.RouboCelular, 0.35),
        ("roubo a transeunte", r => r.RouboTranseunte, 0.25)
    ];

    public IReadOnlyList<string> GetPreventiveGuidance(RiskLevel level) => level switch
    {
        RiskLevel.Critico or RiskLevel.Alto =>
        [
            "Priorize vias principais bem iluminadas e evite paradas prolongadas com o celular exposto no guidão.",
            "Ative o cadastro no Celular Seguro (MJSP) e mantenha rastreamento/bloqueio remoto ativo na moto.",
            "Confirme o endereço de entrega antes de entrar em vias secundárias ou com baixa circulação."
        ],
        RiskLevel.Moderado =>
        [
            "Mantenha o celular fora de exposição desnecessária em semáforos e pontos de coleta.",
            "Combine a entrega na portaria em horários de menor movimento."
        ],
        _ =>
        [
            "Mantenha cuidados preventivos habituais e registre ocorrências pela Delegacia Online PCERJ caso necessário."
        ]
    };
}
