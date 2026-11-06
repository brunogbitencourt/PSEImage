using PSEImage.Processing.Imaging;

namespace PSEImage.Engine.Graph;

public sealed class GraphExecutionResult
{
    public IReadOnlyDictionary<Guid, IReadOnlyDictionary<string, ImageData>> Outputs { get; }
    public IReadOnlyDictionary<Guid, ImageData> NodePreviews { get; }

    public GraphExecutionResult(
        IReadOnlyDictionary<Guid, IReadOnlyDictionary<string, ImageData>> outputs,
        IReadOnlyDictionary<Guid, ImageData> nodePreviews)
    {
        Outputs = outputs;
        NodePreviews = nodePreviews;
    }

    public ImageData GetOutput(Guid nodeId, string portKey) =>
        Outputs[nodeId][portKey];
}
