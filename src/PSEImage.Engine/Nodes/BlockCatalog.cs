using static PSEImage.Engine.Nodes.ImageDifferenceoParameters;

namespace PSEImage.Engine.Nodes;

// Fonte unica para as portas e parametros disponiveis em cada tipo de bloco.
// Um futuro bloco com duas entradas precisara apenas declarar duas portas aqui
// e registrar um processador, sem alterar o executor ou o modelo de conexoes.
public static class BlockCatalog
{
    private static readonly IReadOnlyDictionary<BlockType, BlockDefinition> Definitions =
        new Dictionary<BlockType, BlockDefinition>
        {
            [BlockType.ImageInput] = new(
                BlockType.ImageInput,
                "Imagem",
                Array.Empty<BlockPort>(),
                new[] { new BlockPort("output", PortDirection.Output) },
                () => new EmptyParameters()),

            [BlockType.Brightness] = new(
                BlockType.Brightness,
                "Brilho",
                new[] { new BlockPort("input", PortDirection.Input) },
                new[] { new BlockPort("output", PortDirection.Output) },
                () => new BrightnessParameters()),

            [BlockType.Display] = new(
                BlockType.Display,
                "Exibição",
                new[] { new BlockPort("input", PortDirection.Input) },
                Array.Empty<BlockPort>(),
                () => new EmptyParameters()),


            [BlockType.Complement] = new(
                BlockType.Complement,
                "Complemento",
                new[]
                {
                    new BlockPort("input", PortDirection.Input)
                },
                new[]
                {
                    new BlockPort("output", PortDirection.Output)
                },
                () => new EmptyParameters()),

            [BlockType.Otsu] = new(
                BlockType.Otsu,
                "Otsu",
                new[] { new BlockPort("input", PortDirection.Input) },
                new[] { new BlockPort("output", PortDirection.Output) },
                () => new EmptyParameters()),

            [BlockType.ImageDifference] = new(
                BlockType.ImageDifference,
                "Diferença entre imagens",
                new[]
                {
                    new BlockPort("inputA", PortDirection.Input),
                    new BlockPort("inputB", PortDirection.Input)
                },
                new[]
                {
                    new BlockPort("output", PortDirection.Output)
                },
                () => new DifferenceParameters()),

            // Uma entrada de imagem, uma saída e uma configuração por instância.
            [BlockType.Convolution] = new(
                BlockType.Convolution,
                "Convolução",
                new[] { new BlockPort("input", PortDirection.Input) },
                new[] { new BlockPort("output", PortDirection.Output) },
                () => new ConvolutionParameters()),

            // Dois blocos independentes, com um elemento estruturante por nó.
            [BlockType.Erosion] = new(
                BlockType.Erosion,
                "Erosão",
                new[] { new BlockPort("input", PortDirection.Input) },
                new[] { new BlockPort("output", PortDirection.Output) },
                () => new MorphologyParameters()),

            [BlockType.Dilation] = new(
                BlockType.Dilation,
                "Dilatação",
                new[] { new BlockPort("input", PortDirection.Input) },
                new[] { new BlockPort("output", PortDirection.Output) },
                () => new MorphologyParameters()),

            // O bloco de gravação possui entrada e saída, permitindo
            // colocá-lo em qualquer etapa ou ramificação do fluxo.
            [BlockType.ImageSave] = new(
                BlockType.ImageSave,
                "Gravação PNG",
                new[] { new BlockPort("input", PortDirection.Input) },
                new[] { new BlockPort("output", PortDirection.Output) },
                () => new EmptyParameters())
        };

    public static BlockDefinition Get(BlockType type) =>
        Definitions.TryGetValue(type, out var definition)
            ? definition
            : throw new NotSupportedException($"Tipo de bloco não registrado: {type}.");
}
