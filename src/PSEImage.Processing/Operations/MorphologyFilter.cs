using PSEImage.Processing.Imaging;

namespace PSEImage.Processing.Operations;

/// <summary>
/// Erosão e dilatação em escala de cinza. Em imagens binárias (0/255),
/// os mesmos algoritmos correspondem à morfologia binária clássica.
/// </summary>
public enum MorphologyOperation
{
    Erosion,
    Dilation
}

public sealed class MorphologyFilter
{
    public ImageData Apply(
        ImageData image, bool[,] element, MorphologyOperation operation)
    {
        ArgumentNullException.ThrowIfNull(image);
        ArgumentNullException.ThrowIfNull(element);

        int height = element.GetLength(0);
        int width = element.GetLength(1);

        if (height == 0 || width == 0 || height % 2 == 0 || width % 2 == 0)
            throw new ArgumentException(
                "O elemento estruturante deve ter dimensões ímpares e positivas.",
                nameof(element));

        if (!element.Cast<bool>().Any(active => active))
            throw new ArgumentException(
                "O elemento estruturante deve conter ao menos uma posição ativa.",
                nameof(element));

        if (operation is not (MorphologyOperation.Erosion or MorphologyOperation.Dilation))
            throw new ArgumentOutOfRangeException(nameof(operation));

        int radiusY = height / 2;
        int radiusX = width / 2;
        var output = new ImageData(image.Width, image.Height);

        // Os dois laços externos percorrem TODOS os pixels da imagem.
        for (int y = 0; y < image.Height; y++)
        {
            for (int x = 0; x < image.Width; x++)
            {
                // Erosão escolhe o menor valor da vizinhança.
                // Dilatação escolhe o maior. Em imagens binárias, isso
                // equivale a exigir TODOS brancos / ALGUM branco.
                byte result = operation == MorphologyOperation.Erosion
                    ? byte.MaxValue
                    : byte.MinValue;

                for (int ky = 0; ky < height; ky++)
                {
                    for (int kx = 0; kx < width; kx++)
                    {
                        // Ignora as posições fora do elemento estruturante
                        // (por exemplo, os cantos de um elemento em cruz).
                        if (!element[ky, kx])
                            continue;

                        int px = x + kx - radiusX;
                        int py = y + ky - radiusY;

                        // Consideramos o exterior da imagem como fundo preto.
                        // A erosão pode diminuir objetos que tocam a borda;
                        // a dilatação não cria valores fora da imagem de saída.
                        byte value = px >= 0 && px < image.Width &&
                                     py >= 0 && py < image.Height
                            ? image.GetPixel(px, py)
                            : (byte)0;

                        if (operation == MorphologyOperation.Erosion)
                            result = Math.Min(result, value);
                        else
                            result = Math.Max(result, value);
                    }
                }

                // Escreve em uma NOVA imagem para não alterar pixels
                // que ainda participarão das próximas janelas.
                output.SetPixel(x, y, result);
            }
        }

        return output;
    }
}
