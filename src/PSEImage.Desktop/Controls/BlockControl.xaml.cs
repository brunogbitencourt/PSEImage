
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using PSEImage.Engine.Nodes;
using System.Windows.Media.Imaging;
using System.Windows.Media;

namespace PSEImage.Desktop.Controls;

public partial class BlockControl : UserControl
{
    private readonly BlockNode _node;

    private bool _isDragging;
    private Point _mouseOffset;

    public BlockNode Node => _node;

    public event Action<BlockControl>? InputSelected;
    public event Action<BlockControl>? OutputSelected;
    public event Action<BlockControl>? PositionChanged;
    public event Action<BlockControl>? NodeSelected;

    public BlockControl(BlockNode node)
    {
        InitializeComponent();

        _node = node;

        TitleText.Text = node.Type switch
        {
            BlockType.ImageInput => "Imagem",
            BlockType.Brightness => "Brilho",
            BlockType.Display => "Exibição",
            _ => "Bloco"
        };

        if (node.Type == BlockType.Display)
            OutputPort.Visibility = Visibility.Collapsed;

        if (node.Type == BlockType.ImageInput)
            InputPort.Visibility = Visibility.Collapsed;
    }

    private void InputPort_Click(
        object sender, MouseButtonEventArgs e)
    {
        InputSelected?.Invoke(this);
        e.Handled = true;
    }

    private void OutputPort_Click(
        object sender, MouseButtonEventArgs e)
    {
        OutputSelected?.Invoke(this);
        e.Handled = true;
    }

    public Point GetInputPosition(Canvas canvas)
    {
        return InputPort.TranslatePoint(
            new Point(InputPort.ActualWidth / 2,
                      InputPort.ActualHeight / 2),
            canvas);
    }

    public Point GetOutputPosition(Canvas canvas)
    {
        return OutputPort.TranslatePoint(
            new Point(OutputPort.ActualWidth / 2,
                      OutputPort.ActualHeight / 2),
            canvas);
    }

    private void BeginDrag(
        object sender, MouseButtonEventArgs e)
    {
        if (Parent is not Canvas)
            return;

        NodeSelected?.Invoke(this);
        Focus();

        _mouseOffset = e.GetPosition(this);
        _isDragging = CaptureMouse();

        e.Handled = _isDragging;
    }

    private void MoveBlock(
        object sender, MouseEventArgs e)
    {
        if (!_isDragging ||
            e.LeftButton != MouseButtonState.Pressed ||
            Parent is not Canvas canvas)
            return;

        Point position = e.GetPosition(canvas);

        double maxX = Math.Max(
            0, canvas.ActualWidth - ActualWidth);

        double maxY = Math.Max(
            0, canvas.ActualHeight - ActualHeight);

        _node.X = Math.Clamp(
            position.X - _mouseOffset.X, 0, maxX);

        _node.Y = Math.Clamp(
            position.Y - _mouseOffset.Y, 0, maxY);

        Canvas.SetLeft(this, _node.X);
        Canvas.SetTop(this, _node.Y);

        PositionChanged?.Invoke(this);
    }

    private void EndDrag(
        object sender, MouseButtonEventArgs e)
    {
        _isDragging = false;
        ReleaseMouseCapture();

        e.Handled = true;
    }

    private void StopDrag(
        object sender, MouseEventArgs e)
    {
        _isDragging = false;
    }


    public void SetPreview(BitmapSource? bitmap)
    {
        NodePreview.Source = bitmap;

        if (bitmap is null)
        {
            PreviewPlaceholder.Visibility = Visibility.Visible;
            PreviewStatusText.Text = "Sem resultado";
            return;
        }

        PreviewPlaceholder.Visibility = Visibility.Collapsed;

        PreviewStatusText.Text =
            $"{bitmap.PixelWidth} x {bitmap.PixelHeight}";
    }



    public void SetSelected(bool isSelected)
    {
        if (isSelected)
        {
            // Destaca o bloco selecionado.
            BlockBorder.BorderBrush = Brushes.Orange;
            BlockBorder.BorderThickness = new Thickness(3);
        }
        else
        {
            // Restaura a aparência original.
            BlockBorder.BorderBrush =
                new SolidColorBrush(
                    Color.FromRgb(0x53, 0x8C, 0xE0)
                );

            BlockBorder.BorderThickness =
                new Thickness(1.5);
        }
    }


}
