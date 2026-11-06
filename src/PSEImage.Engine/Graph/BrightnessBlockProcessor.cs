using PSEImage.Engine.Nodes;
using PSEImage.Processing.Imaging;
using PSEImage.Processing.Operations;

namespace PSEImage.Engine.Graph;

public sealed class BrightnessBlockProcessor : IBlockProcessor
{
    private readonly BrightnessFilter _filter = new();

    public BlockType Type => BlockType.Brightness;

    public IReadOnlyDictionary<string, ImageData> Process(
        BlockNode node,
        IReadOnlyDictionary<string, ImageData> inputs)
    {
        var value = node.GetParameters<BrightnessParameters>().Value;

        return new Dictionary<string, ImageData>
        {
            ["output"] = _filter.Apply(inputs["input"], value)
        };
    }
}
