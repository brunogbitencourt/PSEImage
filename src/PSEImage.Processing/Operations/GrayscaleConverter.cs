
namespace PSEImage.Processing.Operations;

public sealed class GrayscaleConverter
{
    public byte ConvertPixel(
        byte red,
        byte green,
        byte blue)
    {
        // Fórmula para conversão de imagem padrão  ITU-R BT.601
        double gray =
            0.299 * red +
            0.587 * green +
            0.114 * blue;

        return (byte)Math.Clamp(
            (int)Math.Round(gray),
            0,
            255
        );
    }
}
