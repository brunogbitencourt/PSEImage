
namespace PSEImage.Engine.Graph;

public sealed record BlockConnection(
    Guid SourceNodeId,
    string SourcePort,
    Guid TargetNodeId,
    string TargetPort
);
