namespace PSEImage.Engine.Nodes;

public enum BlockType
{
    ImageInput,
    Brightness,
    Display
}

public sealed class BlockNode
{
    public Guid Id { get; } = Guid.NewGuid();

    public BlockType Type { get; }

    public double X { get; set; }
    public double Y { get; set; }

    public int Brightness { get; set; } = 0;

    public BlockNode(BlockType type, double x, double y)
    {
        Type = type;
        X = x;
        Y = y;
    }
}