using PSEImage.Processing.Imaging;

namespace PSEImage.Processing.Operations;

/// <summary>
/// Filtro de mediana para imagens em escala de cinza.
/// Diferentemente da convolução, não multiplica pixels por pesos:
/// o resultado é o valor CENTRAL da vizinhança depois de ordenada.
/// </summary>
public sealed class MedianFilter
{
    public ImageData Apply(ImageData image, int windowSize)
    {
        ArgumentNullException.ThrowIfNull(image);

        // A interface permite janelas ímpares de 3x3 até 11x11.
        // O tamanho ímpar garante uma mediana única.
        if (windowSize < 3 || windowSize > 11 || windowSize % 2 == 0)
        {
            throw new ArgumentOutOfRangeException(
                nameof(windowSize), "Use tamanho ímpar entre 3 e 11.");
        }

        var output = new ImageData(image.Width, image.Height);
        int radius = windowSize / 2;
        int medianPosition = (windowSize * windowSize) / 2 + 1;

        // Como cada pixel é um byte (0..255), usamos um histograma com
        // 256 posições para localizar a mediana sem ordenar arrays grandes.
        // Reutilizamos esse histograma ao avançar horizontalmente.
        var histogram = new int[256];

        for (int y = 0; y < image.Height; y++)
        {
            Array.Clear(histogram);

            // Monta a primeira janela da linha, centrada em x = 0.
            // Math.Clamp replica pixels das bordas fora da imagem.
            for (int dy = -radius; dy <= radius; dy++)
            {
                int sourceY = Math.Clamp(y + dy, 0, image.Height - 1);

                for (int dx = -radius; dx <= radius; dx++)
                {
                    int sourceX = Math.Clamp(dx, 0, image.Width - 1);
                    histogram[image.GetPixel(sourceX, sourceY)]++;
                }
            }

            for (int x = 0; x < image.Width; x++)
            {
                // A mediana é o elemento central da lista ordenada:
                // numa máscara 3x3, é o 5º valor entre os 9 pixels.
                int cumulativeCount = 0;

                for (int intensity = 0; intensity < histogram.Length; intensity++)
                {
                    cumulativeCount += histogram[intensity];

                    if (cumulativeCount >= medianPosition)
                    {
                        output.SetPixel(x, y, (byte)intensity);
                        break;
                    }
                }

                if (x == image.Width - 1)
                    break;

                // Avançando a janela uma coluna para a direita,
                // removemos a coluna que saiu e adicionamos a que entrou.
                // É equivalente a reconstruir a janela inteira, mas é mais
                // eficiente para máscaras 7x7, 9x9 e 11x11.
                int leavingX = Math.Clamp(x - radius, 0, image.Width - 1);
                int enteringX = Math.Clamp(x + radius + 1, 0, image.Width - 1);

                for (int dy = -radius; dy <= radius; dy++)
                {
                    int sourceY = Math.Clamp(y + dy, 0, image.Height - 1);
                    histogram[image.GetPixel(leavingX, sourceY)]--;
                    histogram[image.GetPixel(enteringX, sourceY)]++;
                }
            }
        }

        // Nunca modificamos os pixels de entrada durante o processamento.
        return output;
    }
}
