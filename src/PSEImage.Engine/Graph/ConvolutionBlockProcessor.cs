using PSEImage.Engine.Nodes;
using PSEImage.Processing.Imaging;
using PSEImage.Processing.Operations;

namespace PSEImage.Engine.Graph;

/// <summary>
/// Adapta a configuração do bloco ao motor matemático de convolução.
/// O GraphExecutor continua independente dos detalhes do filtro.
/// </summary>
public sealed class ConvolutionBlockProcessor : IBlockProcessor
{
    private readonly ConvolutionFilter _filter = new();
    private readonly MedianFilter _median = new();

    public BlockType Type => BlockType.Convolution;

    public IReadOnlyDictionary<string, ImageData> Process(
        BlockNode node, IReadOnlyDictionary<string, ImageData> inputs)
    {
        ConvolutionParameters parameters =
            node.GetParameters<ConvolutionParameters>();

        // A mediana NÃO é convolução: ela seleciona o valor central
        // da vizinhança ordenada, sem utilizar os pesos do kernel.
        // Os outros presets continuam usando a soma ponderada.
        ImageData image = parameters.Preset == ConvolutionPreset.Median
            ? _median.Apply(inputs["input"], parameters.Size)
            : _filter.Apply(
                inputs["input"], parameters.Kernel, parameters.UseAbsoluteValue);

        return new Dictionary<string, ImageData>
        {
            ["output"] = image
        };
    }
}
