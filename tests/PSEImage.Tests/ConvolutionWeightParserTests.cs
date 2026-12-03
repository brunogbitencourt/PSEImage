using PSEImage.Engine.Nodes;

namespace PSEImage.Tests;

public class ConvolutionWeightParserTests
{
    [Theory]
    [InlineData("1/9", 1.0 / 9.0)]
    [InlineData("-2/3", -2.0 / 3.0)]
    [InlineData("1,5/3", 0.5)]
    [InlineData("1.5/3", 0.5)]
    [InlineData("  1 / 9  ", 1.0 / 9.0)]
    [InlineData("1/-2", -0.5)]
    [InlineData("+3/6", 0.5)]
    [InlineData("0,5", 0.5)]
    [InlineData("0.5", 0.5)]
    [InlineData("-1,25", -1.25)]
    [InlineData("-1.25", -1.25)]
    [InlineData("3", 3.0)]
    [InlineData("1e-2", 0.01)]
    public void DeveInterpretarDecimaisEFracoes(string input, double expected)
    {
        Assert.True(ConvolutionWeightParser.TryParse(input, out double actual));
        Assert.Equal(expected, actual, precision: 12);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("  ")]
    [InlineData("1/0")]
    [InlineData("0/0")]
    [InlineData("1/")]
    [InlineData("/9")]
    [InlineData("1/2/3")]
    [InlineData("1,2.3")]
    [InlineData("1.2,3")]
    [InlineData("1 2")]
    [InlineData("abc")]
    [InlineData("NaN")]
    [InlineData("Infinity")]
    [InlineData("1e309")]
    [InlineData("1e308/0,0000001")]
    public void DeveRejeitarExpressoesInvalidas(string? input)
    {
        Assert.False(ConvolutionWeightParser.TryParse(input, out _));
    }

    [Fact]
    public void DeveConservarFracaoEscritaESeuValorNumerico()
    {
        var parameters = new ConvolutionParameters();

        parameters.SetWeightFromText(1, 1, "1/9");

        // O filtro trabalha com double, sem perder a representação original.
        Assert.Equal(1.0 / 9.0, parameters.Kernel[1, 1], precision: 12);
        Assert.Equal("1/9", parameters.GetWeightText(1, 1));

        // Mesmo resultado, outra escrita: a forma digitada prevalece.
        parameters.SetWeightFromText(1, 1, "0,1111111111111111");
        Assert.Equal("0,1111111111111111", parameters.GetWeightText(1, 1));

        parameters.SetWeightFromText(1, 1, "1/9");
        Assert.Equal("1/9", parameters.GetWeightText(1, 1));
    }

    [Fact]
    public void DevePreservarFracoesAoRedimensionarESelecionarBloco()
    {
        var a = new ConvolutionParameters();
        var b = new ConvolutionParameters();

        a.SetWeightFromText(1, 1, "-2/3");
        a.SetWeightFromText(0, 2, "0,5");

        // 3x3 -> 5x5: os pesos antigos migram mantendo a posição central.
        a.Resize(5);

        Assert.Equal(-2.0 / 3.0, a.Kernel[2, 2], precision: 12);
        Assert.Equal("-2/3", a.GetWeightText(2, 2));
        Assert.Equal("0,5", a.GetWeightText(1, 3));
        Assert.Equal("1", a.GetWeightText(0, 0));
        Assert.Equal(1.0, a.Kernel[0, 0]);

        // O segundo bloco não compartilha os textos nem os valores do primeiro.
        Assert.Equal(1.0, b.Kernel[1, 1]);
        Assert.Equal("1", b.GetWeightText(1, 1));

        a.Resize(3);
        Assert.Equal("-2/3", a.GetWeightText(1, 1));
        Assert.Equal("0,5", a.GetWeightText(0, 2));
    }

    [Fact]
    public void PresetsConhecidosDevemConservarSeusPesosMatematicos()
    {
        var p = new ConvolutionParameters();

        p.SetWeightFromText(1, 1, "1/9");
        p.ApplyPreset(ConvolutionPreset.Mean);

        Assert.Equal(ConvolutionPreset.Mean, p.Preset);
        Assert.Equal(1.0 / 9.0, p.Kernel[1, 1], precision: 12);

        p.ApplyPreset(ConvolutionPreset.Gaussian);
        Assert.Equal(4.0 / 16.0, p.Kernel[1, 1], precision: 12);

        p.ApplyPreset(ConvolutionPreset.Laplacian);
        Assert.Equal(4.0, p.Kernel[1, 1]);

        // Novo modo personalizado é reinicializado com os pesos unitários.
        p.ApplyPreset(ConvolutionPreset.Custom);
        Assert.Equal("1", p.GetWeightText(1, 1));
        Assert.Equal(1.0, p.Kernel[1, 1]);
    }

    [Fact]
    public void EntradaInvalidaNaoPodeMudarAMatriz()
    {
        var parameters = new ConvolutionParameters();
        parameters.SetWeightFromText(1, 1, "1/9");

        Assert.Throws<ArgumentException>(() =>
            parameters.SetWeightFromText(1, 1, "1/0"));

        Assert.Equal(1.0 / 9.0, parameters.Kernel[1, 1], precision: 12);
        Assert.Equal("1/9", parameters.GetWeightText(1, 1));
    }

    [Fact]
    public void DeveExecutarConvolucaoComFracaoNumerica()
    {
        // Um pixel de valor 90 no centro e máscara 3x3 com pesos 1/9:
        // a média no centro deve ser 90 * 1/9 = 10.
        var settings = new ConvolutionParameters();

        for (int y = 0; y < 3; y++)
            for (int x = 0; x < 3; x++)
                settings.SetWeightFromText(y, x, "1/9");

        var input = new PSEImage.Processing.Imaging.ImageData(3, 3);
        input.SetPixel(1, 1, 90);

        var output = new PSEImage.Processing.Operations.ConvolutionFilter()
            .Apply(input, settings.Kernel);

        Assert.Equal(10, output.GetPixel(1, 1));
    }
}
