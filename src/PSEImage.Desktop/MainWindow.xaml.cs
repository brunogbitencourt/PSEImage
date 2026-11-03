
using System.Windows;
using Microsoft.Win32;
using PSEImage.Desktop.Imaging;
using PSEImage.Processing.Imaging;
using PSEImage.Processing.Operations;

namespace PSEImage.Desktop;

public partial class MainWindow : Window
{
    private ImageData? _originalImage;
    private ImageData? _processedImage;

    public MainWindow()
    {
        InitializeComponent();
    }

    private void Abrir_Click(object sender, RoutedEventArgs e)
    {
        var dialog = new OpenFileDialog
        {
            Title = "Selecionar imagem",
            Filter = "Imagens PNG (*.png)|*.png",
            CheckFileExists = true
        };

        if (dialog.ShowDialog() != true)
            return;

        try
        {
            _originalImage =
                WpfImageAdapter.LoadPng(dialog.FileName);

            _processedImage = null;

            OriginalPreview.Source =
                WpfImageAdapter.ToBitmapSource(_originalImage);

            ProcessedPreview.Source = null;

            ComplementoButton.IsEnabled = true;
            SalvarButton.IsEnabled = false;
        }
        catch (Exception ex)
        {
            MessageBox.Show(
                $"Erro ao carregar imagem: {ex.Message}"
            );
        }
    }

    private void Complemento_Click(
        object sender, RoutedEventArgs e)
    {
        if (_originalImage is null)
            return;

        var filter = new ComplementFilter();

        _processedImage = filter.Apply(_originalImage);

        ProcessedPreview.Source =
            WpfImageAdapter.ToBitmapSource(_processedImage);

        SalvarButton.IsEnabled = true;
    }

    private void Salvar_Click(object sender, RoutedEventArgs e)
    {
        if (_processedImage is null)
            return;

        var dialog = new SaveFileDialog
        {
            Filter = "Imagem PNG (*.png)|*.png",
            DefaultExt = ".png",
            AddExtension = true
        };

        if (dialog.ShowDialog() != true)
            return;

        try
        {
            WpfImageAdapter.SavePng(
                dialog.FileName,
                _processedImage
            );

            MessageBox.Show("Imagem salva com sucesso!");
        }
        catch (Exception ex)
        {
            MessageBox.Show(
                $"Erro ao salvar imagem: {ex.Message}"
            );
        }
    }
}
