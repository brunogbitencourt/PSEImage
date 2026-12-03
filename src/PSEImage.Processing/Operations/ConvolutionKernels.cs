namespace PSEImage.Processing.Operations;

/// <summary>
/// Máscaras prontas; nenhuma biblioteca externa realiza o processamento.
/// Todas retornam uma nova matriz, sem compartilhamento de referência.
/// </summary>
public static class ConvolutionKernels
{
    public static double[,] Mean(int size)
    {
        ValidateSize(size);
        var kernel = new double[size, size];
        double weight = 1.0 / (size * size);

        // Média aritmética: todos os vizinhos possuem o mesmo peso.
        for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
                kernel[y, x] = weight;

        return kernel;
    }

    public static double[,] Gaussian(int size)
    {
        ValidateSize(size);

        // Coeficientes binomiais aproximam uma Gaussiana discreta.
        // Ex.: 3x3 usa [1,2,1], cujo produto externo soma 16.
        var row = new double[size];
        row[0] = 1.0;
        for (int i = 1; i < size; i++)
            row[i] = row[i - 1] * (size - i) / i;

        double rowSum = row.Sum();
        var kernel = new double[size, size];

        // Normalização: a soma de todos os pesos é 1.
        for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
                kernel[y, x] = row[y] * row[x] / (rowSum * rowSum);

        return kernel;
    }

    // Mantém compatibilidade com a chamada antiga, Laplacian().
    public static double[,] Laplacian() => Laplacian(3);

    public static double[,] Laplacian(int size)
    {
        ValidateSize(size);

        // Aproximação multiescala da 2ª derivada espacial.
        // Para 3x3, gera o Laplaciano clássico (centro 4, vizinhos -1).
        // Em dimensões maiores, considera vizinhos nos quatro eixos
        // a distâncias 1, 2, ..., raio com peso inverso ao quadrado.
        int center = size / 2;
        var kernel = new double[size, size];

        for (int distance = 1; distance <= center; distance++)
        {
            double weight = 1.0 / (distance * distance);

            kernel[center - distance, center] -= weight; // acima
            kernel[center + distance, center] -= weight; // abaixo
            kernel[center, center - distance] -= weight; // esquerda
            kernel[center, center + distance] -= weight; // direita
            kernel[center, center] += 4.0 * weight;      // centro
        }

        // A soma dos pesos é zero: regiões constantes continuam pretas
        // na resposta Laplaciana, independentemente do tamanho escolhido.
        return kernel;
    }

    private static void ValidateSize(int size)
    {
        if (size < 3 || size % 2 == 0)
            throw new ArgumentOutOfRangeException(
                nameof(size), "Use tamanho ímpar igual ou superior a 3.");
    }
}
