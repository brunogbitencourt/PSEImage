using PSEImage.Processing.Imaging;

namespace PSEImage.Processing.Operations;

/// <summary>
/// Filtro de mediana para imagens em escala de cinza.
/// Diferente da convolução, ele não usa pesos na janela:
/// coleta os pixels vizinhos, ordena e escolhe o valor do meio.
/// </summary>
public sealed class MedianFilter
{
    public ImageData Apply(ImageData image, int windowSize)
    {
        ArgumentNullException.ThrowIfNull(image);

        // Janelas 3x3, 5x5, ..., 11x11 possuem um elemento central único.
        if (windowSize < 3 || windowSize > 11 || windowSize % 2 == 0)
        {
            throw new ArgumentOutOfRangeException(
                nameof(windowSize), "Use tamanho ímpar entre 3 e 11.");
        }

        var output = new ImageData(image.Width, image.Height);

        // Os dois laços externos percorrem TODOS os pixels da imagem.
        for (int y = 0; y < image.Height; y++)
        {
            for (int x = 0; x < image.Width; x++)
            {
                // Calcula a mediana da vizinhança centrada em (x, y).
                byte median = CalculateMedian(image, x, y, windowSize);

                // Escreve em uma nova imagem, sem modificar a entrada.
                output.SetPixel(x, y, median);
            }
        }

        return output;
    }

    private static byte CalculateMedian(
        ImageData image, int px, int py, int windowSize)
    {
        int radius = windowSize / 2;

        // Exemplo: janela 3x3 -> vetor de 9 valores.
        var values = new byte[windowSize * windowSize];
        int index = 0;

        // Os dois laços internos percorrem a vizinhança do pixel atual.
        for (int dy = -radius; dy <= radius; dy++)
        {
            for (int dx = -radius; dx <= radius; dx++)
            {
                // Quando a janela sai da imagem, replica o pixel da borda.
                int sourceX = Math.Clamp(px + dx, 0, image.Width - 1);
                int sourceY = Math.Clamp(py + dy, 0, image.Height - 1);

                // Guarda todos os valores da janela em um vetor.
                values[index++] = image.GetPixel(sourceX, sourceY);
            }
        }

        // Ordena do menor para o maior (ex.: 10, 10, 12, 50, 255).
        Array.Sort(values);

        // Janela ímpar -> a posição central é values.Length / 2.
        // Para 9 valores, escolhemos o índice 4 (quinto elemento).
        return values[values.Length / 2];
    }
}
