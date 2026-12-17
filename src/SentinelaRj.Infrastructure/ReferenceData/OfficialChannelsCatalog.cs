using SentinelaRj.Domain.Common;

namespace SentinelaRj.Infrastructure.ReferenceData;

public sealed class OfficialChannelsCatalog : IOfficialChannelsProvider
{
    private static readonly IReadOnlyList<OfficialChannel> RiskChannels =
    [
        new(
            Name: "Delegacia Online PCERJ",
            Type: "Registro de Ocorrência",
            Url: "https://delegaciaonline.pcivil.rj.gov.br/",
            Description: "Registro eletrônico de boletins de ocorrência da Polícia Civil do RJ (roubo ou furto de veículos exige comparecimento a delegacia física)."),
        new(
            Name: "Disque Denúncia RJ",
            Type: "Denúncia Anônima",
            Url: "https://www.disquedenuncia.org.br/",
            Contact: "(21) 2253-1177",
            Description: "Canal seguro e anônimo para denúncias em todo o Estado do Rio de Janeiro."),
        new(
            Name: "Polícia Militar RJ (PMERJ)",
            Type: "Emergência",
            Url: "https://portal.pmerj.rj.gov.br/",
            Contact: "190",
            Description: "Acionamento imediato de emergência policial."),
        new(
            Name: "Banco Central — MED (Golpes Pix)",
            Type: "Bloqueio de Golpe Pix",
            Url: "https://www.bcb.gov.br/meubc/faqs/p/o-que-e-e-como-funciona-o-mecanismo-especial-de-devolucao-med",
            Description: "Orientação oficial sobre o Mecanismo Especial de Devolução em caso de golpe via Pix.")
    ];

    private static readonly IReadOnlyList<OfficialChannel> AlertConfirmationChannels =
    [
        new(
            Name: "Polícia Civil RJ (PCERJ)",
            Type: "Canal Oficial",
            Url: "https://www.policiacivil.rj.gov.br/",
            Description: "Comunicados oficiais e serviços da Polícia Civil do RJ."),
        new(
            Name: "Polícia Militar RJ (PMERJ)",
            Type: "Canal Oficial / Emergência",
            Url: "https://portal.pmerj.rj.gov.br/",
            Contact: "190",
            Description: "Portal institucional da Secretaria de Estado de Polícia Militar."),
        new(
            Name: "ISP-RJ Dados Abertos",
            Type: "Estatísticas Oficiais",
            Url: "https://www.ispdados.rj.gov.br/",
            Description: "Base oficial de estatísticas de segurança pública do Estado do RJ."),
        new(
            Name: "Defesa Civil RJ",
            Type: "Alertas e Emergências",
            Url: "https://www.defesacivil.rj.gov.br/",
            Contact: "199",
            Description: "Alertas oficiais de emergência e defesa civil no RJ."),
        new(
            Name: "Disque Denúncia RJ",
            Type: "Denúncia Anônima",
            Url: "https://www.disquedenuncia.org.br/",
            Contact: "(21) 2253-1177",
            Description: "Canal de denúncia anônima no Rio de Janeiro."),
        new(
            Name: "Banco Central — MED (Golpes Pix)",
            Type: "Contestação Pix",
            Url: "https://www.bcb.gov.br/meubc/faqs/p/o-que-e-e-como-funciona-o-mecanismo-especial-de-devolucao-med",
            Description: "Procedimento oficial em caso de transferência Pix fraudulenta.")
    ];

    public IReadOnlyList<OfficialChannel> GetRiskChannels() => RiskChannels;

    public IReadOnlyList<OfficialChannel> GetAlertConfirmationChannels() => AlertConfirmationChannels;

    public IReadOnlyList<OfficialChannel> GetAllChannels() =>
        RiskChannels.Concat(AlertConfirmationChannels)
            .GroupBy(c => c.Name)
            .Select(g => g.First())
            .ToList();
}
