using SentinelaRj.Domain.RiskIntelligence.Entities;
using SentinelaRj.Domain.RiskIntelligence.ValueObjects;

namespace SentinelaRj.Domain.RiskIntelligence.Strategies;

public sealed class CargaComercioStrategy : IRiskWeightStrategy
{
    public OperationalProfile Profile => OperationalProfile.CargaComercio;

    public double CalculateMonthlyIndex(MonthlyCrimeRecord record) =>
        0.40 * record.RouboCarga +
        0.30 * record.RouboComercio +
        0.30 * record.Estelionato;

    public IReadOnlyList<(string Label, Func<MonthlyCrimeRecord, int> Selector, double Weight)> WeightedIndicators { get; } =
    [
        ("roubo de carga", r => r.RouboCarga, 0.40),
        ("roubo a comércio", r => r.RouboComercio, 0.30),
        ("estelionato", r => r.Estelionato, 0.30)
    ];

    public IReadOnlyList<string> GetPreventiveGuidance(RiskLevel level) => level switch
    {
        RiskLevel.Critico or RiskLevel.Alto =>
        [
            "Fracionamento de janelas de carga/descarga e variação de horários reduzem previsibilidade em trechos críticos.",
            "Valide comprovantes de Pix diretamente no extrato bancário — nunca libere mercadoria apenas com print.",
            "Treine a equipe para identificar boletos falsos, golpes de fornecedor e engenharia social via WhatsApp."
        ],
        RiskLevel.Moderado =>
        [
            "Confirme pagamentos eletrônicos no aplicativo oficial do banco antes de concluir vendas ou entregas.",
            "Mantenha registro de ocorrências atualizado na PCERJ para orientar o policiamento local."
        ],
        _ =>
        [
            "Mantenha rotinas de verificação de Pix/boletos e protocolos regulares de recebimento de mercadorias."
        ]
    };
}
