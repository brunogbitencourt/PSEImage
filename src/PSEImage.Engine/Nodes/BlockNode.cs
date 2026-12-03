namespace PSEImage.Engine.Nodes;

public enum BlockType
{
    ImageInput,
    Brightness,
    Display,
    Complement,
    Otsu,
    ImageDifference,
    Convolution,
    Erosion,
    Dilation,
    ImageSave
}

public sealed class BlockNode
{
    public Guid Id { get; } = Guid.NewGuid();
    public BlockType Type { get; }
    public BlockDefinition Definition { get; }
    public IBlockParameters Parameters { get; }

    public double X { get; set; }
    public double Y { get; set; }

    public BlockNode(BlockType type, double x, double y)
    {
        Definition = BlockCatalog.Get(type);
        Type = type;
        X = x;
        Y = y;
        Parameters = Definition.CreateParameters();
    }

    public T GetParameters<T>() where T : class, IBlockParameters =>
        Parameters as T ??
        throw new InvalidOperationException(
            $"Os parâmetros de {Type} não são do tipo {typeof(T).Name}.");
}
