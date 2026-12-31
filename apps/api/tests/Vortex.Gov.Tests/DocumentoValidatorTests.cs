using Vortex.Gov.SharedKernel.Validation;

namespace Vortex.Gov.Tests;

public class DocumentoValidatorTests
{
    [Theory]
    [InlineData("52998224725", true)]
    [InlineData("529.982.247-25", true)]
    [InlineData("11144477735", true)]
    [InlineData("11111111111", false)]
    [InlineData("12345678900", false)]
    [InlineData("123", false)]
    public void CpfValido_DeveValidarCorretamente(string cpf, bool esperado)
    {
        Assert.Equal(esperado, DocumentoValidator.CpfValido(cpf));
    }

    [Theory]
    [InlineData("00000001000136", true)] // Prefeitura de Município Exemplo/CE
    [InlineData("07.384.407/0001-09", true)]
    [InlineData("11222333000181", true)]
    [InlineData("00000000000000", false)]
    [InlineData("11222333000199", false)]
    public void CnpjValido_DeveValidarCorretamente(string cnpj, bool esperado)
    {
        Assert.Equal(esperado, DocumentoValidator.CnpjValido(cnpj));
    }

    [Fact]
    public void MascararCpfLgpd_DeveOcultarInicioEFim()
    {
        var masked = DocumentoValidator.MascararCpfLgpd("52998224725");
        Assert.Equal("***.982.247-**", masked);
    }
}
