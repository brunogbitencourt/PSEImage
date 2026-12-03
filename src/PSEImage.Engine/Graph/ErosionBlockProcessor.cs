using PSEImage.Engine.Nodes;
using PSEImage.Processing.Imaging;
using PSEImage.Processing.Operations;

namespace PSEImage.Engine.Graph;

/// <summary>Bloco de erosão: mínimo local segundo o elemento estruturante.</summary>
public sealed class ErosionBlockProcessor : IBlockProcessor
{
    private readonly MorphologyFilter _filter = new();

    public BlockType Type => BlockType.Erosion;

    public IReadOnlyDictionary<string, ImageData> Process(
        BlockNode node, IReadOnlyDictionary<string, ImageData> inputs)
    {
        var parameters = node.GetParameters<MorphologyParameters>();

        // A geometria do elemento vem dos parâmetros deste bloco.
        bool[,] element = StructuringElements.Create(parameters.Shape, parameters.Size);
        ImageData output = _filter.Apply(inputs["input"], element, MorphologyOperation.Erosion);

        return new Dictionary<string, ImageData> { ["output"] = output };
    }
}
