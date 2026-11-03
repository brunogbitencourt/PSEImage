
using PSEImage.Processing.Imaging;

namespace PSEImage.Processing.Operations;

public sealed class ComplementFilter
{
    public ImageData Apply(ImageData input)
    {
        ArgumentNullException.ThrowIfNull(input);

        // Cria Imagem de Saída
        var output = new ImageData(
            input.Width,
            input.Height
        );

        // Percorre linha da imagem.
        for (int y = 0; y < input.Height; y++)
        {
            // Percore coluna da imagem
            for (int x = 0; x < input.Width; x++)
            {
                byte original = input.GetPixel(x, y);

                // Pega o Pixel da Imagem e subtrai de 255
                byte complement = (byte)(255 - original);

                // Monta o pixel na nova imagem
                output.SetPixel(x, y, complement);
            }
        }

        return output;
    }
}
