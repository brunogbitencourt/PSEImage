
using PSEImage.Processing.Imaging;

namespace PSEImage.Tests;

public class ImageDataTests
{
    [Fact]
    public void DeveArmazenarPixelNaPosicaoCorreta()
    {
        var image = new ImageData(3, 3);

        image.SetPixel(2, 1, 180);

        Assert.Equal(180, image.GetPixel(2, 1));
        Assert.Equal(0, image.GetPixel(1, 2));
    }

    [Fact]
    public void DeveRejeitarCoordenadasInvalidas()
    {
        var image = new ImageData(3, 3);

        Assert.Throws<ArgumentOutOfRangeException>(
            () => image.GetPixel(3, 0));
    }
}
