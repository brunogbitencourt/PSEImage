using PSEImage.Processing.Imaging;
using PSEImage.Processing.Operations;

namespace PSEImage.Tests;

public class MedianFilterTests
{
    [Fact]
    public void DeveRemoverRuidoSalIsoladoSemAlterarImagemOriginal()
    {
        // Oito pixels de intensidade 50 e apenas um pixel branco.
        // A mediana é 50, enquanto a média seria aproximadamente 73.
        var input = CreateConstantImage(3, 3, 50);
        input.SetPixel(1, 1, 255);

        ImageData result = new MedianFilter().Apply(input, 3);

        Assert.Equal(50, result.GetPixel(1, 1));
        Assert.Equal(50, result.GetPixel(0, 0));
        Assert.Equal(255, input.GetPixel(1, 1));
        Assert.NotSame(input, result);
    }

    [Fact]
    public void DeveRemoverRuidoPimentaIsolado()
    {
        var input = CreateConstantImage(3, 3, 140);
        input.SetPixel(1, 1, 0);

        var output = new MedianFilter().Apply(input, 3);

        Assert.Equal(140, output.GetPixel(1, 1));
        Assert.Equal(0, input.GetPixel(1, 1));
    }

    [Fact]
    public void DeveReplicarBordasAoCalcularOCantoDaImagem()
    {
        var input = CreateConstantImage(2, 2, 100);
        input.SetPixel(0, 0, 0);

        // Com replicação, a janela do canto (0,0) é:
        // 0   0 100
        // 0   0 100
        // 100 100 100
        // Há cinco intensidades 100, logo a mediana é 100.
        var output = new MedianFilter().Apply(input, 3);

        Assert.Equal(100, output.GetPixel(0, 0));
        Assert.Equal(100, output.GetPixel(1, 0));
        Assert.Equal(100, output.GetPixel(0, 1));
        Assert.Equal(100, output.GetPixel(1, 1));
    }

    [Theory]
    [InlineData(3)]
    [InlineData(5)]
    [InlineData(7)]
    [InlineData(9)]
    [InlineData(11)]
    public void DeveCoincidirComOrdenacaoConvencionalEmTodosOsPixels(int size)
    {
        // Compara a versão otimizada por histograma com uma referência
        // simples que ordena a janela inteira; também valida bordas,
        // janelas maiores que a imagem e imagens retangulares.
        var input = new ImageData(5, 4);

        for (int y = 0; y < input.Height; y++)
        {
            for (int x = 0; x < input.Width; x++)
            {
                input.SetPixel(x, y, (byte)((53 * x + 79 * y + x * y) % 256));
            }
        }

        ImageData output = new MedianFilter().Apply(input, size);

        Assert.Equal(input.Width, output.Width);
        Assert.Equal(input.Height, output.Height);

        for (int y = 0; y < input.Height; y++)
        {
            for (int x = 0; x < input.Width; x++)
            {
                byte expected = MedianBySorting(input, x, y, size);
                Assert.Equal(expected, output.GetPixel(x, y));
            }
        }
    }

    [Theory]
    [InlineData(3)]
    [InlineData(5)]
    [InlineData(11)]
    public void DevePreservarImagemDeUmPixel(int size)
    {
        // Mesmo em uma imagem 1x1, todas as posições fora da imagem
        // replicam o único pixel disponível.
        var input = CreateConstantImage(1, 1, 173);

        ImageData output = new MedianFilter().Apply(input, size);

        Assert.Equal(173, output.GetPixel(0, 0));
        Assert.NotSame(input, output);
    }

    [Fact]
    public void DeveRejeitarTamanhosInvalidosEImagemNula()
    {
        var input = new ImageData(2, 2);
        var filter = new MedianFilter();

        Assert.Throws<ArgumentNullException>(() => filter.Apply(null!, 3));

        foreach (int invalidSize in new[] { -1, 0, 1, 2, 4, 12, 13 })
        {
            Assert.Throws<ArgumentOutOfRangeException>(
                () => filter.Apply(input, invalidSize));
        }
    }

    private static ImageData CreateConstantImage(int width, int height, byte value)
    {
        var image = new ImageData(width, height);

        for (int y = 0; y < height; y++)
            for (int x = 0; x < width; x++)
                image.SetPixel(x, y, value);

        return image;
    }

    private static byte MedianBySorting(ImageData image, int x, int y, int size)
    {
        int radius = size / 2;
        var values = new byte[size * size];
        int index = 0;

        for (int dy = -radius; dy <= radius; dy++)
        {
            int sourceY = Math.Clamp(y + dy, 0, image.Height - 1);

            for (int dx = -radius; dx <= radius; dx++)
            {
                int sourceX = Math.Clamp(x + dx, 0, image.Width - 1);
                values[index++] = image.GetPixel(sourceX, sourceY);
            }
        }

        Array.Sort(values);
        return values[values.Length / 2];
    }
}
