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
    // Novo bloco começa com uma máscara PERSONALIZADA 3x3 de pesos 1.
    // Atenção: todos 1 produzem uma soma, não a média (que soma 1).
    public ConvolutionPreset Preset { get; private set; } = ConvolutionPreset.Custom;
    public double[,] Kernel { get; private set; } = CreateOnesKernel(3);

    // Armazena o TEXTO digitado separadamente do double. Assim, escrever
    // "1/9" continua exibindo "1/9" mesmo após selecionar outro bloco.
    private string[,] _weightTexts = CreateOnesTexts(3);

    public bool UseAbsoluteValue { get; set; }

    public int Size => Kernel.GetLength(0);

    public string GetWeightText(int row, int column) => _weightTexts[row, column];

    public void ApplyPreset(ConvolutionPreset preset)
    {
        // Ao selecionar Personalizado vindo de outro preset, preenche
        // a máscara com 1, facilitando a edição manual dos coeficientes.
        // Se já estiver em Personalizado, não apaga alterações do usuário.
        if (preset == ConvolutionPreset.Custom)
        {
            if (Preset != ConvolutionPreset.Custom)
            {
                Kernel = CreateOnesKernel(Size);
                _weightTexts = CreateOnesTexts(Size);
            }

            Preset = preset;
            UseAbsoluteValue = false;
            return;
        }

        // Mediana apenas guarda o tamanho da janela e não usa seus pesos.
        if (preset == ConvolutionPreset.Median)
        {
            Preset = preset;
            UseAbsoluteValue = false;
            return;
        }

        Kernel = preset switch
        {
            ConvolutionPreset.Mean => ConvolutionKernels.Mean(Size),
            ConvolutionPreset.Gaussian => ConvolutionKernels.Gaussian(Size),
            ConvolutionPreset.Laplacian => ConvolutionKernels.Laplacian(Size),
            _ => throw new ArgumentOutOfRangeException(nameof(preset))
        };

        _weightTexts = FormatWeights(Kernel);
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
            _weightTexts = FormatWeights(Kernel);
            return;
        }

        if (Preset == ConvolutionPreset.Gaussian)
        {
            Kernel = ConvolutionKernels.Gaussian(newSize);
            _weightTexts = FormatWeights(Kernel);
            return;
        }

        // O Laplaciano também pode considerar vizinhos mais distantes.
        // Recria a máscara com a nova dimensão; em 3x3 é o filtro clássico.
        if (Preset == ConvolutionPreset.Laplacian)
        {
            Kernel = ConvolutionKernels.Laplacian(newSize);
            _weightTexts = FormatWeights(Kernel);
            return;
        }

        // Redimensionar preserva os pesos existentes pelo CENTRO.
        // No modo Personalizado, novos coeficientes começam com 1;
        // no modo Mediana, o valor do peso não influencia o resultado.
        var resized = Preset == ConvolutionPreset.Custom
            ? CreateOnesKernel(newSize)
            : new double[newSize, newSize];

        var resizedTexts = Preset == ConvolutionPreset.Custom
            ? CreateOnesTexts(newSize)
            : new string[newSize, newSize];
        int offset = (newSize - Size) / 2;

        for (int y = 0; y < Size; y++)
        {
            for (int x = 0; x < Size; x++)
            {
                int targetY = y + offset;
                int targetX = x + offset;
                if (targetY >= 0 && targetY < newSize &&
                    targetX >= 0 && targetX < newSize)
                {
                    resized[targetY, targetX] = Kernel[y, x];
                    resizedTexts[targetY, targetX] = _weightTexts[y, x];
                }
            }
        }

        Kernel = resized;
        _weightTexts = resizedTexts;
    }

    private static double[,] CreateOnesKernel(int size)
    {
        var kernel = new double[size, size];

        for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
                kernel[y, x] = 1.0;

        return kernel;
    }

    private static string[,] CreateOnesTexts(int size)
    {
        var texts = new string[size, size];

        for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
                texts[y, x] = "1";

        return texts;
    }

    private static string[,] FormatWeights(double[,] kernel)
    {
        var texts = new string[kernel.GetLength(0), kernel.GetLength(1)];

        for (int y = 0; y < kernel.GetLength(0); y++)
            for (int x = 0; x < kernel.GetLength(1); x++)
                texts[y, x] = kernel[y, x].ToString(
                    "G9", System.Globalization.CultureInfo.CurrentCulture);

        return texts;
    }

    public void SetWeight(int row, int column, double weight)
    {
        if (!double.IsFinite(weight))
            throw new ArgumentOutOfRangeException(nameof(weight));

        // Chamadas que trabalham diretamente com double continuam válidas.
        // Para texto digitado na UI, use SetWeightFromText.
        Kernel[row, column] = weight;
        _weightTexts[row, column] = weight.ToString(
            "G9", System.Globalization.CultureInfo.CurrentCulture);
        Preset = ConvolutionPreset.Custom;
    }

    public void SetWeightFromText(int row, int column, string text)
    {
        // O parser aceita "1/9", "0,5" e "0.5", entre outros formatos.
        if (!ConvolutionWeightParser.TryParse(text, out double weight))
            throw new ArgumentException("Peso inválido.", nameof(text));

        SetWeight(row, column, weight);
        _weightTexts[row, column] = text.Trim();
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
