using PSEImage.Processing.Operations;

namespace PSEImage.Engine.Nodes;


public enum DifferenceMode
{
    Absolute,
    Saturated
}


// Cada bloco pode ter uma configuracao propria, sem adicionar
// novas propriedades diretamente em BlockNode.
public interface IBlockParameters
{
}

public sealed class EmptyParameters : IBlockParameters
{
}

public sealed class BrightnessParameters : IBlockParameters
{
    public int Value { get; set; }
}

public sealed class ImageDifferenceoParameters : IBlockParameters
{
    public sealed class DifferenceParameters : IBlockParameters
    {
        public DifferenceMode Mode { get; set; }
            = DifferenceMode.Absolute;
    }
}


/// <summary>
/// Os filtros conhecidos usam o mesmo motor de convolução,
/// trocando apenas os pesos da máscara.
/// </summary>
public enum ConvolutionPreset
{
    Custom,
    Mean,
    Gaussian,
    Laplacian,
    Median // Filtro local não linear; não utiliza convolução.
}

/// <summary>
/// Cada nó de convolução possui SUA própria matriz, independente de outros nós.
/// A matriz é guardada aqui (Engine), não no controle visual WPF.
/// </summary>
public sealed class ConvolutionParameters : IBlockParameters
{
    // Por padrão, o bloco já funciona como média 3x3.
    public ConvolutionPreset Preset { get; private set; } = ConvolutionPreset.Mean;
    public double[,] Kernel { get; private set; } = ConvolutionKernels.Mean(3);
    public bool UseAbsoluteValue { get; set; }

    public int Size => Kernel.GetLength(0);

    public void ApplyPreset(ConvolutionPreset preset)
    {
        // Personalizado mantém a matriz atual editável.
        // Mediana também conserva a matriz apenas para guardar o tamanho
        // da vizinhança: seus pesos NÃO são utilizados no cálculo.
        if (preset is ConvolutionPreset.Custom or ConvolutionPreset.Median)
        {
            Preset = preset;

            if (preset == ConvolutionPreset.Median)
                UseAbsoluteValue = false; // Mediana já retorna um byte válido.

            return;
        }

        Kernel = preset switch
        {
            ConvolutionPreset.Mean => ConvolutionKernels.Mean(Size),
            ConvolutionPreset.Gaussian => ConvolutionKernels.Gaussian(Size),
            ConvolutionPreset.Laplacian => ConvolutionKernels.Laplacian(Size),
            _ => throw new ArgumentOutOfRangeException(nameof(preset))
        };

        Preset = preset;

        // Valor absoluto evidencia bordas de ambos os sinais no Laplaciano.
        // Nos filtros de suavização, o resultado já é não negativo.
        UseAbsoluteValue = preset == ConvolutionPreset.Laplacian;
    }

    public void Resize(int newSize)
    {
        // Os limites protegem a UI contra máscaras muito caras em imagens grandes.
        // O kernel precisa ser ímpar para ter um pixel central definido.
        if (newSize < 3 || newSize > 11 || newSize % 2 == 0)
            throw new ArgumentOutOfRangeException(
                nameof(newSize), "Escolha um tamanho ímpar entre 3 e 11.");

        if (newSize == Size)
            return;

        if (Preset == ConvolutionPreset.Mean)
        {
            Kernel = ConvolutionKernels.Mean(newSize);
            return;
        }

        if (Preset == ConvolutionPreset.Gaussian)
        {
            Kernel = ConvolutionKernels.Gaussian(newSize);
            return;
        }

        // O Laplaciano também pode considerar vizinhos mais distantes.
        // Recria a máscara com a nova dimensão; em 3x3 é o filtro clássico.
        if (Preset == ConvolutionPreset.Laplacian)
        {
            Kernel = ConvolutionKernels.Laplacian(newSize);
            return;
        }

        // Personalizado / Mediana: mantém as dimensões e os pesos
        // eventualmente existentes alinhados pelo CENTRO.
        // No modo Mediana, os valores guardados não afetam o resultado.
        // Personalizado: mantém os pesos alinhados pelo CENTRO,
        // preenchendo novas posições com zero ou recortando as antigas.
        var resized = new double[newSize, newSize];
        int offset = (newSize - Size) / 2;

        for (int y = 0; y < Size; y++)
        {
            for (int x = 0; x < Size; x++)
            {
                int targetY = y + offset;
                int targetX = x + offset;
                if (targetY >= 0 && targetY < newSize &&
                    targetX >= 0 && targetX < newSize)
                    resized[targetY, targetX] = Kernel[y, x];
            }
        }

        Kernel = resized;
    }

    public void SetWeight(int row, int column, double weight)
    {
        if (!double.IsFinite(weight))
            throw new ArgumentOutOfRangeException(nameof(weight));

        // Editar manualmente uma célula converte o preset para Personalizado.
        Kernel[row, column] = weight;
        Preset = ConvolutionPreset.Custom;
    }
}


/// <summary>
/// Configuração individual dos blocos de Erosão e Dilatação.
/// O elemento estruturante é quadrado ou em cruz, com centro definido.
/// </summary>
public sealed class MorphologyParameters : IBlockParameters
{
    public int Size { get; private set; } = 3;
    public StructuringElementShape Shape { get; private set; } =
        StructuringElementShape.Square;

    public void SetSize(int size)
    {
        if (size < 3 || size > 11 || size % 2 == 0)
        {
            throw new ArgumentOutOfRangeException(
                nameof(size), "Use um tamanho ímpar entre 3 e 11.");
        }

        Size = size;
    }

    public void SetShape(StructuringElementShape shape)
    {
        if (shape is not (StructuringElementShape.Square or StructuringElementShape.Cross))
            throw new ArgumentOutOfRangeException(nameof(shape));

        Shape = shape;
    }
}
