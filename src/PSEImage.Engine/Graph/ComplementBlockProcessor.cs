
using PSEImage.Engine.Nodes;
using PSEImage.Processing.Imaging;
using PSEImage.Processing.Operations;

namespace PSEImage.Engine.Graph;

public sealed class ComplementBlockProcessor : IBlockProcessor
{
    private readonly ComplementFilter _filter = new();

    public BlockType Type => BlockType.Complement;

    public IReadOnlyDictionary<string, ImageData> Process(
        BlockNode node,
        IReadOnlyDictionary<string, ImageData> inputs)
    {
        ImageData input = inputs["input"];

        ImageData result = _filter.Apply(input);

        return new Dictionary<string, ImageData>
        {
            ["output"] = result
        };
    }
}
