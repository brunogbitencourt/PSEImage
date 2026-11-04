
using PSEImage.Processing.Imaging;
using PSEImage.Processing.Operations;

namespace PSEImage.Tests;

public class BrightnessFilterTests
{
    [Theory]
    [InlineData(100, 50, 150)]
    [InlineData(100, -50, 50)]
    [InlineData(240, 50, 255)]
    [InlineData(20, -50, 0)]
    [InlineData(120, 0, 120)]
    public void DeveAplicarBrilhoCorretamente(
        byte original,
        int brightness,
        byte expected)
    {
        var image = new ImageData(1, 1);

        image.SetPixel(0, 0, original);

        var filter = new BrightnessFilter();

        var result = filter.Apply(image, brightness);

        Assert.Equal(expected, result.GetPixel(0, 0));

        // A imagem original não deve ser modificada.
        Assert.Equal(original, image.GetPixel(0, 0));
    }
}
