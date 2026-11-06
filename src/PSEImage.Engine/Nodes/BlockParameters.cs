namespace PSEImage.Engine.Nodes;

// Cada bloco pode ter uma configuracao propria, sem adicionar
// novas propriedades diretamente em BlockNode.
public interface IBlockParameters
{
}

public sealed class EmptyParameters : IBlockParameters
{
}

public sealed class BrightnessParameters : IBlockParameters
{
    public int Value { get; set; }
}
