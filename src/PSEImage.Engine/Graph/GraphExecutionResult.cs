using PSEImage.Processing.Imaging;

namespace PSEImage.Engine.Graph;

public sealed class GraphExecutionResult
{
    public IReadOnlyDictionary<Guid, IReadOnlyDictionary<string, ImageData>> Outputs { get; }
    public IReadOnlyDictionary<Guid, ImageData> NodePreviews { get; }
    public IReadOnlyDictionary<Guid, object> Diagnostics { get; }

    public GraphExecutionResult(
        IReadOnlyDictionary<Guid, IReadOnlyDictionary<string, ImageData>> outputs,
        IReadOnlyDictionary<Guid, ImageData> nodePreviews,
        IReadOnlyDictionary<Guid, object>? diagnostics = null)
    {
        Outputs = outputs;
        NodePreviews = nodePreviews;
        Diagnostics = diagnostics ?? new Dictionary<Guid, object>();
    }

    public ImageData GetOutput(Guid nodeId, string portKey) =>
        Outputs[nodeId][portKey];

    public bool TryGetDiagnostic<T>(
        Guid nodeId, out T? diagnostic) where T : class
    {
        if (Diagnostics.TryGetValue(nodeId, out var value) && value is T typed)
        {
            diagnostic = typed;
            return true;
        }

        diagnostic = null;
        return false;
    }
}
