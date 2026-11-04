using System.Windows;
using System.Windows.Controls;
using PSEImage.Desktop.Controls;
using PSEImage.Engine.Nodes;

namespace PSEImage.Desktop;

public partial class BlockEditorWindow : Window
{
    private readonly List<BlockNode> _nodes = new();

    public BlockEditorWindow()
    {
        InitializeComponent();

        AddNode(BlockType.ImageInput);
        AddNode(BlockType.Brightness);
    }

    private void AddImage_Click(
        object sender, RoutedEventArgs e)
    {
        AddNode(BlockType.ImageInput);
    }

    private void AddBrightness_Click(
        object sender, RoutedEventArgs e)
    {
        AddNode(BlockType.Brightness);
    }

    private void AddNode(BlockType type)
    {
        int index = _nodes.Count;

        double x = 30 + (index % 3) * 190;
        double y = 30 + (index / 3) * 110;

        // Cria o objeto lógico.
        var node = new BlockNode(type, x, y);

        _nodes.Add(node);

        // Cria sua representação visual.
        var control = new BlockControl(node);

        EditorCanvas.Children.Add(control);

        Canvas.SetLeft(control, node.X);
        Canvas.SetTop(control, node.Y);
    }
}