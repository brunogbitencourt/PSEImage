
using Microsoft.Win32;
using PSEImage.Desktop.Controls;
using PSEImage.Desktop.Imaging;
using PSEImage.Engine.Graph;
using PSEImage.Engine.Nodes;
using PSEImage.Processing.Imaging;
using PSEImage.Processing.Operations;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Threading;
using static PSEImage.Engine.Nodes.ImageDifferenceoParameters;
using ShapePath = System.Windows.Shapes.Path;

namespace PSEImage.Desktop;

public partial class BlockEditorWindow : Window
{
    // ==========================================
    // MOTOR DE GRAFOS
    // ==========================================

    private readonly BlockGraph _graph = new();
    private readonly GraphExecutor _executor = new();

    // Relaciona os nós lógicos aos controles visuais.
    private readonly Dictionary<Guid, BlockControl> _controls = new();

    // Relaciona as conexões aos desenhos das linhas.
    private readonly Dictionary<BlockConnection, ShapePath> _paths = new();

    // Imagens associadas aos blocos de entrada.
    private readonly Dictionary<Guid, ImageData> _inputImages = new();

    // Nomes dos arquivos carregados.
    private readonly Dictionary<Guid, string> _inputFileNames = new();

    // Resultados da última execução do grafo.
    private GraphExecutionResult? _lastResults;

    // Bloco cuja saída foi selecionada para criar uma conexão.
    private (BlockControl Control, string Port)? _selectedSource;

    // Bloco selecionado no editor.
    private BlockControl? _selectedBlock;

    // Evita disparar alterações ao configurar
    // o slider programaticamente.
    private bool _updatingProperties = false;

    private readonly DispatcherTimer _previewTimer = new()
    {
        Interval = TimeSpan.FromMilliseconds(300)
    };

    // O grafo armazena coordenadas no espaço lógico do Canvas.
    // O zoom altera apenas a apresentação, sem modificar BlockNode.X/Y.
    private const double MinWorkspaceZoom = 0.40;
    private const double MaxWorkspaceZoom = 2.00;
    private const double WorkspaceZoomStep = 1.20;

    private double _workspaceZoom = 1.0;

    private bool _isPanningWorkspace;
    private Point _panStartPoint;
    private double _panStartHorizontalOffset;
    private double _panStartVerticalOffset;

    // ==========================================
    // CONSTRUTOR
    // ==========================================

    public BlockEditorWindow()
    {
        InitializeComponent();
        _previewTimer.Tick += (_, _) =>
        {
            _previewTimer.Stop();

            if (IsGraphReady())
                ExecuteAndUpdatePreviews(selectDisplay: false);
        };

        AddNode(BlockType.ImageInput);
        AddNode(BlockType.Brightness);
        AddNode(BlockType.Display);

        SelectNode(_controls[_graph.Nodes[0].Id]);
    }

    // ==========================================
    // CRIAÇÃO DOS BLOCOS
    // ==========================================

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

    private void AddDisplay_Click(
        object sender, RoutedEventArgs e)
    {
        AddNode(BlockType.Display);
    }

    private void AddOtsu_Click(
        object sender, RoutedEventArgs e)
    {
        AddNode(BlockType.Otsu);
    }

    private void AddConvolution_Click(
        object sender, RoutedEventArgs e)
    {
        AddNode(BlockType.Convolution);
    }

    private void AddErosion_Click(
        object sender, RoutedEventArgs e)
    {
        AddNode(BlockType.Erosion);
    }

    private void AddDilation_Click(
        object sender, RoutedEventArgs e)
    {
        AddNode(BlockType.Dilation);
    }

    private void AddImageSave_Click(
        object sender, RoutedEventArgs e)
    {
        AddNode(BlockType.ImageSave);
    }

    private void AddNode(BlockType type)
    {
        int index = _graph.Nodes.Count;

        // Espaçamento considerando os blocos maiores,
        // que agora possuem pré-visualização.
        double x = 20 + (index % 3) * 235;
        double y = 20 + (index / 3) * 185;

        // Cria o nó lógico.
        var node = new BlockNode(type, x, y);

        _graph.AddNode(node);

        // Cria sua representação visual.
        var control = new BlockControl(node);


        // Associa os eventos do controle visual.
        control.NodeSelected += SelectNode;
        control.OutputSelected += OnOutputSelected;
        control.InputSelected += OnInputSelected;
        control.PositionChanged += OnPositionChanged;
        control.SaveRequested += SaveFromBlock;

        _controls.Add(node.Id, control);

        EditorCanvas.Children.Add(control);

        Canvas.SetLeft(control, node.X);
        Canvas.SetTop(control, node.Y);

        ClearProcessedPreviews();
        SelectNode(control);
    }

    // ==========================================
    // SELEÇÃO E PROPRIEDADES DOS BLOCOS
    // ==========================================

    private void SelectNode(BlockControl control)
    {
        _selectedBlock?.SetSelected(false);
        _selectedBlock = control;
        control.SetSelected(true);

        BlockNode node = control.Node;
        var brightnessParameters = node.Parameters as BrightnessParameters;

        SelectedBlockText.Text = $"Bloco: {node.Type}";

        // Habilita carregamento apenas no bloco Imagem.
        LoadPngButton.IsEnabled =
            node.Type == BlockType.ImageInput;

        // Habilita o slider apenas no bloco Brilho.
        BrightnessSlider.IsEnabled = brightnessParameters is not null;

        // Impede que ValueChanged seja interpretado
        // como uma alteração feita pelo usuário.

        _updatingProperties = true;

        try
        {
            // Propriedades do brilho.
            if (brightnessParameters is not null)
            {
                BrightnessSlider.Value = brightnessParameters.Value;
                BrightnessText.Text =
                    $"Brilho: {brightnessParameters.Value}";
            }
            else
            {
                BrightnessText.Text = "Brilho: —";
            }

            // Propriedades da diferença entre imagens.
            if (node.Parameters is DifferenceParameters difference)
            {
                DifferenceOptionsPanel.Visibility =
                    Visibility.Visible;

                DifferenceModeComboBox.SelectedIndex =
                    difference.Mode == DifferenceMode.Absolute
                        ? 0
                        : 1;
            }
            else
            {
                DifferenceOptionsPanel.Visibility =
                    Visibility.Collapsed;
            }

            // Mostra editor de pesos somente para o bloco de convolução.
            if (node.Parameters is ConvolutionParameters convolution)
            {
                ConvolutionOptionsPanel.Visibility = Visibility.Visible;
                RefreshConvolutionControls(node, convolution);
            }
            else
            {
                ConvolutionOptionsPanel.Visibility = Visibility.Collapsed;
            }

            // Os blocos de erosão e dilatação têm configurações próprias,
            // mas usam o mesmo painel de elemento estruturante.
            if (node.Parameters is MorphologyParameters morphology)
            {
                MorphologyOptionsPanel.Visibility = Visibility.Visible;
                RefreshMorphologyControls(node, morphology);
            }
            else
            {
                MorphologyOptionsPanel.Visibility = Visibility.Collapsed;
            }

            // Um bloco de Gravação é uma etapa independente do grafo.
            // O arquivo é criado somente após clique explícito.
            ImageSaveOptionsPanel.Visibility = node.Type == BlockType.ImageSave
                ? Visibility.Visible
                : Visibility.Collapsed;
        }
        finally
        {
            _updatingProperties = false;
        }


        // Mostra o nome do arquivo associado ao nó.
        if (node.Type == BlockType.ImageInput)
        {
            SourceFileText.Text =
                _inputFileNames.TryGetValue(
                    node.Id, out string? fileName)
                    ? fileName
                    : "Nenhuma imagem carregada";
        }
        else
        {
            SourceFileText.Text = "";
        }

        RefreshPreview();
    }


    private void DifferenceModeComboBox_SelectionChanged(
        object sender,
        SelectionChangedEventArgs e)
    {
        if (_updatingProperties)
            return;

        if (_selectedBlock?.Node.Parameters
            is not DifferenceParameters parameters)
        {
            return;
        }

        if (DifferenceModeComboBox.SelectedIndex < 0)
            return;

        DifferenceMode selectedMode =
            DifferenceModeComboBox.SelectedIndex switch
            {
                0 => DifferenceMode.Absolute,
                1 => DifferenceMode.Saturated,

                _ => throw new NotSupportedException()
            };

        if (parameters.Mode == selectedMode)
            return;

        parameters.Mode = selectedMode;

        // Invalida resultados anteriores.
        ClearProcessedPreviews();

        // Agenda o recálculo do grafo.
        ScheduleAutomaticExecution();
    }


    // ==========================================
    // CONFIGURAÇÃO DA CONVOLUÇÃO
    // ==========================================

    private void ConvolutionPresetComboBox_SelectionChanged(
        object sender, SelectionChangedEventArgs e)
    {
        if (_updatingProperties ||
            _selectedBlock?.Node.Parameters is not ConvolutionParameters parameters ||
            ConvolutionPresetComboBox.SelectedIndex < 0)
            return;

        // Cada preset cria uma nova matriz de pesos para este nó.
        ConvolutionPreset preset =
            (ConvolutionPreset)ConvolutionPresetComboBox.SelectedIndex;

        parameters.ApplyPreset(preset);
        RefreshConvolutionControls(_selectedBlock.Node, parameters);
        ClearProcessedPreviews();
        ScheduleAutomaticExecution();
    }

    private void ConvolutionSizeSlider_ValueChanged(
        object sender, RoutedPropertyChangedEventArgs<double> e)
    {
        if (_updatingProperties ||
            _selectedBlock?.Node.Parameters is not ConvolutionParameters parameters)
            return;

        // O Slider só permite os tamanhos ímpares 3, 5, 7, 9 ou 11.
        int size = (int)Math.Round(e.NewValue);
        if (size == parameters.Size)
            return;

        // Atualiza o kernel do preset ou reposiciona os pesos personalizados.
        parameters.Resize(size);
        RefreshConvolutionControls(_selectedBlock.Node, parameters);

        // Descarta resultados anteriores e executa com o novo tamanho.
        ClearProcessedPreviews();
        ScheduleAutomaticExecution();
    }

    private void ConvolutionAbsoluteCheckBox_Changed(
        object sender, RoutedEventArgs e)
    {
        if (_updatingProperties ||
            _selectedBlock?.Node.Parameters is not ConvolutionParameters parameters)
            return;

        bool useAbsolute = ConvolutionAbsoluteCheckBox.IsChecked == true;
        if (parameters.UseAbsoluteValue == useAbsolute)
            return;

        parameters.UseAbsoluteValue = useAbsolute;
        ClearProcessedPreviews();
        ScheduleAutomaticExecution();
    }

    private void RefreshConvolutionControls(
        BlockNode node, ConvolutionParameters parameters)
    {
        // Popular ComboBoxes e TextBoxes pode disparar eventos: não devemos
        // interpretar isso como uma edição manual feita pelo usuário.
        bool previous = _updatingProperties;
        _updatingProperties = true;

        try
        {
            ConvolutionPresetComboBox.SelectedIndex = (int)parameters.Preset;
            // Atualiza o controle do tamanho ao selecionar outro bloco.
            ConvolutionSizeSlider.Value = parameters.Size;
            bool isMedian = parameters.Preset == ConvolutionPreset.Median;

            ConvolutionSizeText.Text = isMedian
                ? $"{parameters.Size} × {parameters.Size} ({parameters.Size * parameters.Size} pixels)"
                : $"{parameters.Size} × {parameters.Size} ({parameters.Size * parameters.Size} pesos)";

            // Mediana apenas ordena os pixels: não existem pesos editáveis
            // nem opção de módulo para essa operação não linear.
            ConvolutionKernelEditorPanel.Visibility =
                isMedian ? Visibility.Collapsed : Visibility.Visible;
            ConvolutionCustomHelpText.Visibility =
                parameters.Preset == ConvolutionPreset.Custom
                    ? Visibility.Visible
                    : Visibility.Collapsed;
            MedianFilterHelpText.Visibility =
                isMedian ? Visibility.Visible : Visibility.Collapsed;
            ConvolutionAbsoluteCheckBox.Visibility =
                isMedian ? Visibility.Collapsed : Visibility.Visible;
            ConvolutionAbsoluteHelpText.Visibility =
                isMedian ? Visibility.Collapsed : Visibility.Visible;

            ConvolutionAbsoluteCheckBox.IsChecked = parameters.UseAbsoluteValue;

            if (!isMedian)
                BuildConvolutionMatrixGrid(node.Id, parameters);
        }
        finally
        {
            _updatingProperties = previous;
        }
    }

    private void BuildConvolutionMatrixGrid(
        Guid nodeId, ConvolutionParameters parameters)
    {
        ConvolutionMatrixGrid.Children.Clear();

        int size = parameters.Size;
        ConvolutionMatrixGrid.Rows = size;
        ConvolutionMatrixGrid.Columns = size;
        ConvolutionMatrixGrid.Width = size * 68;

        // Uma célula de TextBox representa cada peso da matriz [linha, coluna].
        for (int row = 0; row < size; row++)
        {
            for (int column = 0; column < size; column++)
            {
                int currentRow = row;
                int currentColumn = column;
                // Usa a representação digitada ("1/9", "0,5" etc.)
                // e não a conversão arredondada do double armazenado.
                string initialText = parameters.GetWeightText(row, column);

                var cell = new TextBox
                {
                    Text = initialText,
                    Tag = initialText,
                    Width = 64,
                    Height = 28,
                    Margin = new Thickness(2),
                    FontSize = 11,
                    TextAlignment = TextAlignment.Center,
                    VerticalContentAlignment = VerticalAlignment.Center,
                    ToolTip = $"Linha {row + 1}, coluna {column + 1}"
                };

                // Só grava o peso depois da edição (Tab, clique fora ou Enter),
                // evitando recalcular o grafo quando o usuário digita '-' ou ','.
                cell.LostFocus += (_, _) => CommitConvolutionCell(
                    nodeId, currentRow, currentColumn, cell);

                cell.KeyDown += (_, keyEvent) =>
                {
                    if (keyEvent.Key != Key.Enter)
                        return;

                    CommitConvolutionCell(nodeId, currentRow, currentColumn, cell);
                    keyEvent.Handled = true;
                };

                ConvolutionMatrixGrid.Children.Add(cell);
            }
        }
    }

    private void CommitConvolutionCell(
        Guid nodeId, int row, int column, TextBox cell)
    {
        if (_updatingProperties)
            return;

        // A edição pertence ao nó que criou a célula, mesmo se outro
        // bloco tiver sido selecionado durante a perda de foco.
        BlockNode? node = _graph.Nodes.FirstOrDefault(n => n.Id == nodeId);

        if (node?.Parameters is not ConvolutionParameters parameters ||
            parameters.Preset == ConvolutionPreset.Median ||
            row >= parameters.Size || column >= parameters.Size)
            return;

        string originalText = cell.Tag as string ?? string.Empty;
        if (cell.Text.Trim() == originalText)
            return;

        string input = cell.Text.Trim();

        // Aceita números com vírgula/ponto decimal e frações.
        // Exemplos: 1/9, -2/3, 0,5, 0.5 ou 1,5/3.
        if (!ConvolutionWeightParser.TryParse(input, out double weight))
        {
            // Entrada inválida NÃO altera o modelo nem interrompe o grafo.
            // Restabelecemos o último texto válido.
            cell.Text = originalText;
            cell.BorderBrush = Brushes.IndianRed;
            StatusText.Text =
                "Peso inválido. Exemplos: 1/9, -2/3, 0,5 ou 0.5. Não use 1/0.";
            return;
        }

        cell.ClearValue(Control.BorderBrushProperty);

        // Compara também o texto, não apenas o double: trocar 0,5 por
        // 1/2 deve preservar "1/2", mesmo sem mudar o cálculo.
        if (parameters.Preset == ConvolutionPreset.Custom &&
            weight == parameters.Kernel[row, column] &&
            input == parameters.GetWeightText(row, column))
        {
            cell.Tag = cell.Text;
            return;
        }

        parameters.SetWeightFromText(row, column, input);
        cell.Tag = input;
        cell.ToolTip = $"Peso calculado: {weight:G12}";

        // A alteração manual transforma o preset atual em Personalizado.
        if (_selectedBlock?.Node.Id == nodeId)
        {
            bool previous = _updatingProperties;
            _updatingProperties = true;
            try
            {
                ConvolutionPresetComboBox.SelectedIndex =
                    (int)ConvolutionPreset.Custom;
                // O tamanho permanece editável em qualquer preset.
            }
            finally
            {
                _updatingProperties = previous;
            }
        }

        // A imagem anterior não corresponde mais ao kernel atualizado.
        ClearProcessedPreviews();
        ScheduleAutomaticExecution();
    }

    // ==========================================
    // PROPRIEDADES DE EROSÃO E DILATAÇÃO
    // ==========================================

    private void MorphologyShapeComboBox_SelectionChanged(
        object sender, SelectionChangedEventArgs e)
    {
        if (_updatingProperties ||
            _selectedBlock?.Node.Parameters is not MorphologyParameters parameters ||
            MorphologyShapeComboBox.SelectedIndex < 0)
            return;

        // O ComboBox escolhe se a vizinhança é um quadrado ou uma cruz.
        var shape = MorphologyShapeComboBox.SelectedIndex == 0
            ? StructuringElementShape.Square
            : StructuringElementShape.Cross;

        if (parameters.Shape == shape)
            return;

        parameters.SetShape(shape);
        RefreshMorphologyControls(_selectedBlock.Node, parameters);

        // A operação deve ser reexecutada com o novo elemento estruturante.
        ClearProcessedPreviews();
        ScheduleAutomaticExecution();
    }

    private void MorphologySizeSlider_ValueChanged(
        object sender, RoutedPropertyChangedEventArgs<double> e)
    {
        if (_updatingProperties ||
            _selectedBlock?.Node.Parameters is not MorphologyParameters parameters)
            return;

        // A interface permite apenas tamanhos ímpares entre 3 e 11.
        int size = (int)Math.Round(e.NewValue);

        if (size == parameters.Size)
            return;

        parameters.SetSize(size);
        RefreshMorphologyControls(_selectedBlock.Node, parameters);
        ClearProcessedPreviews();
        ScheduleAutomaticExecution();
    }

    private void RefreshMorphologyControls(
        BlockNode node, MorphologyParameters parameters)
    {
        // Alterações programáticas no ComboBox/Slider não representam
        // ações do usuário e não devem disparar outro processamento.
        bool previous = _updatingProperties;
        _updatingProperties = true;

        try
        {
            MorphologyOperationText.Text = node.Type == BlockType.Erosion
                ? "Erosão — mínimo da vizinhança"
                : "Dilatação — máximo da vizinhança";

            MorphologyExplanationText.Text = node.Type == BlockType.Erosion
                ? "A erosão reduz as regiões claras: usa a menor intensidade nas posições ativas."
                : "A dilatação amplia as regiões claras: usa a maior intensidade nas posições ativas.";

            MorphologyShapeComboBox.SelectedIndex = (int)parameters.Shape;
            MorphologySizeSlider.Value = parameters.Size;
            MorphologySizeText.Text =
                $"{parameters.Size} × {parameters.Size}";

            // Visualiza a geometria (quadrado ou cruz) escolhida.
            bool[,] element = StructuringElements.Create(
                parameters.Shape, parameters.Size);

            MorphologyElementGrid.Children.Clear();
            MorphologyElementGrid.Rows = parameters.Size;
            MorphologyElementGrid.Columns = parameters.Size;
            MorphologyElementGrid.Width = parameters.Size * 20;

            for (int row = 0; row < parameters.Size; row++)
            {
                for (int column = 0; column < parameters.Size; column++)
                {
                    bool active = element[row, column];

                    MorphologyElementGrid.Children.Add(new Border
                    {
                        Width = 18,
                        Height = 18,
                        Margin = new Thickness(1),
                        BorderBrush = Brushes.LightSlateGray,
                        BorderThickness = new Thickness(0.5),
                        Background = active
                            ? Brushes.SteelBlue
                            : Brushes.WhiteSmoke,
                        ToolTip = active
                            ? $"Linha {row + 1}, coluna {column + 1}: ativa"
                            : $"Linha {row + 1}, coluna {column + 1}: ignorada"
                    });
                }
            }
        }
        finally
        {
            _updatingProperties = previous;
        }
    }

    // ==========================================
    // SLIDER DE BRILHO
    // ==========================================


    private void BrightnessSlider_ValueChanged(
        object sender,
        RoutedPropertyChangedEventArgs<double> e)
    {
        if (_updatingProperties)
            return;

        if (_selectedBlock?.Node.Parameters is not BrightnessParameters parameters)
            return;

        int brightness = (int)BrightnessSlider.Value;

        if (parameters.Value == brightness)
            return;

        parameters.Value = brightness;

        BrightnessText.Text = $"Brilho: {brightness}";

        // Descarta imagens calculadas com parâmetros antigos.
        ClearProcessedPreviews();

        // Agenda a execução automática.
        ScheduleAutomaticExecution();
    }


    // ==========================================
    // CARREGAMENTO DE PNG
    // ==========================================

    private void LoadPng_Click(
        object sender, RoutedEventArgs e)
    {
        if (_selectedBlock?.Node.Type != BlockType.ImageInput)
            return;

        var dialog = new OpenFileDialog
        {
            Title = "Selecionar imagem PNG",
            Filter = "Imagens PNG (*.png)|*.png",
            CheckFileExists = true
        };

        if (dialog.ShowDialog() != true)
            return;

        try
        {
            // Carrega o PNG e converte para ImageData.
            ImageData image =
                WpfImageAdapter.LoadPng(dialog.FileName);

            Guid nodeId = _selectedBlock.Node.Id;

            // Guarda a imagem associada ao bloco.
            _inputImages[nodeId] = image;

            string fileName =
                System.IO.Path.GetFileName(dialog.FileName);

            _inputFileNames[nodeId] = fileName;

            // Invalida os resultados processados anteriormente.
            ClearProcessedPreviews();

            // Mostra a imagem dentro do próprio bloco.
            var bitmap =
                WpfImageAdapter.ToBitmapSource(image);

            _controls[nodeId].SetPreview(bitmap);

            SourceFileText.Text = fileName;

            RefreshPreview();

            StatusText.Text =
                "Imagem carregada com sucesso.";

            ScheduleAutomaticExecution();
        }
        catch (Exception ex)
        {
            MessageBox.Show(
                $"Erro ao carregar PNG: {ex.Message}",
                "Erro",
                MessageBoxButton.OK,
                MessageBoxImage.Error
            );
        }
    }

    // ==========================================
    // EXECUÇÃO DO GRAFO
    // ==========================================

    private void ExecuteGraph_Click(
    object sender, RoutedEventArgs e)
    {
        _previewTimer.Stop();

        ExecuteAndUpdatePreviews(selectDisplay: true);
    }


    private void ExecuteAndUpdatePreviews(bool selectDisplay)
    {
        if (!IsGraphReady())
        {
            StatusText.Text =
                "Não é possível executar: fluxo incompleto.";
            return;
        }

        try
        {
            // Executa o fluxo de processamento.
            _lastResults = _executor.Execute(
                _graph,
                _inputImages
            );

            // Atualiza as imagens dentro de todos os blocos.
            foreach (var result in _lastResults.NodePreviews)
            {
                Guid nodeId = result.Key;
                ImageData image = result.Value;

                var bitmap =
                    WpfImageAdapter.ToBitmapSource(image);

                _controls[nodeId].SetPreview(bitmap);

                if (_lastResults.TryGetDiagnostic<OtsuResult>(
                    nodeId, out var otsuResult))
                {
                    _controls[nodeId].SetStatus(
                        otsuResult!.HasValidThreshold
                            ? $"Limiar: {otsuResult.Threshold}"
                            : "Imagem uniforme");
                }
            }

            // Ao clicar no botão, selecionamos o Display.
            // Na execução automática, mantemos o bloco atual.
            if (selectDisplay)
            {
                var display = _graph.Nodes.FirstOrDefault(
                    n => n.Type == BlockType.Display
                );

                if (display is not null)
                    SelectNode(_controls[display.Id]);
            }

            RefreshPreview();

            StatusText.Text =
                "Fluxo atualizado com sucesso!";
        }
        catch (Exception ex)
        {
            ClearProcessedPreviews();

            StatusText.Text =
                $"Erro ao executar fluxo: {ex.Message}";
        }
    }

    private void AddImageDifference_Click(
    object sender,
    RoutedEventArgs e)
    {
        AddNode(BlockType.ImageDifference);
    }


    private void RemoveSelectedBlock()
    {
        if (_selectedBlock is null)
            return;

        _previewTimer.Stop();

        BlockControl control = _selectedBlock;
        Guid nodeId = control.Node.Id;

        // Identifica as conexões visuais associadas ao nó.
        var connectionsToRemove = _paths.Keys
            .Where(connection =>
                connection.SourceNodeId == nodeId ||
                connection.TargetNodeId == nodeId)
            .ToList();

        // Primeiro remove o nó e suas conexões do grafo.
        if (!_graph.RemoveNode(nodeId))
            return;

        // Remove as linhas correspondentes do Canvas.
        foreach (var connection in connectionsToRemove)
        {
            var path = _paths[connection];

            EditorCanvas.Children.Remove(path);
            _paths.Remove(connection);
        }

        // Cancela uma conexão que estivesse sendo criada
        // a partir do bloco excluído.
        if (_selectedSource?.Control.Node.Id == nodeId)
            _selectedSource = null;

        // Desassocia os eventos do controle.
        control.NodeSelected -= SelectNode;
        control.OutputSelected -= OnOutputSelected;
        control.InputSelected -= OnInputSelected;
        control.PositionChanged -= OnPositionChanged;
        control.SaveRequested -= SaveFromBlock;

        // Remove o bloco visual.
        EditorCanvas.Children.Remove(control);
        _controls.Remove(nodeId);

        // Remove imagens e informações associadas ao nó.
        _inputImages.Remove(nodeId);
        _inputFileNames.Remove(nodeId);

        // Limpa a seleção atual.
        _selectedBlock = null;

        // Invalida resultados que dependiam do grafo antigo.
        ClearProcessedPreviews();

        // Restaura o painel de propriedades.
        SelectedBlockText.Text = "Nenhum bloco selecionado";

        LoadPngButton.IsEnabled = false;
        BrightnessSlider.IsEnabled = false;

        BrightnessText.Text = "Brilho: —";
        SourceFileText.Text = "";
        DifferenceOptionsPanel.Visibility = Visibility.Collapsed;
        ConvolutionOptionsPanel.Visibility = Visibility.Collapsed;
        MorphologyOptionsPanel.Visibility = Visibility.Collapsed;
        ImageSaveOptionsPanel.Visibility = Visibility.Collapsed;
        SaveBlockPngButton.IsEnabled = false;
        ResultPreview.Source = null;

        StatusText.Text =
            "Bloco e conexões removidos com sucesso.";
    }



    // ==========================================
    // PRÉ-VISUALIZAÇÃO NO PAINEL LATERAL
    // ==========================================

    private void RefreshPreview()
    {
        ResultPreview.Source = null;
        SavePreviewPngButton.Visibility = Visibility.Collapsed;
        SaveBlockPngButton.IsEnabled = false;
        OtsuDiagnosticsPanel.Visibility = Visibility.Collapsed;
        OtsuHistogram.Clear();

        if (_selectedBlock is null)
            return;

        Guid nodeId = _selectedBlock.Node.Id;

        // A imagem binária percorre o grafo normalmente.
        // Histograma e limiar são somente dados de diagnóstico.
        if (_selectedBlock.Node.Type == BlockType.Otsu &&
            _lastResults is not null &&
            _lastResults.TryGetDiagnostic<OtsuResult>(
                nodeId, out var otsuResult))
        {
            OtsuThresholdText.Text = otsuResult!.HasValidThreshold
                ? $"Limiar calculado: {otsuResult.Threshold}"
                : "Limiar indefinido (imagem uniforme)";

            OtsuHistogram.SetHistogram(
                otsuResult.Histogram,
                otsuResult.Threshold,
                otsuResult.HasValidThreshold);

            OtsuDiagnosticsPanel.Visibility = Visibility.Visible;
        }

        // Visualização e salvamento consultam a mesma imagem.
        ImageData? image = GetSelectedPreviewImage();

        if (image is not null)
        {
            ResultPreview.Source = WpfImageAdapter.ToBitmapSource(image);
            SavePreviewPngButton.Visibility = Visibility.Visible;

            // O botão lateral de gravação só fica ativo quando o
            // bloco correspondente realmente possui uma imagem.
            SaveBlockPngButton.IsEnabled =
                _selectedBlock.Node.Type == BlockType.ImageSave;
        }
    }

    // Prioriza o resultado processado; blocos de entrada podem ser
    // visualizados e salvos mesmo antes de executar o grafo.
    private ImageData? GetSelectedPreviewImage()
    {
        if (_selectedBlock is null)
            return null;

        Guid nodeId = _selectedBlock.Node.Id;

        if (_lastResults is not null &&
            _lastResults.NodePreviews.TryGetValue(nodeId, out var processed))
            return processed;

        if (_selectedBlock.Node.Type == BlockType.ImageInput &&
            _inputImages.TryGetValue(nodeId, out var input))
            return input;

        return null;
    }

    private void SaveSelectedPreview_Click(object sender, RoutedEventArgs e)
    {
        // Mantém a exportação direta da prévia de qualquer bloco.
        ImageData? image = GetSelectedPreviewImage();

        if (image is not null && _selectedBlock is not null)
            SavePngImage(_selectedBlock.Node, image);
    }

    private void SaveSelectedBlock_Click(object sender, RoutedEventArgs e)
    {
        // Botão no painel lateral: grava exclusivamente o bloco selecionado.
        if (_selectedBlock is not null)
            SaveFromBlock(_selectedBlock);
    }

    private void SaveFromBlock(BlockControl control)
    {
        // O evento pode vir do botão dentro do bloco, sem precisar
        // que ele seja o bloco atualmente selecionado no painel.
        if (control.Node.Type != BlockType.ImageSave)
            return;

        if (_lastResults is null ||
            !_lastResults.NodePreviews.TryGetValue(control.Node.Id, out ImageData? image))
        {
            StatusText.Text =
                "Conecte uma imagem ao bloco Gravação PNG e execute o fluxo antes de salvar.";
            return;
        }

        // Salva a imagem realmente recebida por ESTE nó.
        // Não salva automaticamente ao recalcular o grafo.
        SavePngImage(control.Node, image);
    }

    private void SavePngImage(BlockNode node, ImageData image)
    {
        // A gravação é disparada somente por uma ação explícita do usuário.
        // O nome sugerido pode ser alterado no diálogo de salvamento.
        string suggestedName = node.Type == BlockType.ImageInput &&
            _inputFileNames.TryGetValue(node.Id, out string? inputName)
                ? $"{System.IO.Path.GetFileNameWithoutExtension(inputName)}_cinza.png"
                : node.Type == BlockType.ImageSave
                    ? "PSEImage_Gravacao.png"
                    : $"PSEImage_{node.Type}.png";

        var dialog = new SaveFileDialog
        {
            Title = "Salvar imagem do bloco",
            Filter = "Imagem PNG (*.png)|*.png",
            DefaultExt = ".png",
            AddExtension = true,
            FileName = suggestedName,
            OverwritePrompt = true
        };

        if (dialog.ShowDialog(this) != true)
            return;

        try
        {
            WpfImageAdapter.SavePng(dialog.FileName, image);
            StatusText.Text = $"Imagem PNG salva em {dialog.FileName}.";

            // Destaca a conclusão no próprio bloco de gravação.
            if (node.Type == BlockType.ImageSave &&
                _controls.TryGetValue(node.Id, out var control))
            {
                control.SetStatus("PNG salvo");
            }
        }
        catch (Exception ex)
        {
            StatusText.Text = $"Erro ao salvar PNG: {ex.Message}";

            MessageBox.Show(
                this,
                $"Não foi possível salvar a imagem: {ex.Message}",
                "Erro ao salvar PNG",
                MessageBoxButton.OK,
                MessageBoxImage.Error);
        }
    }

    // ==========================================
    // INVALIDAÇÃO DE RESULTADOS
    // ==========================================

    private void ClearProcessedPreviews()
    {
        // Descarta os resultados da execução anterior.
        _lastResults = null;

        foreach (var node in _graph.Nodes)
        {
            // Preserva a prévia original dos blocos Imagem.
            if (node.Type == BlockType.ImageInput)
                continue;

            // Limpa as prévias dos filtros e displays.
            _controls[node.Id].SetPreview(null);
        }

        RefreshPreview();
    }

    // ==========================================
    // CRIAÇÃO DAS CONEXÕES
    // ==========================================

    private void OnOutputSelected(BlockControl source, string portKey)
    {
        _selectedSource = (source, portKey);

        StatusText.Text =
            "Saída selecionada. Clique na entrada de outro bloco.";
    }

    private void OnInputSelected(BlockControl target, string portKey)
    {
        if (_selectedSource is null)
        {
            StatusText.Text = "Selecione uma porta de saída primeiro.";
            return;
        }

        var (source, sourcePort) = _selectedSource.Value;
        _selectedSource = null;

        // Cada conexao guarda quais portas foram selecionadas.
        bool connected = _graph.TryConnect(
            source.Node.Id,
            sourcePort,
            target.Node.Id,
            portKey,
            out string error
        );

        if (!connected)
        {
            StatusText.Text = error;
            return;
        }

        // Recupera a conexão recém-criada.
        var connection = _graph.Connections[^1];

        // Cria a representação visual da conexão.
        var path = new ShapePath
        {
            Stroke = Brushes.SteelBlue,
            StrokeThickness = 2.5,
            IsHitTestVisible = false
        };

        _paths.Add(connection, path);

        // Insere a conexão atrás dos blocos.
        EditorCanvas.Children.Insert(0, path);

        UpdatePath(connection, path);

        // Uma nova conexão altera o fluxo de processamento.
        ClearProcessedPreviews();

        StatusText.Text =
            "Conexão criada com sucesso!";

        ScheduleAutomaticExecution();
    }

    // ==========================================
    // NAVEGAÇÃO DA ÁREA DE TRABALHO
    // ==========================================

    private void ZoomIn_Click(object sender, RoutedEventArgs e)
    {
        ChangeWorkspaceZoom(_workspaceZoom * WorkspaceZoomStep);
    }

    private void ZoomOut_Click(object sender, RoutedEventArgs e)
    {
        ChangeWorkspaceZoom(_workspaceZoom / WorkspaceZoomStep);
    }

    private void ZoomReset_Click(object sender, RoutedEventArgs e)
    {
        ChangeWorkspaceZoom(1.0);
    }

    private void WorkspaceScrollViewer_PreviewMouseWheel(
        object sender, MouseWheelEventArgs e)
    {
        // A roda sem Ctrl continua sendo a rolagem padrão do ScrollViewer.
        if ((Keyboard.Modifiers & ModifierKeys.Control) != ModifierKeys.Control)
            return;

        double factor = e.Delta > 0
            ? WorkspaceZoomStep
            : 1.0 / WorkspaceZoomStep;

        ChangeWorkspaceZoom(
            _workspaceZoom * factor,
            e.GetPosition(WorkspaceScrollViewer));

        e.Handled = true;
    }

    private void ChangeWorkspaceZoom(double requestedZoom, Point? anchor = null)
    {
        double newZoom = Math.Clamp(
            requestedZoom, MinWorkspaceZoom, MaxWorkspaceZoom);

        if (Math.Abs(newZoom - _workspaceZoom) < 0.0001)
            return;

        // O ponto sob o cursor (ou o centro da área visível)
        // deve permanecer aproximadamente no mesmo lugar após o zoom.
        Point viewportPoint = anchor ?? new Point(
            WorkspaceScrollViewer.ViewportWidth / 2,
            WorkspaceScrollViewer.ViewportHeight / 2);

        double x = Math.Clamp(
            viewportPoint.X, 0, WorkspaceScrollViewer.ViewportWidth);
        double y = Math.Clamp(
            viewportPoint.Y, 0, WorkspaceScrollViewer.ViewportHeight);

        double horizontalOffset = WorkspaceScrollViewer.HorizontalOffset;
        double verticalOffset = WorkspaceScrollViewer.VerticalOffset;

        double ratio = newZoom / _workspaceZoom;
        _workspaceZoom = newZoom;

        WorkspaceScaleTransform.ScaleX = newZoom;
        WorkspaceScaleTransform.ScaleY = newZoom;
        ZoomLevelText.Text = $"{newZoom * 100:0}%";

        // LayoutTransform muda o tamanho rolável. Atualizamos o layout
        // antes de restaurar o ponto de referência na viewport.
        WorkspaceScrollViewer.UpdateLayout();

        WorkspaceScrollViewer.ScrollToHorizontalOffset(
            (horizontalOffset + x) * ratio - x);

        WorkspaceScrollViewer.ScrollToVerticalOffset(
            (verticalOffset + y) * ratio - y);
    }

    private void WorkspaceScrollViewer_PreviewMouseDown(
        object sender, MouseButtonEventArgs e)
    {
        if (e.ChangedButton != MouseButton.Middle)
            return;

        _panStartPoint = e.GetPosition(WorkspaceScrollViewer);
        _panStartHorizontalOffset = WorkspaceScrollViewer.HorizontalOffset;
        _panStartVerticalOffset = WorkspaceScrollViewer.VerticalOffset;

        _isPanningWorkspace = WorkspaceScrollViewer.CaptureMouse();

        if (_isPanningWorkspace)
        {
            WorkspaceScrollViewer.Cursor = Cursors.SizeAll;
            e.Handled = true;
        }
    }

    private void WorkspaceScrollViewer_PreviewMouseMove(
        object sender, MouseEventArgs e)
    {
        if (!_isPanningWorkspace)
            return;

        if (e.MiddleButton != MouseButtonState.Pressed)
        {
            StopWorkspacePanning();
            return;
        }

        Point current = e.GetPosition(WorkspaceScrollViewer);

        WorkspaceScrollViewer.ScrollToHorizontalOffset(
            _panStartHorizontalOffset + _panStartPoint.X - current.X);

        WorkspaceScrollViewer.ScrollToVerticalOffset(
            _panStartVerticalOffset + _panStartPoint.Y - current.Y);

        e.Handled = true;
    }

    private void WorkspaceScrollViewer_PreviewMouseUp(
        object sender, MouseButtonEventArgs e)
    {
        if (!_isPanningWorkspace || e.ChangedButton != MouseButton.Middle)
            return;

        StopWorkspacePanning();
        e.Handled = true;
    }

    private void WorkspaceScrollViewer_LostMouseCapture(
        object sender, MouseEventArgs e)
    {
        _isPanningWorkspace = false;
        WorkspaceScrollViewer.Cursor = null;
    }

    private void StopWorkspacePanning()
    {
        _isPanningWorkspace = false;
        WorkspaceScrollViewer.Cursor = null;

        if (WorkspaceScrollViewer.IsMouseCaptured)
            WorkspaceScrollViewer.ReleaseMouseCapture();
    }

    // ==========================================
    // MOVIMENTAÇÃO DOS BLOCOS
    // ==========================================


    private bool IsGraphReady() =>
        _executor.CanExecute(_graph, _inputImages, out _);

    private void ScheduleAutomaticExecution()
    {
        _previewTimer.Stop();

        if (!_executor.CanExecute(_graph, _inputImages, out string error))
        {
            StatusText.Text = error;
            return;
        }

        _previewTimer.Start();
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

    // ==========================================
    // ATUALIZAÇÃO DAS CONEXÕES VISUAIS
    // ==========================================

    private void UpdateAllPaths()
    {
        foreach (var item in _paths)
        {
            UpdatePath(item.Key, item.Value);
        }
    }

    private void UpdatePath(
        BlockConnection connection,
        ShapePath path)
    {
        BlockControl source =
            _controls[connection.SourceNodeId];

        BlockControl target =
            _controls[connection.TargetNodeId];

        // Coordenadas das portas no Canvas.
        Point start = source.GetPortPosition(
            connection.SourcePort, PortDirection.Output, EditorCanvas);

        Point end = target.GetPortPosition(
            connection.TargetPort, PortDirection.Input, EditorCanvas);

        // Distância usada para controlar a curvatura.
        double distance = Math.Max(
            40,
            Math.Abs(end.X - start.X) / 2
        );

        Point control1 = new(
            start.X + distance,
            start.Y
        );

        Point control2 = new(
            end.X - distance,
            end.Y
        );

        // Cria uma curva Bézier.
        var figure = new PathFigure
        {
            StartPoint = start
        };

        figure.Segments.Add(
            new BezierSegment(
                control1,
                control2,
                end,
                true
            )
        );

        var geometry = new PathGeometry();

        geometry.Figures.Add(figure);

        path.Data = geometry;
    }


    private void BlockEditorWindow_PreviewKeyDown(
        object sender,
        KeyEventArgs e)
    {
        if (e.Key != Key.Delete)
            return;

        if (_selectedBlock is null)
            return;

        // Não interfere na edição de campos de texto.
        if (Keyboard.FocusedElement is TextBoxBase)
            return;

        RemoveSelectedBlock();

        e.Handled = true;
    }

    private void DeleteSelected_Click(
    object sender, RoutedEventArgs e)
    {
        RemoveSelectedBlock();
    }

    private void AddComplement_Click(
    object sender,
    RoutedEventArgs e)
    {
        AddNode(BlockType.Complement);
    }

}
