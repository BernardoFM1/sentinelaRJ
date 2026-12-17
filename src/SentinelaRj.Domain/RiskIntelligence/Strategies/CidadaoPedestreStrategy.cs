using SentinelaRj.Domain.RiskIntelligence.Entities;
using SentinelaRj.Domain.RiskIntelligence.ValueObjects;

namespace SentinelaRj.Domain.RiskIntelligence.Strategies;

public sealed class CidadaoPedestreStrategy : IRiskWeightStrategy
{
    public OperationalProfile Profile => OperationalProfile.CidadaoPedestre;

    public double CalculateMonthlyIndex(MonthlyCrimeRecord record) =>
        0.35 * record.RouboTranseunte +
        0.30 * record.RouboCelular +
        0.20 * record.RouboEmColetivo +
        0.15 * record.FurtoCelular;

    public IReadOnlyList<(string Label, Func<MonthlyCrimeRecord, int> Selector, double Weight)> WeightedIndicators { get; } =
    [
        ("roubo a transeunte", r => r.RouboTranseunte, 0.35),
        ("roubo de celular", r => r.RouboCelular, 0.30),
        ("roubo em coletivo", r => r.RouboEmColetivo, 0.20),
        ("furto de celular", r => r.FurtoCelular, 0.15)
    ];

    public IReadOnlyList<string> GetPreventiveGuidance(RiskLevel level) => level switch
    {
        RiskLevel.Critico or RiskLevel.Alto =>
        [
            "Evite utilizar o celular caminhando próximo ao meio-fio, pontos de ônibus ou portas de coletivos.",
            "Cadastre seu aparelho no Celular Seguro e ative bloqueio de tela e proteção de aplicativos bancários.",
            "Em caso de boatos de arrastão em grupos, confirme sempre nos canais oficiais antes de alterar sua rota em pânico."
        ],
        RiskLevel.Moderado =>
        [
            "Mantenha atenção redobrada em embarques de transporte público e locais de grande aglomeração.",
            "Proteja aplicativos financeiros com autenticação biométrica ou senha separada."
        ],
        _ =>
        [
            "Mantenha medidas preventivas cotidianas e guarde os canais oficiais de emergência e registro."
        ]
    };
}
