namespace PSEImage.Engine.Nodes;

public sealed record BlockDefinition(
    BlockType Type,
    string DisplayName,
    IReadOnlyList<BlockPort> Inputs,
    IReadOnlyList<BlockPort> Outputs,
    Func<IBlockParameters> CreateParameters);
