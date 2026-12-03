using PSEImage.Processing.Imaging;

namespace PSEImage.Processing.Operations;

/// <summary>
/// Redimensiona imagens em escala de cinza pelo vizinho mais próximo.
/// O algoritmo apenas copia intensidades de pixels existentes:
/// não calcula médias nem cria valores intermediários.
/// </summary>
public sealed class NearestNeighborResizeFilter
{
    public ImageData Apply(ImageData image, int targetWidth, int targetHeight)
    {
        ArgumentNullException.ThrowIfNull(image);

        if (targetWidth <= 0)
            throw new ArgumentOutOfRangeException(nameof(targetWidth));

        if (targetHeight <= 0)
            throw new ArgumentOutOfRangeException(nameof(targetHeight));

        // Não há razão para interpolar, copiar ou alocar uma imagem
        // quando a largura E a altura já correspondem ao destino.
        if (image.Width == targetWidth && image.Height == targetHeight)
            return image;

        var result = new ImageData(targetWidth, targetHeight);

        // Percorremos todos os pixels da nova imagem.
        for (int y = 0; y < targetHeight; y++)
        {
            // Mapeia o centro do pixel de destino ao pixel de origem
            // mais próximo. A conta inteira evita erros de arredondamento.
            // long evita overflow no produto entre tamanho e coordenada.
            int sourceY = (int)Math.Min(
                image.Height - 1L,
                ((2L * y + 1) * image.Height) / (2L * targetHeight));

            for (int x = 0; x < targetWidth; x++)
            {
                int sourceX = (int)Math.Min(
                    image.Width - 1L,
                    ((2L * x + 1) * image.Width) / (2L * targetWidth));

                // Vizinho mais próximo: nenhuma mistura de intensidades.
                result.SetPixel(x, y, image.GetPixel(sourceX, sourceY));
            }
        }

        // Mantemos a imagem original intacta.
        return result;
    }
}
