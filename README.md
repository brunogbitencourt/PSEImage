# PSE-Image — Processamento de Imagens 2026/2

**Aluno:** Bruno Guimarães Bitencourt  
**Professora:** Carolina S. Jerônimo  
**Disciplina:** Processamento de Imagens 2026/2 — PUC Minas

Editor visual de processamento de imagens criado com **C# / .NET 10 / WPF**.
O usuário conecta blocos, configura parâmetros, visualiza os resultados
e pode gravar saídas intermediárias ou finais em PNG.

## Imagens e cenários para demonstração

A pasta **[test-data](./test-data/README.md)** contém 21 imagens PNG (`t1.png` a `t21.png`) e um guia em Markdown com **17 cenários práticos**, indicando os blocos, configurações e resultados esperados. Utilize essa massa de testes para validar os filtros e gravar o vídeo da disciplina.

## Executar (Windows)

É necessário o SDK do .NET 10 com suporte a WPF.

```powershell
dotnet restore
dotnet build
dotnet test
dotnet run --project src/PSEImage.Desktop/PSEImage.Desktop.csproj
```

O programa **abre diretamente no editor de blocos**. O arquivo
`MainWindow.xaml` é uma tela legada e não é mais a janela inicial.

## Manual rápido

1. No catálogo à esquerda, adicione ou selecione um bloco **Imagem**.
2. Clique em **Carregar PNG** no painel da direita e escolha um arquivo.
   A imagem é convertida para escala de cinza.
3. Adicione os blocos de processamento desejados e conecte-os clicando
   primeiro na **porta de saída** (azul) e depois na **porta de entrada** (verde).
4. Ajuste os parâmetros no painel à direita ao selecionar cada bloco.
5. Use **Exibição** para mostrar uma imagem e **Gravação PNG** para salvá-la
   em qualquer etapa. Cada bloco de gravação tem **entrada e saída**,
   permitindo continuar o processamento depois dele.
6. Execute o grafo pelo botão **Executar fluxo**. O editor também recalcula
   automaticamente quando o fluxo está completo e os parâmetros mudam.
7. Clique no **Salvar PNG** dentro do bloco de gravação, ou em
   **Salvar PNG deste bloco** no painel direito, e selecione o destino.
   **Arquivos só são gravados após esse clique**; a execução do grafo
   não escreve nada automaticamente.
8. O botão **Salvar imagem PNG** abaixo da prévia continua disponível
   para exportar qualquer outro bloco.

### Blocos disponíveis

- **Imagem**: importação de PNG e conversão para cinza.
- **Brilho**: ajuste pontual de intensidade.
- **Convolução**: máscaras personalizadas ou presets Média,
  Gaussiano, Laplaciano e Mediana.
- **Complemento**: negativo da imagem.
- **Otsu**: segmentação automática, com histograma e limiar.
- **Diferença**: comparação de duas imagens (se necessário, redimensiona
  a segunda entrada por vizinho mais próximo).
- **Erosão e Dilatação**: morfologia com elemento estruturante quadrado
  ou em cruz, configurável de 3×3 a 11×11.
- **Exibição**: recebe a imagem e mostra a prévia.
- **Gravação PNG**: recebe uma imagem e a encaminha à saída;
  o botão próprio permite salvar em disco.

### Pesos de convolução

No modo **Personalizado**, as novas máscaras começam com coeficientes
iguais a `1`. Os pesos podem ser inseridos como `1/9`, `-2/3`,
`0,5` ou `0.5`. O valor é usado como `double` e a expressão digitada
permanece visível. Valores inválidos, como `1/0`, são rejeitados.
Os presets possuem coeficientes matemáticos próprios; uma máscara toda
com `1` **não equivale** a uma máscara de média.

### Navegação

- **Arrastar um bloco:** clique e arraste sua área.
- **Conectar:** clique na porta de saída e depois na porta de entrada.
- **Excluir:** selecione um bloco e pressione **Delete** fora dos campos
  de texto, ou use o botão de exclusão.
- **Zoom:** use os botões acima do workspace ou **Ctrl + roda do mouse**.
- **Mover o workspace:** arraste com o botão do meio.

## Roteiro sugerido para o vídeo (4 a 5 minutos)

- **0:00–0:30:** apresentar o título, aluno, professora e objetivo do PSE.
- **0:30–1:15:** mostrar carregamento de PNG, conexões e brilho/complemento.
- **1:15–2:15:** demonstrar a convolução personalizada (`1/9`)
  e comparar Média, Gaussiano, Laplaciano e Mediana.
- **2:15–3:15:** apresentar Otsu e o histograma; aplicar Erosão e Dilatação
  com elementos quadrado e em cruz.
- **3:15–4:00:** mostrar Diferença de imagens, as prévias e o grafo com ramos.
- **4:00–4:45:** adicionar **Gravação PNG** no fluxo, salvar a saída e
  abrir o arquivo gerado; encerrar com o panorama dos requisitos.

## Gerar executável

No Windows, com o SDK instalado:

```powershell
dotnet publish src/PSEImage.Desktop/PSEImage.Desktop.csproj -c Release -r win-x64 --self-contained true
```

O executável e as dependências ficam na pasta `publish` da
configuração gerada. Para apresentação em laboratório, siga a
orientação da professora de gerar o executável presencialmente.

## Organização

- `src/PSEImage.Processing`: algoritmos implementados sem bibliotecas
  de visão computacional.
- `src/PSEImage.Engine`: catálogo, parâmetros, conexões e execução do grafo.
- `src/PSEImage.Desktop`: interface WPF e leitura/escrita de PNG.
- `tests/PSEImage.Tests`: testes unitários e de integração.
