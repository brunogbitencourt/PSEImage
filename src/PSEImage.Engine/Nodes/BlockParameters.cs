namespace PSEImage.Engine.Nodes;


public enum DifferenceMode
{
    Absolute,
    Saturated
}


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

public sealed class ImageDifferenceoParameters : IBlockParameters
{
    public sealed class DifferenceParameters : IBlockParameters
    {
        public DifferenceMode Mode { get; set; }
            = DifferenceMode.Absolute;
    }
}
