using SentinelaRj.Domain.AlertSentinel.Services;

namespace SentinelaRj.UnitTests;

public sealed class PiiScrubberTests
{
    private readonly PiiScrubber _scrubber = new();

    [Theory]
    [InlineData("Meu CPF é 123.456.789-01 para confirmar.", "Meu CPF é [CPF_REMOVIDO] para confirmar.")]
    [InlineData("Envie o CPF 98765432100 agora", "Envie o CPF [CPF_REMOVIDO] agora")]
    public void Scrub_DeveRemoverCpf(string input, string expected)
    {
        var result = _scrubber.Scrub(input);

        Assert.True(result.PiiWasRemoved);
        Assert.Contains("CPF", result.RemovedPiiTypes);
        Assert.Equal(expected, result.Text);
    }

    [Theory]
    [InlineData("Ligue para (21) 99876-5432 urgente", "[TELEFONE_REMOVIDO]")]
    [InlineData("Contato +55 21 98765-4321 no WhatsApp", "[TELEFONE_REMOVIDO]")]
    [InlineData("Fale no 99123-4567 agora", "[TELEFONE_REMOVIDO]")]
    public void Scrub_DeveRemoverTelefoneBr(string input, string expectedPlaceholder)
    {
        var result = _scrubber.Scrub(input);

        Assert.True(result.PiiWasRemoved);
        Assert.Contains("TELEFONE", result.RemovedPiiTypes);
        Assert.Contains(expectedPlaceholder, result.Text);
        Assert.DoesNotContain("99876", result.Text);
        Assert.DoesNotContain("98765", result.Text);
        Assert.DoesNotContain("99123", result.Text);
    }

    [Fact]
    public void Scrub_DeveRemoverEmail()
    {
        var result = _scrubber.Scrub("Envie comprovante para joao.silva@exemplo.com.br imediatamente.");

        Assert.True(result.PiiWasRemoved);
        Assert.Contains("EMAIL", result.RemovedPiiTypes);
        Assert.Equal("Envie comprovante para [EMAIL_REMOVIDO] imediatamente.", result.Text);
    }

    [Theory]
    [InlineData("Carro suspeito placa ABC-1234 passando na avenida", "Carro suspeito placa [PLACA_REMOVIDA] passando na avenida")]
    [InlineData("Moto placa RIO2A19 vista em Duque de Caxias", "Moto placa [PLACA_REMOVIDA] vista em Duque de Caxias")]
    public void Scrub_DeveRemoverPlacaVeicularAntigaEMercosul(string input, string expected)
    {
        var result = _scrubber.Scrub(input);

        Assert.True(result.PiiWasRemoved);
        Assert.Contains("PLACA_VEICULAR", result.RemovedPiiTypes);
        Assert.Equal(expected, result.Text);
    }

    [Fact]
    public void Scrub_DeveManterTextoLimpoSemAlteracoes()
    {
        var input = "Comunicado oficial do ISP-RJ disponível em https://www.ispdados.rj.gov.br/ em 16/12/2026.";
        var result = _scrubber.Scrub(input);

        Assert.False(result.PiiWasRemoved);
        Assert.Empty(result.RemovedPiiTypes);
        Assert.Equal(input, result.Text);
    }

    [Theory]
    [InlineData("Série histórica oficial ISP-RJ de 2014-2026 sem alteração.")]
    [InlineData("Dados atualizados em nov 2026 e jan 2026 no portal oficial.")]
    [InlineData("Balanço do ano 2026 em formato ISO-8859-1 seguindo RFC 7807.")]
    [InlineData("Relatório consolidado de OUT 2026 a NOV 2026.")]
    public void Scrub_NaoDeveGerarFalsoPositivoParaAnosMesesENormas(string input)
    {
        var result = _scrubber.Scrub(input);

        Assert.False(result.PiiWasRemoved);
        Assert.Empty(result.RemovedPiiTypes);
        Assert.Equal(input, result.Text);
    }
}
