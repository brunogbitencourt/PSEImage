using PSEImage.Engine.Nodes;
using PSEImage.Processing.Imaging;
using PSEImage.Processing.Operations;

namespace PSEImage.Engine.Graph;

/// <summary>Bloco de dilatação: máximo local segundo o elemento estruturante.</summary>
public sealed class DilationBlockProcessor : IBlockProcessor
{
    private readonly MorphologyFilter _filter = new();

    public BlockType Type => BlockType.Dilation;

    public IReadOnlyDictionary<string, ImageData> Process(
        BlockNode node, IReadOnlyDictionary<string, ImageData> inputs)
    {
        var parameters = node.GetParameters<MorphologyParameters>();

        bool[,] element = StructuringElements.Create(parameters.Shape, parameters.Size);
        ImageData output = _filter.Apply(inputs["input"], element, MorphologyOperation.Dilation);

        return new Dictionary<string, ImageData> { ["output"] = output };
    }
}
