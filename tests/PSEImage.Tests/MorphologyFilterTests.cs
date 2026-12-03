using PSEImage.Processing.Imaging;
using PSEImage.Processing.Operations;

namespace PSEImage.Tests;

public class MorphologyFilterTests
{
    [Fact]
    public void DilatacaoQuadradaDeveExpandirPixelBrancoParaNovePosicoes()
    {
        var image = new ImageData(5, 5);
        image.SetPixel(2, 2, 255);

        var filter = new MorphologyFilter();
        ImageData result = filter.Apply(
            image,
            StructuringElements.Create(StructuringElementShape.Square, 3),
            MorphologyOperation.Dilation);

        for (int y = 0; y < 5; y++)
        {
            for (int x = 0; x < 5; x++)
            {
                byte expected = x >= 1 && x <= 3 && y >= 1 && y <= 3
                    ? (byte)255
                    : (byte)0;

                Assert.Equal(expected, result.GetPixel(x, y));
            }
        }

        // O filtro não altera sua entrada.
        Assert.Equal(255, image.GetPixel(2, 2));
        Assert.Equal(0, image.GetPixel(1, 1));
        Assert.NotSame(image, result);
    }

    [Fact]
    public void DilatacaoEmCruzDeveExpandirApenasParaQuatroVizinhosEOCentro()
    {
        var image = new ImageData(5, 5);
        image.SetPixel(2, 2, 255);

        ImageData result = new MorphologyFilter().Apply(
            image,
            StructuringElements.Create(StructuringElementShape.Cross, 3),
            MorphologyOperation.Dilation);

        for (int y = 0; y < 5; y++)
        {
            for (int x = 0; x < 5; x++)
            {
                byte expected = (x == 2 && Math.Abs(y - 2) <= 1) ||
                                (y == 2 && Math.Abs(x - 2) <= 1)
                    ? (byte)255
                    : (byte)0;

                Assert.Equal(expected, result.GetPixel(x, y));
            }
        }
    }

    [Fact]
    public void ErosaoQuadradaDeveReduzirQuadradoTresPorTresAUmPixel()
    {
        var image = new ImageData(5, 5);

        for (int y = 1; y <= 3; y++)
            for (int x = 1; x <= 3; x++)
                image.SetPixel(x, y, 255);

        ImageData result = new MorphologyFilter().Apply(
            image,
            StructuringElements.Create(StructuringElementShape.Square, 3),
            MorphologyOperation.Erosion);

        for (int y = 0; y < 5; y++)
        {
            for (int x = 0; x < 5; x++)
            {
                Assert.Equal(
                    x == 2 && y == 2 ? (byte)255 : (byte)0,
                    result.GetPixel(x, y));
            }
        }

        Assert.Equal(255, image.GetPixel(1, 1));
    }

    [Fact]
    public void ErosaoEmCruzDevePreservarCentroDeUmaCruzBranca()
    {
        var image = new ImageData(5, 5);

        image.SetPixel(2, 2, 255);
        image.SetPixel(2, 1, 255);
        image.SetPixel(2, 3, 255);
        image.SetPixel(1, 2, 255);
        image.SetPixel(3, 2, 255);

        var filter = new MorphologyFilter();
        ImageData cross = filter.Apply(
            image,
            StructuringElements.Create(StructuringElementShape.Cross, 3),
            MorphologyOperation.Erosion);
        ImageData square = filter.Apply(
            image,
            StructuringElements.Create(StructuringElementShape.Square, 3),
            MorphologyOperation.Erosion);

        Assert.Equal(255, cross.GetPixel(2, 2));
        Assert.Equal(0, square.GetPixel(2, 2));
        Assert.Equal(0, cross.GetPixel(1, 2));
    }

    [Theory]
    [InlineData(3)]
    [InlineData(5)]
    [InlineData(7)]
    [InlineData(9)]
    [InlineData(11)]
    public void ElementosDevemTerFormatosETamanhosValidos(int size)
    {
        var square = StructuringElements.Create(StructuringElementShape.Square, size);
        var cross = StructuringElements.Create(StructuringElementShape.Cross, size);

        Assert.Equal(size, square.GetLength(0));
        Assert.Equal(size, cross.GetLength(1));
        Assert.Equal(size * size, square.Cast<bool>().Count(active => active));
        Assert.Equal(size * 2 - 1, cross.Cast<bool>().Count(active => active));
        Assert.True(cross[size / 2, size / 2]);
        Assert.False(cross[0, 0]);
    }

    [Fact]
    public void ExteriorPretoDeveAfetarErosaoMasNaoDilatacaoDePixelIsolado()
    {
        var image = new ImageData(1, 1);
        image.SetPixel(0, 0, 255);
        var element = StructuringElements.Create(StructuringElementShape.Square, 3);
        var filter = new MorphologyFilter();

        Assert.Equal(0, filter.Apply(image, element, MorphologyOperation.Erosion)
            .GetPixel(0, 0));

        Assert.Equal(255, filter.Apply(image, element, MorphologyOperation.Dilation)
            .GetPixel(0, 0));
    }

    [Fact]
    public void DeveTrabalharTambemComTonsDeCinzaPorMinimoEMaximo()
    {
        var image = new ImageData(3, 3);

        for (int y = 0; y < 3; y++)
            for (int x = 0; x < 3; x++)
                image.SetPixel(x, y, 80);

        image.SetPixel(1, 1, 200);

        var element = StructuringElements.Create(StructuringElementShape.Square, 3);
        var filter = new MorphologyFilter();

        Assert.Equal(80, filter.Apply(image, element, MorphologyOperation.Erosion)
            .GetPixel(1, 1));
        Assert.Equal(200, filter.Apply(image, element, MorphologyOperation.Dilation)
            .GetPixel(1, 1));
    }

    [Fact]
    public void DeveRejeitarElementoInvalidoEArgumentosNulos()
    {
        var image = new ImageData(3, 3);
        var filter = new MorphologyFilter();

        Assert.Throws<ArgumentNullException>(() =>
            filter.Apply(null!, new bool[3, 3], MorphologyOperation.Erosion));
        Assert.Throws<ArgumentNullException>(() =>
            filter.Apply(image, null!, MorphologyOperation.Dilation));
        Assert.Throws<ArgumentException>(() =>
            filter.Apply(image, new bool[2, 2], MorphologyOperation.Erosion));
        Assert.Throws<ArgumentException>(() =>
            filter.Apply(image, new bool[3, 3], MorphologyOperation.Dilation));
        // Para isolar a validação da operação, o elemento precisa
        // ser válido e conter ao menos uma posição ativa.
        Assert.Throws<ArgumentOutOfRangeException>(() =>
            filter.Apply(
                image,
                StructuringElements.Create(StructuringElementShape.Square, 3),
                (MorphologyOperation)999));

        Assert.Throws<ArgumentOutOfRangeException>(() =>
            StructuringElements.Create(StructuringElementShape.Square, 4));
        Assert.Throws<ArgumentOutOfRangeException>(() =>
            StructuringElements.Create(StructuringElementShape.Square, 13));
        Assert.Throws<ArgumentOutOfRangeException>(() =>
            StructuringElements.Create((StructuringElementShape)999, 3));
    }
}
