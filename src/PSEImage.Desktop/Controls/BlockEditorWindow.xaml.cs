
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Shapes;
using PSEImage.Desktop.Controls;
using PSEImage.Engine.Graph;
using PSEImage.Engine.Nodes;

namespace PSEImage.Desktop;

public partial class BlockEditorWindow : Window
{
    private readonly BlockGraph _graph = new();

    private readonly Dictionary<Guid, BlockControl> _controls = new();

    private readonly Dictionary<BlockConnection, Path> _paths = new();

    private BlockControl? _selectedSource;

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
        int index = _graph.Nodes.Count;

        double x = 30 + (index % 3) * 190;
        double y = 30 + (index / 3) * 110;

        var node = new BlockNode(type, x, y);

        _graph.AddNode(node);

        var control = new BlockControl(node);

        control.OutputSelected += OnOutputSelected;
        control.InputSelected += OnInputSelected;
        control.PositionChanged += OnPositionChanged;

        _controls.Add(node.Id, control);

        EditorCanvas.Children.Add(control);

        Canvas.SetLeft(control, node.X);
        Canvas.SetTop(control, node.Y);
    }

    private void OnOutputSelected(BlockControl source)
    {
        _selectedSource = source;

        StatusText.Text =
            "Saída selecionada. Clique em uma porta de entrada.";
    }

    private void OnInputSelected(BlockControl target)
    {
        if (_selectedSource is null)
        {
            StatusText.Text = "Selecione uma saída primeiro.";
            return;
        }

        var source = _selectedSource;
        _selectedSource = null;

        bool success = _graph.TryConnect(
            source.Node.Id,
            "output",
            target.Node.Id,
            "input",
            out string error);

        if (!success)
        {
            StatusText.Text = error;
            return;
        }

        var connection = _graph.Connections[^1];

        var path = new Path
        {
            Stroke = Brushes.SteelBlue,
            StrokeThickness = 2.5,
            IsHitTestVisible = false
        };

        _paths.Add(connection, path);

        // Desenha as linhas atrás dos blocos.
        EditorCanvas.Children.Insert(0, path);

        UpdatePath(connection, path);

        StatusText.Text = "Conexão criada com sucesso!";
    }

    private void OnPositionChanged(BlockControl control)
    {
        UpdateAllPaths();
    }

    private void EditorCanvas_SizeChanged(
        object sender, SizeChangedEventArgs e)
    {
        UpdateAllPaths();
    }

    private void UpdateAllPaths()
    {
        foreach (var item in _paths)
        {
            UpdatePath(item.Key, item.Value);
        }
    }

    private void UpdatePath(
        BlockConnection connection, Path path)
    {
        BlockControl source =
            _controls[connection.SourceNodeId];

        BlockControl target =
            _controls[connection.TargetNodeId];

        Point start =
            source.GetOutputPosition(EditorCanvas);

        Point end =
            target.GetInputPosition(EditorCanvas);

        double distance = Math.Max(
            40, Math.Abs(end.X - start.X) / 2);

        Point control1 = new(
            start.X + distance, start.Y);

        Point control2 = new(
            end.X - distance, end.Y);

        var figure = new PathFigure
        {
            StartPoint = start
        };

        figure.Segments.Add(
            new BezierSegment(
                control1, control2, end, true));

        var geometry = new PathGeometry();
        geometry.Figures.Add(figure);

        path.Data = geometry;
    }
}
