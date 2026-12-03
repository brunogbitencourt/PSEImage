using PSEImage.Processing.Imaging;
using PSEImage.Processing.Operations;

namespace PSEImage.Tests;

public class NearestNeighborResizeFilterTests
{
    [Fact]
    public void DimensoesIguaisDevemRetornarMesmaInstanciaSemInterpolar()
    {
        var image = new ImageData(2, 3);
        image.SetPixel(1, 2, 183);

        ImageData resized = new NearestNeighborResizeFilter().Apply(image, 2, 3);

        // Retornar a mesma referência comprova que nenhum novo pixel foi calculado.
        Assert.Same(image, resized);
        Assert.Equal(183, resized.GetPixel(1, 2));
    }

    [Fact]
    public void AmpliacaoDeveRepetirPixelsSemCriarValoresIntermediarios()
    {
        var image = new ImageData(2, 2);
        image.SetPixel(0, 0, 10);
        image.SetPixel(1, 0, 40);
        image.SetPixel(0, 1, 100);
        image.SetPixel(1, 1, 230);

        ImageData resized = new NearestNeighborResizeFilter().Apply(image, 4, 4);

        byte[,] expected =
        {
            { 10, 10, 40, 40 },
            { 10, 10, 40, 40 },
            { 100, 100, 230, 230 },
            { 100, 100, 230, 230 }
        };

        Assert.Equal(4, resized.Width);
        Assert.Equal(4, resized.Height);
        Assert.NotSame(image, resized);

        for (int y = 0; y < 4; y++)
            for (int x = 0; x < 4; x++)
                Assert.Equal(expected[y, x], resized.GetPixel(x, y));

        Assert.Equal(10, image.GetPixel(0, 0));
        Assert.Equal(230, image.GetPixel(1, 1));
    }

    [Fact]
    public void ReducaoDeveSelecionarVizinhosMaisProximosSemCalcularMedia()
    {
        var image = new ImageData(4, 4);
        for (int y = 0; y < 4; y++)
            for (int x = 0; x < 4; x++)
                image.SetPixel(x, y, (byte)(10 * y + x));

        ImageData resized = new NearestNeighborResizeFilter().Apply(image, 2, 2);

        // Para 4x4 -> 2x2, centros dos pixels de destino mapeiam
        // para os índices 1 e 3 da imagem original.
        Assert.Equal(11, resized.GetPixel(0, 0));
        Assert.Equal(13, resized.GetPixel(1, 0));
        Assert.Equal(31, resized.GetPixel(0, 1));
        Assert.Equal(33, resized.GetPixel(1, 1));
    }

    [Fact]
    public void DeveAjustarLarguraEAlturaIndependentemente()
    {
        var image = new ImageData(2, 3);
        image.SetPixel(0, 0, 5);
        image.SetPixel(1, 0, 15);
        image.SetPixel(0, 1, 25);
        image.SetPixel(1, 1, 35);
        image.SetPixel(0, 2, 45);
        image.SetPixel(1, 2, 55);

        ImageData resized = new NearestNeighborResizeFilter().Apply(image, 4, 2);

        Assert.Equal(4, resized.Width);
        Assert.Equal(2, resized.Height);
        Assert.Equal(5, resized.GetPixel(0, 0));
        Assert.Equal(15, resized.GetPixel(3, 0));
        Assert.Equal(45, resized.GetPixel(0, 1));
        Assert.Equal(55, resized.GetPixel(3, 1));
    }

    [Fact]
    public void DeveValidarImagemEDimensoesDoDestino()
    {
        var image = new ImageData(2, 2);
        var resize = new NearestNeighborResizeFilter();

        Assert.Throws<ArgumentNullException>(() => resize.Apply(null!, 2, 2));
        Assert.Throws<ArgumentOutOfRangeException>(() => resize.Apply(image, 0, 2));
        Assert.Throws<ArgumentOutOfRangeException>(() => resize.Apply(image, 2, -1));
    }
}
