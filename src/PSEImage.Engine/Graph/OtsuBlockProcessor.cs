using PSEImage.Engine.Nodes;
using PSEImage.Processing.Imaging;
using PSEImage.Processing.Operations;

namespace PSEImage.Engine.Graph;

public sealed class OtsuBlockProcessor : IBlockProcessor
{
    private readonly OtsuMethod _otsu = new();

    public BlockType Type => BlockType.Otsu;

    // Mantém o contrato original de IBlockProcessor.
    public IReadOnlyDictionary<string, ImageData> Process(
        BlockNode node,
        IReadOnlyDictionary<string, ImageData> inputs) =>
        ProcessWithDiagnostics(node, inputs).Outputs;

    public BlockProcessingResult ProcessWithDiagnostics(
        BlockNode node,
        IReadOnlyDictionary<string, ImageData> inputs)
    {
        OtsuResult analysis = _otsu.Analyze(inputs["input"]);

        return new BlockProcessingResult(
            new Dictionary<string, ImageData>
            {
                ["output"] = analysis.Image
            },
            analysis);
    }
}
