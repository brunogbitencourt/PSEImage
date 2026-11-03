
using PSEImage.Processing.Operations;

namespace PSEImage.Tests;

public class GrayscaleConverterTests
{
    [Theory]
    [InlineData(0, 0, 0, 0)]
    [InlineData(255, 255, 255, 255)]
    [InlineData(255, 0, 0, 76)]
    [InlineData(0, 255, 0, 150)]
    [InlineData(0, 0, 255, 29)]
    public void DeveConverterRgbParaCinza(
        byte red,
        byte green,
        byte blue,
        byte expected)
    {
        var converter = new GrayscaleConverter();

        byte result = converter.ConvertPixel(
            red, green, blue
        );

        Assert.Equal(expected, result);
    }
}
