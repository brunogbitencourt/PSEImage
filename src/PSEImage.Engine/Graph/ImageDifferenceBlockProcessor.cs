
using PSEImage.Engine.Nodes;
using PSEImage.Processing.Imaging;
using PSEImage.Processing.Operations;
using static PSEImage.Engine.Nodes.ImageDifferenceoParameters;

namespace PSEImage.Engine.Graph;

public sealed class ImageDifferenceBlockProcessor : IBlockProcessor
{
    private readonly AbsoluteDifferenceFilter _absolute = new();
    private readonly SaturatedSubtractionFilter _saturated = new();

    public BlockType Type => BlockType.ImageDifference;

    public IReadOnlyDictionary<string, ImageData> Process(
        BlockNode node,
        IReadOnlyDictionary<string, ImageData> inputs)
    {
        var parameters = node.GetParameters<DifferenceParameters>();

        ImageData img1 = inputs["inputA"];
        ImageData img2 = inputs["inputB"];

        ImageData result = parameters.Mode switch
        {
            DifferenceMode.Absolute =>
                _absolute.Apply(img1, img2),

            DifferenceMode.Saturated =>
                _saturated.Apply(img1, img2),

            _ => throw new NotSupportedException()
        };

        return new Dictionary<string, ImageData>
        {
            ["output"] = result
        };
    }
}
