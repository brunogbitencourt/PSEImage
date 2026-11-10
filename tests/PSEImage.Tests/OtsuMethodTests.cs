using PSEImage.Processing.Imaging;
using PSEImage.Processing.Operations;

namespace PSEImage.Tests;

public class OtsuMethodTests
{
    [Fact]
    public void DeveEncontrarLimiarEConstruirHistogramaBimodal()
    {
        var image = new ImageData(4, 2);
        byte[,] values =
        {
            { 20, 20, 180, 180 },
            { 20, 20, 180, 180 }
        };

        for (int y = 0; y < image.Height; y++)
            for (int x = 0; x < image.Width; x++)
                image.SetPixel(x, y, values[y, x]);

        var analysis = new OtsuMethod().Analyze(image);

        Assert.True(analysis.HasValidThreshold);
        Assert.Equal(20, analysis.Threshold);
        Assert.Equal(256, analysis.Histogram.Count);
        Assert.Equal(4, analysis.Histogram[20]);
        Assert.Equal(4, analysis.Histogram[180]);
        Assert.Equal(8, analysis.Histogram.Sum());

        Assert.Equal(0, analysis.Image.GetPixel(0, 0));
        Assert.Equal(255, analysis.Image.GetPixel(2, 0));
        Assert.Equal(0, analysis.Image.GetPixel(0, 1));
        Assert.Equal(255, analysis.Image.GetPixel(3, 1));

        // Não altera os dados de entrada.
        Assert.Equal(20, image.GetPixel(0, 0));
        Assert.Equal(180, image.GetPixel(3, 1));
    }

    [Theory]
    [InlineData((byte)0)]
    [InlineData((byte)100)]
    [InlineData((byte)255)]
    public void ImagemUniformeDeveProduzirPretoEIndicarAusenciaDeLimiar(byte value)
    {
        var image = new ImageData(2, 2);

        for (int y = 0; y < 2; y++)
            for (int x = 0; x < 2; x++)
                image.SetPixel(x, y, value);

        var analysis = new OtsuMethod().Analyze(image);

        Assert.False(analysis.HasValidThreshold);
        Assert.Equal(4, analysis.Histogram[value]);

        for (int y = 0; y < 2; y++)
            for (int x = 0; x < 2; x++)
                Assert.Equal(0, analysis.Image.GetPixel(x, y));

        Assert.Equal(value, image.GetPixel(0, 0));
    }

    [Fact]
    public void ApplyDeveRetornarMesmaImagemBinariaQueAnalyze()
    {
        var image = new ImageData(2, 1);
        image.SetPixel(0, 0, 10);
        image.SetPixel(1, 0, 240);

        var filter = new OtsuMethod();
        var output = filter.Apply(image);
        var analysis = filter.Analyze(image);

        Assert.Equal(2, output.Width);
        Assert.Equal(1, output.Height);
        Assert.Equal(analysis.Image.GetPixel(0, 0), output.GetPixel(0, 0));
        Assert.Equal(analysis.Image.GetPixel(1, 0), output.GetPixel(1, 0));
    }
}
