using PSEImage.Processing.Imaging;
using PSEImage.Processing.Operations;

namespace PSEImage.Tests;

// Testes dos dois modos do bloco Diferença entre imagens.
public class SubtractImagesTest
{
    [Theory]
    [InlineData(200, 100, 100)]
    [InlineData(100, 200, 100)]
    [InlineData(255, 0, 255)]
    [InlineData(0, 255, 255)]
    [InlineData(125, 125, 0)]
    public void DiferencaAbsolutaDeveCalcularModulo(
        byte pixelA, byte pixelB, byte esperado)
    {
        var imagemA = CriarImagemDeUmPixel(pixelA);
        var imagemB = CriarImagemDeUmPixel(pixelB);

        ImageData resultado = new AbsoluteDifferenceFilter().Apply(imagemA, imagemB);

        Assert.Equal(esperado, resultado.GetPixel(0, 0));
    }

    [Theory]
    [InlineData(200, 100, 100)]
    [InlineData(100, 200, 0)]
    [InlineData(255, 0, 255)]
    [InlineData(0, 255, 0)]
    [InlineData(125, 125, 0)]
    public void SubtracaoSaturadaDeveDescartarResultadosNegativos(
        byte pixelA, byte pixelB, byte esperado)
    {
        var imagemA = CriarImagemDeUmPixel(pixelA);
        var imagemB = CriarImagemDeUmPixel(pixelB);

        ImageData resultado = new SaturatedSubtractionFilter().Apply(imagemA, imagemB);

        Assert.Equal(esperado, resultado.GetPixel(0, 0));
    }

    [Fact]
    public void AmbosFiltrosDevemPercorrerTodasAsColunasEManterDimensoesRetangulares()
    {
        // Imagem 3x2: detecta regressões que usam Height no laço de x.
        var imagemA = new ImageData(3, 2);
        var imagemB = new ImageData(3, 2);

        byte[,] pixelsA =
        {
            { 40, 200, 80 },
            { 255, 0, 100 }
        };

        byte[,] pixelsB =
        {
            { 50, 30, 180 },
            { 0, 255, 100 }
        };

        byte[,] esperadoAbsoluto =
        {
            { 10, 170, 100 },
            { 255, 255, 0 }
        };

        byte[,] esperadoSaturado =
        {
            { 0, 170, 0 },
            { 255, 0, 0 }
        };

        for (int y = 0; y < 2; y++)
        {
            for (int x = 0; x < 3; x++)
            {
                imagemA.SetPixel(x, y, pixelsA[y, x]);
                imagemB.SetPixel(x, y, pixelsB[y, x]);
            }
        }

        var absoluto = new AbsoluteDifferenceFilter().Apply(imagemA, imagemB);
        var saturado = new SaturatedSubtractionFilter().Apply(imagemA, imagemB);

        Assert.Equal(3, absoluto.Width);
        Assert.Equal(2, absoluto.Height);
        Assert.Equal(3, saturado.Width);
        Assert.Equal(2, saturado.Height);

        for (int y = 0; y < 2; y++)
        {
            for (int x = 0; x < 3; x++)
            {
                Assert.Equal(esperadoAbsoluto[y, x], absoluto.GetPixel(x, y));
                Assert.Equal(esperadoSaturado[y, x], saturado.GetPixel(x, y));
            }
        }
    }

    [Fact]
    public void FiltrosNaoDevemAlterarAsImagensOriginais()
    {
        var imagemA = CriarImagemDeUmPixel(80);
        var imagemB = CriarImagemDeUmPixel(200);

        var absoluto = new AbsoluteDifferenceFilter().Apply(imagemA, imagemB);
        var saturado = new SaturatedSubtractionFilter().Apply(imagemA, imagemB);

        Assert.NotSame(imagemA, absoluto);
        Assert.NotSame(imagemB, absoluto);
        Assert.NotSame(imagemA, saturado);
        Assert.NotSame(imagemB, saturado);

        Assert.Equal(80, imagemA.GetPixel(0, 0));
        Assert.Equal(200, imagemB.GetPixel(0, 0));
        Assert.Equal(120, absoluto.GetPixel(0, 0));
        Assert.Equal(0, saturado.GetPixel(0, 0));
    }

    [Fact]
    public void DiferencaAbsolutaDeveSerSimetricaMasSubtracaoSaturadaNao()
    {
        var imagemA = CriarImagemDeUmPixel(50);
        var imagemB = CriarImagemDeUmPixel(200);

        var absoluto = new AbsoluteDifferenceFilter();
        var saturado = new SaturatedSubtractionFilter();

        Assert.Equal(150, absoluto.Apply(imagemA, imagemB).GetPixel(0, 0));
        Assert.Equal(150, absoluto.Apply(imagemB, imagemA).GetPixel(0, 0));

        Assert.Equal(0, saturado.Apply(imagemA, imagemB).GetPixel(0, 0));
        Assert.Equal(150, saturado.Apply(imagemB, imagemA).GetPixel(0, 0));
    }

    [Fact]
    public void AmbosFiltrosDevemRejeitarDimensoesDiferentes()
    {
        var retangular = new ImageData(3, 2);
        var invertida = new ImageData(2, 3);
        var menor = new ImageData(2, 2);
        var absoluto = new AbsoluteDifferenceFilter();
        var saturado = new SaturatedSubtractionFilter();

        // Mesmo número de pixels, mas dimensões diferentes.
        Assert.Throws<ArgumentException>(() => absoluto.Apply(retangular, invertida));
        Assert.Throws<ArgumentException>(() => saturado.Apply(retangular, invertida));

        Assert.Throws<ArgumentException>(() => absoluto.Apply(retangular, menor));
        Assert.Throws<ArgumentException>(() => saturado.Apply(retangular, menor));
    }

    [Fact]
    public void AmbosFiltrosDevemRejeitarEntradasNulas()
    {
        var imagem = CriarImagemDeUmPixel(100);
        var absoluto = new AbsoluteDifferenceFilter();
        var saturado = new SaturatedSubtractionFilter();

        Assert.Throws<ArgumentNullException>(() => absoluto.Apply(null!, imagem));
        Assert.Throws<ArgumentNullException>(() => absoluto.Apply(imagem, null!));
        Assert.Throws<ArgumentNullException>(() => saturado.Apply(null!, imagem));
        Assert.Throws<ArgumentNullException>(() => saturado.Apply(imagem, null!));
    }

    private static ImageData CriarImagemDeUmPixel(byte intensidade)
    {
        var imagem = new ImageData(1, 1);
        imagem.SetPixel(0, 0, intensidade);
        return imagem;
    }
}
