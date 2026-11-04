
using PSEImage.Processing.Imaging;

namespace PSEImage.Processing.Operations;

public sealed class BrightnessFilter
{
    public ImageData Apply(ImageData input, int brightness)
    {
        ArgumentNullException.ThrowIfNull(input);

        var output = new ImageData(
            input.Width,
            input.Height
        );

        for (int y = 0; y < input.Height; y++)
        {
            for (int x = 0; x < input.Width; x++)
            {
                int original = input.GetPixel(x, y);

                int newValue = original + brightness;

                byte result = (byte)Math.Clamp(
                    newValue, 0, 255
                );

                output.SetPixel(x, y, result);
            }
        }

        return output;
    }
}
