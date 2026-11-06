using PSEImage.Engine.Nodes;
using PSEImage.Processing.Imaging;

namespace PSEImage.Engine.Graph;

// O bloco Display consome uma entrada; a previa eh fornecida pelo
// GraphExecutor, mesmo sem uma porta de saida.
public sealed class DisplayBlockProcessor : IBlockProcessor
{
    public BlockType Type => BlockType.Display;

    public IReadOnlyDictionary<string, ImageData> Process(
        BlockNode node,
        IReadOnlyDictionary<string, ImageData> inputs) =>
        new Dictionary<string, ImageData>();
}
