using SentinelaRj.Domain.RiskIntelligence.Entities;
using SentinelaRj.Domain.RiskIntelligence.ValueObjects;

namespace SentinelaRj.Domain.RiskIntelligence.Strategies;

public sealed class MotoristaAppStrategy : IRiskWeightStrategy
{
    public OperationalProfile Profile => OperationalProfile.MotoristaApp;

    public double CalculateMonthlyIndex(MonthlyCrimeRecord record) =>
        0.45 * record.RouboVeiculo +
        0.30 * record.RouboCelular +
        0.15 * record.RouboTranseunte +
        0.10 * record.SequestroRelampago;

    public IReadOnlyList<(string Label, Func<MonthlyCrimeRecord, int> Selector, double Weight)> WeightedIndicators { get; } =
    [
        ("roubo de veículo", r => r.RouboVeiculo, 0.45),
        ("roubo de celular", r => r.RouboCelular, 0.30),
        ("roubo a transeunte", r => r.RouboTranseunte, 0.15),
        ("sequestro relâmpago", r => r.SequestroRelampago, 0.10)
    ];

    public IReadOnlyList<string> GetPreventiveGuidance(RiskLevel level) => level switch
    {
        RiskLevel.Critico or RiskLevel.Alto =>
        [
            "Evite aguardar embarques estacionado em vias pouco movimentadas; prefira pontos com comércio aberto.",
            "Verifique o histórico do passageiro e a rota antes de aceitar corridas noturnas em trechos críticos.",
            "Mantenha compartilhamento de rota ativo com contato de confiança e vidros fechados em retenções."
        ],
        RiskLevel.Moderado =>
        [
            "Redobre a atenção em embarques noturnos e verifique desvios sugeridos pelo GPS antes de segui-los.",
            "Mantenha o aplicativo de rastreamento e bloqueio de celular configurados."
        ],
        _ =>
        [
            "Siga as boas práticas padrão de embarque e mantenha canais oficiais de emergência salvos."
        ]
    };
}
