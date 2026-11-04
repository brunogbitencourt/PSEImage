using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using PSEImage.Engine.Nodes;

namespace PSEImage.Desktop.Controls;

public partial class BlockControl : UserControl
{
    private readonly BlockNode _node;

    private bool _isDragging;
    private Point _mouseOffset;

    public BlockControl(BlockNode node)
    {
        InitializeComponent();

        _node = node;

        TitleText.Text = node.Type switch
        {
            BlockType.ImageInput => "Imagem",
            BlockType.Brightness => "Brilho",
            _ => "Bloco"
        };
    }

    private void BeginDrag(
        object sender,
        MouseButtonEventArgs e)
    {
        if (Parent is not Canvas)
            return;

        // Posição do clique dentro do próprio bloco.
        _mouseOffset = e.GetPosition(this);

        // Mantém os eventos do mouse no bloco.
        _isDragging = CaptureMouse();

        e.Handled = _isDragging;
    }

    private void MoveBlock(
        object sender,
        MouseEventArgs e)
    {
        if (!_isDragging ||
            e.LeftButton != MouseButtonState.Pressed ||
            Parent is not Canvas canvas)
            return;

        // Posição do cursor relativa ao Canvas.
        Point position = e.GetPosition(canvas);

        double maxX = Math.Max(
            0, canvas.ActualWidth - ActualWidth
        );

        double maxY = Math.Max(
            0, canvas.ActualHeight - ActualHeight
        );

        // Evita que o bloco saia da área do editor.
        _node.X = Math.Clamp(
            position.X - _mouseOffset.X, 0, maxX
        );

        _node.Y = Math.Clamp(
            position.Y - _mouseOffset.Y, 0, maxY
        );

        Canvas.SetLeft(this, _node.X);
        Canvas.SetTop(this, _node.Y);
    }

    private void EndDrag(
        object sender,
        MouseButtonEventArgs e)
    {
        _isDragging = false;
        ReleaseMouseCapture();

        e.Handled = true;
    }

    private void StopDrag(
        object sender,
        MouseEventArgs e)
    {
        _isDragging = false;
    }
}