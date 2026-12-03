using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Shapes;
using PSEImage.Engine.Nodes;

namespace PSEImage.Desktop.Controls;

public partial class BlockControl : UserControl
{
    private readonly BlockNode _node;
    private readonly Dictionary<string, Ellipse> _inputPorts = new();
    private readonly Dictionary<string, Ellipse> _outputPorts = new();

    private bool _isDragging;
    private Point _mouseOffset;

    public BlockNode Node => _node;

    public event Action<BlockControl, string>? InputSelected;
    public event Action<BlockControl, string>? OutputSelected;
    public event Action<BlockControl>? PositionChanged;
    public event Action<BlockControl>? NodeSelected;
    public event Action<BlockControl>? SaveRequested;

    public BlockControl(BlockNode node)
    {
        InitializeComponent();

        _node = node;
        TitleText.Text = node.Definition.DisplayName;

        // Só o bloco de Gravação possui um botão de salvamento próprio.
        if (node.Type == BlockType.ImageSave)
            SaveNodeButton.Visibility = Visibility.Visible;

        foreach (var port in node.Definition.Inputs)
        {
            var ellipse = CreatePort(Brushes.ForestGreen, port.Key);
            ellipse.MouseLeftButtonDown += (_, e) =>
            {
                InputSelected?.Invoke(this, port.Key);
                e.Handled = true;
            };
            InputPortsPanel.Children.Add(ellipse);
            _inputPorts.Add(port.Key, ellipse);
        }

        foreach (var port in node.Definition.Outputs)
        {
            var ellipse = CreatePort(Brushes.DodgerBlue, port.Key);
            ellipse.MouseLeftButtonDown += (_, e) =>
            {
                OutputSelected?.Invoke(this, port.Key);
                e.Handled = true;
            };
            OutputPortsPanel.Children.Add(ellipse);
            _outputPorts.Add(port.Key, ellipse);
        }
    }

    private static Ellipse CreatePort(Brush fill, string key) => new()
    {
        Width = 12,
        Height = 12,
        Fill = fill,
        Stroke = Brushes.White,
        StrokeThickness = 1,
        Cursor = Cursors.Cross,
        ToolTip = key,
        Margin = new Thickness(0, 3, 0, 3)
    };

    public Point GetPortPosition(string portKey, PortDirection direction, Canvas canvas)
    {
        var ports = direction == PortDirection.Input ? _inputPorts : _outputPorts;

        if (!ports.TryGetValue(portKey, out var port))
            throw new ArgumentException($"Porta não encontrada: {portKey}.", nameof(portKey));

        return port.TranslatePoint(
            new Point(port.ActualWidth / 2, port.ActualHeight / 2),
            canvas);
    }

    private void BeginDrag(object sender, MouseButtonEventArgs e)
    {
        if (Parent is not Canvas)
            return;

        NodeSelected?.Invoke(this);
        Focus();

        _mouseOffset = e.GetPosition(this);
        _isDragging = CaptureMouse();
        e.Handled = _isDragging;
    }

    private void MoveBlock(object sender, MouseEventArgs e)
    {
        if (!_isDragging ||
            e.LeftButton != MouseButtonState.Pressed ||
            Parent is not Canvas canvas)
            return;

        Point position = e.GetPosition(canvas);

        double maxX = Math.Max(0, canvas.ActualWidth - ActualWidth);
        double maxY = Math.Max(0, canvas.ActualHeight - ActualHeight);

        _node.X = Math.Clamp(position.X - _mouseOffset.X, 0, maxX);
        _node.Y = Math.Clamp(position.Y - _mouseOffset.Y, 0, maxY);

        Canvas.SetLeft(this, _node.X);
        Canvas.SetTop(this, _node.Y);

        PositionChanged?.Invoke(this);
    }

    private void EndDrag(object sender, MouseButtonEventArgs e)
    {
        _isDragging = false;
        ReleaseMouseCapture();
        e.Handled = true;
    }

    private void StopDrag(object sender, MouseEventArgs e)
    {
        _isDragging = false;
    }

    private void SaveNode_Click(object sender, RoutedEventArgs e)
    {
        // A interface principal escolhe o arquivo e salva a prévia
        // deste bloco, sem afetar outros nós do fluxo.
        SaveRequested?.Invoke(this);
        e.Handled = true;
    }

    public void SetPreview(BitmapSource? bitmap)
    {
        NodePreview.Source = bitmap;
        SaveNodeButton.IsEnabled = bitmap is not null;

        if (bitmap is null)
        {
            PreviewPlaceholder.Visibility = Visibility.Visible;
            PreviewStatusText.Text = "Sem resultado";
            return;
        }

        PreviewPlaceholder.Visibility = Visibility.Collapsed;
        PreviewStatusText.Text = $"{bitmap.PixelWidth} x {bitmap.PixelHeight}";
    }

    public void SetStatus(string status)
    {
        PreviewStatusText.Text = status;
    }

    public void SetSelected(bool isSelected)
    {
        BlockBorder.BorderBrush = isSelected
            ? Brushes.Orange
            : new SolidColorBrush(Color.FromRgb(0x53, 0x8C, 0xE0));

        BlockBorder.BorderThickness = new Thickness(isSelected ? 3 : 1.5);
    }
}
