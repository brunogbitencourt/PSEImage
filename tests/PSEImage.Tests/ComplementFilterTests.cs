
using PSEImage.Processing.Imaging;
using PSEImage.Processing.Operations;

namespace PSEImage.Tests;

public class ComplementFilterTests
{
    [Fact]
    public void DeveCalcularComplementoCorretamente()
    {
        var input = new ImageData(2, 2);

        input.SetPixel(0, 0, 0);
        input.SetPixel(1, 0, 80);
        input.SetPixel(0, 1, 160);
        input.SetPixel(1, 1, 255);

        var filter = new ComplementFilter();

        ImageData result = filter.Apply(input);

        Assert.Equal(255, result.GetPixel(0, 0));
        Assert.Equal(175, result.GetPixel(1, 0));
        Assert.Equal(95, result.GetPixel(0, 1));
        Assert.Equal(0, result.GetPixel(1, 1));
    }

    [Fact]
    public void NaoDeveModificarImagemOriginal()
    {
        var input = new ImageData(1, 1);
        input.SetPixel(0, 0, 100);

        var filter = new ComplementFilter();

        ImageData result = filter.Apply(input);

        Assert.Equal(100, input.GetPixel(0, 0));
        Assert.Equal(155, result.GetPixel(0, 0));
        Assert.NotSame(input, result);
    }

    [Fact]
    public void DevePreservarDimensoesDaImagem()
    {
        var input = new ImageData(10, 20);

        var filter = new ComplementFilter();

        ImageData result = filter.Apply(input);

        Assert.Equal(10, result.Width);
        Assert.Equal(20, result.Height);
    }
}
