namespace PSEImage.Engine.Nodes;

public enum PortDirection
{
    Input,
    Output
}

public enum PortDataType
{
    Image
}

public sealed record BlockPort(
    string Key,
    PortDirection Direction,
    PortDataType DataType = PortDataType.Image);
