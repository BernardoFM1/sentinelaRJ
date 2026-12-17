using SentinelaRj.Domain.WhatsApp.Services;
using SentinelaRj.Domain.WhatsApp.ValueObjects;

namespace SentinelaRj.UnitTests;

public sealed class WhatsAppCommandParserTests
{
    private readonly WhatsAppCommandParser _parser = new();

    [Theory]
    [InlineData("ajuda")]
    [InlineData("AJUDA")]
    [InlineData("menu")]
    [InlineData("oi")]
    [InlineData("Olá!")]
    [InlineData("start")]
    [InlineData("/start")]
    [InlineData("/ajuda")]
    [InlineData("?")]
    [InlineData("   ")]
    public void Parse_ComandosDeAjuda_DeveRetornarHelp(string input)
    {
        var result = _parser.Parse(input);

        Assert.Equal(WhatsAppCommandType.Help, result.Type);
    }

    [Theory]
    [InlineData("risco Duque de Caxias", "Duque de Caxias", "entregador_moto")]
    [InlineData("RISCO Duque de Caxias moto", "Duque de Caxias", "entregador_moto")]
    [InlineData("risco São João de Meriti motoboy", "São João de Meriti", "entregador_moto")]
    [InlineData("risco Niterói app", "Niterói", "motorista_app")]
    [InlineData("risco Nova Iguaçu uber", "Nova Iguaçu", "motorista_app")]
    [InlineData("risco Duque de Caxias comércio", "Duque de Caxias", "carga_comercio")]
    [InlineData("risco Belford Roxo carga", "Belford Roxo", "carga_comercio")]
    [InlineData("risco São Gonçalo pedestre", "São Gonçalo", "cidadao_pedestre")]
    [InlineData("risco Nilópolis cidadão", "Nilópolis", "cidadao_pedestre")]
    public void Parse_RiscoComOuSemPerfilEAcentos_DeveExtrairMunicipioEPerfil(
        string input,
        string expectedCity,
        string expectedProfile)
    {
        var result = _parser.Parse(input);

        Assert.Equal(WhatsAppCommandType.MunicipalityRisk, result.Type);
        Assert.Equal(expectedCity, result.MunicipalityName);
        Assert.Equal(expectedProfile, result.Profile);
    }

    [Fact]
    public void Parse_CorredorComVirgulasSemPerfil_DeveUsarPerfilPadrao()
    {
        var result = _parser.Parse("corredor Nova Iguaçu, Duque de Caxias, Rio de Janeiro");

        Assert.Equal(WhatsAppCommandType.CorridorRisk, result.Type);
        Assert.Equal("entregador_moto", result.Profile);
        Assert.Equal(["Nova Iguaçu", "Duque de Caxias", "Rio de Janeiro"], result.CorridorMunicipalities);
    }

    [Theory]
    [InlineData("corredor Belford Roxo; São João de Meriti; Nilópolis | carga", "carga_comercio")]
    [InlineData("corredor Niterói -> São Gonçalo -> Rio de Janeiro | app", "motorista_app")]
    [InlineData("CORREDOR Nova Iguaçu -> Duque de Caxias | cidadão", "cidadao_pedestre")]
    public void Parse_CorredorComMultiplosSeparadoresEPerfil_DeveExtrairCidadesEPerfil(
        string input,
        string expectedProfile)
    {
        var result = _parser.Parse(input);

        Assert.Equal(WhatsAppCommandType.CorridorRisk, result.Type);
        Assert.Equal(expectedProfile, result.Profile);
        Assert.NotNull(result.CorridorMunicipalities);
        Assert.True(result.CorridorMunicipalities!.Count >= 2);
    }

    [Theory]
    [InlineData("verificar URGENTE arrastão em Duque de Caxias", "URGENTE arrastão em Duque de Caxias")]
    [InlineData("Checar Link suspeito http://bit.ly/alerta-rj", "Link suspeito http://bit.ly/alerta-rj")]
    public void Parse_VerificarOuChecarExplicito_DeveRemoverPrefixo(string input, string expectedText)
    {
        var result = _parser.Parse(input);

        Assert.Equal(WhatsAppCommandType.VerifyAlert, result.Type);
        Assert.Equal(expectedText, result.AlertText);
    }

    [Fact]
    public void Parse_TextoLivre_DeveFazerFallbackParaVerifyAlert()
    {
        const string freeText = "URGENTE REPASSEM!! Toque de recolher agora em Nova Iguaçu!!";

        var result = _parser.Parse(freeText);

        Assert.Equal(WhatsAppCommandType.VerifyAlert, result.Type);
        Assert.Equal(freeText, result.AlertText);
    }
}
