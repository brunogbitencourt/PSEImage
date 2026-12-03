using PSEImage.Processing.Imaging;
using PSEImage.Processing.Operations;

namespace PSEImage.Tests;

public class ConvolutionFilterTests
{
    [Fact]
    public void MediaTresPorTresDeveCalcularTodosPixelsEReplicarBordas()
    {
        // Imagem com um pixel central de 90 e outro de 180 no canto.
        // Permite verificar TODOS os nove resultados, inclusive bordas.
        var input = new ImageData(3, 3);
        input.SetPixel(1, 1, 90);
        input.SetPixel(2, 2, 180);

        ImageData output = new ConvolutionFilter().Apply(
            input, ConvolutionKernels.Mean(3));

        byte[,] expected =
        {
            { 10, 10, 10 },
            { 10, 30, 50 },
            { 10, 50, 90 }
        };

        for (int y = 0; y < 3; y++)
            for (int x = 0; x < 3; x++)
                Assert.Equal(expected[y, x], output.GetPixel(x, y));

        Assert.Equal(90, input.GetPixel(1, 1));
        Assert.Equal(180, input.GetPixel(2, 2));
        Assert.NotSame(input, output);
    }

    [Theory]
    [InlineData(3)]
    [InlineData(5)]
    [InlineData(7)]
    [InlineData(9)]
    [InlineData(11)]
    public void MediaDeQualquerTamanhoDevePreservarImagemConstante(int size)
    {
        // A repetição das bordas impede escurecimento dos cantos.
        var image = new ImageData(2, 3);
        for (int y = 0; y < image.Height; y++)
            for (int x = 0; x < image.Width; x++)
                image.SetPixel(x, y, 120);

        ImageData result = new ConvolutionFilter().Apply(
            image, ConvolutionKernels.Mean(size));

        Assert.Equal(image.Width, result.Width);
        Assert.Equal(image.Height, result.Height);
        for (int y = 0; y < image.Height; y++)
            for (int x = 0; x < image.Width; x++)
                Assert.Equal(120, result.GetPixel(x, y));
    }

    [Theory]
    [InlineData(3)]
    [InlineData(5)]
    [InlineData(7)]
    [InlineData(9)]
    [InlineData(11)]
    public void GaussianoDeveSerNormalizadoESuavizarImagemConstante(int size)
    {
        double[,] kernel = ConvolutionKernels.Gaussian(size);
        double sum = kernel.Cast<double>().Sum();

        Assert.Equal(1.0, sum, precision: 10);

        var input = new ImageData(1, 1);
        input.SetPixel(0, 0, 85);

        ImageData result = new ConvolutionFilter().Apply(input, kernel);

        Assert.Equal(85, result.GetPixel(0, 0));
    }

    [Fact]
    public void MascaraAssimetricaDeveSerInvertidaNaConvolucao()
    {
        var image = new ImageData(3, 3);
        image.SetPixel(0, 0, 10);
        image.SetPixel(2, 2, 90);

        // Um peso no canto superior esquerdo do KERNEL deve ler
        // o pixel INFERIOR DIREITO em convolução matemática.
        double[,] kernel =
        {
            { 1, 0, 0 },
            { 0, 0, 0 },
            { 0, 0, 0 }
        };

        ImageData result = new ConvolutionFilter().Apply(image, kernel);

        Assert.Equal(90, result.GetPixel(1, 1));
    }

    [Theory]
    [InlineData(3)]
    [InlineData(5)]
    [InlineData(7)]
    [InlineData(9)]
    [InlineData(11)]
    public void LaplacianoMaiorDevePreservarRegioesConstantes(int size)
    {
        double[,] kernel = ConvolutionKernels.Laplacian(size);
        Assert.Equal(size, kernel.GetLength(0));
        Assert.Equal(size, kernel.GetLength(1));
        Assert.InRange(Math.Abs(kernel.Cast<double>().Sum()), 0, 1e-10);

        var image = new ImageData(2, 2);
        for (int y = 0; y < 2; y++)
            for (int x = 0; x < 2; x++)
                image.SetPixel(x, y, 100);

        var result = new ConvolutionFilter().Apply(image, kernel, useAbsoluteValue: true);

        for (int y = 0; y < 2; y++)
            for (int x = 0; x < 2; x++)
                Assert.Equal(0, result.GetPixel(x, y));
    }

    [Fact]
    public void KernelIdentidadeDevePreservarImagemRetangular()
    {
        var image = new ImageData(3, 2);
        image.SetPixel(0, 0, 7);
        image.SetPixel(1, 0, 42);
        image.SetPixel(2, 0, 255);
        image.SetPixel(0, 1, 0);
        image.SetPixel(1, 1, 120);
        image.SetPixel(2, 1, 200);

        double[,] identity =
        {
            { 0, 0, 0 },
            { 0, 1, 0 },
            { 0, 0, 0 }
        };

        ImageData result = new ConvolutionFilter().Apply(image, identity);

        Assert.Equal(3, result.Width);
        Assert.Equal(2, result.Height);

        for (int y = 0; y < image.Height; y++)
            for (int x = 0; x < image.Width; x++)
                Assert.Equal(image.GetPixel(x, y), result.GetPixel(x, y));
    }

    [Fact]
    public void LaplacianoDeveTratarRespostasNegativasEPositivas()
    {
        var image = new ImageData(3, 3);

        // Centro escuro cercado por vizinhos claros:
        // 4 * 0 - 4 * 100 = -400.
        image.SetPixel(0, 1, 100);
        image.SetPixel(1, 0, 100);
        image.SetPixel(2, 1, 100);
        image.SetPixel(1, 2, 100);

        var filter = new ConvolutionFilter();
        double[,] laplacian = ConvolutionKernels.Laplacian();

        Assert.Equal(0, filter.Apply(image, laplacian).GetPixel(1, 1));
        Assert.Equal(255, filter.Apply(image, laplacian, useAbsoluteValue: true)
            .GetPixel(1, 1));

        // Centro claro cercado por vizinhos escuros:
        // 4 * 100 = 400, saturado para 255.
        var inverse = new ImageData(3, 3);
        inverse.SetPixel(1, 1, 100);
        Assert.Equal(255, filter.Apply(inverse, laplacian).GetPixel(1, 1));
    }

    [Fact]
    public void DeveRejeitarParametrosInvalidos()
    {
        var image = new ImageData(3, 3);
        var filter = new ConvolutionFilter();

        Assert.Throws<ArgumentNullException>(() => filter.Apply(null!, new double[3, 3]));
        Assert.Throws<ArgumentNullException>(() => filter.Apply(image, null!));

        Assert.Throws<ArgumentException>(() => filter.Apply(image, new double[2, 2]));
        Assert.Throws<ArgumentException>(() => filter.Apply(image, new double[0, 3]));

        var invalid = new double[3, 3];
        invalid[0, 0] = double.NaN;
        Assert.Throws<ArgumentException>(() => filter.Apply(image, invalid));
        invalid[0, 0] = double.PositiveInfinity;
        Assert.Throws<ArgumentException>(() => filter.Apply(image, invalid));
    }
}
