# Imagens para testar o PSE-Image

**Disciplina:** Processamento de Imagens — 2026/2  
**Aluno:** Bruno Guimarães Bitencourt  
**Professora:** Carolina S. Jerônimo

Este diretório contém **21 imagens PNG sintéticas** (`t1.png` a `t21.png`) preparadas para demonstrar os filtros, a segmentação, as operações morfológicas, a diferença entre imagens, o carregamento e a gravação de PNG.

> As imagens são criadas para testes didáticos e não são fotografias de terceiros. Quase todas têm 384 × 384 pixels; **t17.png** tem 256 × 256 e **t18.png** tem 21 × 21. **t13.png** é RGB; **t14.png** é RGBA; as demais são em escala de cinza.

## Como utilizar no programa

1. Na raiz do projeto, execute `dotnet run --project src/PSEImage.Desktop` (Windows com .NET 10).
2. No editor, selecione ou crie um bloco **Imagem** e clique em **Carregar PNG**.
3. Abra um PNG desta pasta `test-data/`.
4. Conecte a porta **azul** de saída à porta **verde** de entrada de outro bloco.
5. Configure o bloco pelo painel da direita; se desejar, adicione um bloco de **Exibição**.
6. Execute o fluxo e compare a prévia com o comportamento indicado abaixo.
7. Para salvar, conecte **Gravação PNG** ao fluxo e clique em **Salvar PNG** no próprio bloco (ou no painel lateral). Apenas executar o fluxo não grava arquivos.

**Atenção:** cada bloco presente no grafo precisa de suas entradas conectadas. Exclua blocos soltos antes de executar. Para comparar dois filtros, crie ramificações a partir da mesma imagem e use blocos de exibição separados.

## Índice das imagens

| Imagem | Padrão | Melhor aplicação |
|---|---|---|
| [t1.png](./t1.png) | GRADIENTE + DEGRAUS | Brilho, Complemento, Convolução |
| [t2.png](./t2.png) | FORMAS LIMPAS | Referência de t3, Exibição, Brilho |
| [t3.png](./t3.png) | SAL E PIMENTA | Mediana, Média, Diferença (t2/t3) |
| [t4.png](./t4.png) | BORDA VERTICAL | Laplaciano, Complemento, Gaussiano |
| [t5.png](./t5.png) | LINHAS E CONTORNOS | Laplaciano, Média, Gaussiano |
| [t6.png](./t6.png) | DUAS CLASSES | Otsu, Erosão, Dilatação |
| [t7.png](./t7.png) | ILUMINAÇÃO IRREGULAR | Otsu e suas limitações |
| [t8.png](./t8.png) | LINHAS BINÁRIAS | Erosão (quadrado/cruz) |
| [t9.png](./t9.png) | PONTOS BINÁRIOS | Dilatação (quadrado/cruz) |
| [t10.png](./t10.png) | BURACOS PRETOS | Erosão, Dilatação |
| [t11.png](./t11.png) | XADREZ | Média, Gaussiano, Laplaciano |
| [t12.png](./t12.png) | GRADIENTE COM RUÍDO | Mediana versus Média |
| [t13.png](./t13.png) | COLORIDA RGB | Leitura PNG + conversão para cinza |
| [t14.png](./t14.png) | TRANSPARÊNCIA RGBA | Leitura PNG + composição sobre branco |
| [t15.png](./t15.png) | CENA A | Diferença (inputA); compare com t16 |
| [t16.png](./t16.png) | CENA B ALTERADA | Diferença (inputB); compare com t15 |
| [t17.png](./t17.png) | CENA B 256x256 | Diferença com redimensionamento |
| [t18.png](./t18.png) | IMAGEM PEQUENA | Tratamento de bordas e máscaras |
| [t19.png](./t19.png) | CINZA UNIFORME | Otsu sem limiar válido, Complemento |
| [t20.png](./t20.png) | ÁGUA SINTÉTICA | Média, Gaussiano, Laplaciano |
| [t21.png](./t21.png) | PEDRAS SINTÉTICAS | Média, Gaussiano, Laplaciano |

## Roteiros detalhados de teste

Os cenários abaixo foram preservados do guia original da massa de testes, com parâmetros e resultados esperados.

### 01 — LEITURA + ESCALA DE CINZA


**Imagem:** t13.png (RGB); depois t14.png (RGBA).  

**Fluxo:** Imagem -> Exibição  

**Esperado:** t13 perde as cores e fica em tons de cinza; regiões  
vermelha, verde e azul adquirem níveis diferentes. Em t14, a  
transparência é composta sobre FUNDO BRANCO na importação.  

### 02 — BRILHO


**Imagem:** t1.png ou t2.png.  

**Fluxo:** Imagem -> Brilho -> Exibição  

**Ajustes:** brilho +70; depois -70.  

**Esperado:** áreas claras aumentam/estouram em 255 ao usar +70;  
áreas escuras diminuem e chegam a 0 ao usar -70.  

### 03 — COMPLEMENTO


**Imagem:** t4.png ou t1.png.  

**Fluxo:** Imagem -> Complemento -> Exibição  

**Esperado:** um pixel x vira 255-x. Em t4, regiões claras e  
escuras trocam de lado; no gradiente t1, a rampa se inverte.  

### 04 — MÉDIA (CONVOLUÇÃO)


**Imagem:** t11.png (tabuleiro), t5.png ou t20.png.  

**Fluxo:** Imagem -> Convolução [preset Média, 3x3] -> Exibição  

**Esperado:** redução de variações locais e leve borramento de  
bordas; compare com tamanho 7x7 para efeito mais forte.  

### 05 — GAUSSIANO (CONVOLUÇÃO)


**Imagem:** t11.png, t5.png ou t21.png.  

**Fluxo:** Imagem -> Convolução [preset Gaussiano, 3x3] -> Exibição  

**Esperado:** suavização, priorizando pixels perto do centro;  
compare ao filtro de Média com o mesmo tamanho.  

### 06 — MEDIANA (RUÍDO SAL E PIMENTA)


**Imagem:** t3.png; compare com t2.png (referência limpa).  

**Alternativa:** t12.png.  

**Fluxo:** Imagem -> Convolução [preset Mediana, 3x3] -> Exibição  

**Esperado:** vários pontos brancos/preto isolados desaparecem.  
Compare com Média 3x3: a Média costuma borrar mais as bordas.  

### 07 — LAPLACIANO (CONTORNOS)


**Imagem:** t4.png ou t5.png.  

**Fluxo:** Imagem -> Convolução [preset Laplaciano, 3x3] -> Exibição  

**Ajuste:** ativar "Usar valor absoluto (bordas)".  

**Esperado:** região uniforme fica predominantemente preta,  
enquanto os limites de formas produzem linhas brilhantes.  

### 08 — MÁSCARA PERSONALIZADA + FRAÇÕES


**Imagem:** t1.png ou t11.png.  

**Fluxo:** Imagem -> Convolução [Personalizado, 3x3] -> Exibição  
Ajuste A: substituir os 9 pesos iniciais 1 por 1/9.  

**Esperado:** suavização equivalente à média 3x3.  
Ajuste B: zerar todos os 9 pesos, deixando SOMENTE o central = 1.  

**Esperado:** imagem igual à original (kernel identidade).  
Ajuste C: usar 0,5, 0.5, -2/3 em células para demonstrar  
aceitação de decimais e frações. 1/0 deve ser rejeitado.  

**OBS:** matriz 3x3 TODA igual a 1 provoca somas grandes e  
frequentemente pixels saturados em 255; NÃO é o preset Média.  

### 09 — SEGMENTAÇÃO OTSU


**Imagem:** t6.png; compare com t7.png.  

**Fluxo:** Imagem -> Otsu -> Exibição  
Esperado em t6: fundo preto (0), objetos brancos (255),  
com dois picos no histograma antes do processamento.  
Em t7: iluminação irregular pode atrapalhar a separação;  
é um teste intencional das limitações do método global.  

### 10 — EROSÃO


**Imagens:** t8.png e t10.png.  

**Fluxo:** Imagem -> Erosão [quadrado 3x3] -> Exibição  

**Esperado:** linhas finas brancas somem ou afinam em t8;  
em t10, a área branca encolhe e os buracos pretos aumentam.  
Trocar para Cruz e comparar as partes que resistem à erosão.  
A erosão utiliza o MÍNIMO local (Fit para imagens binárias).  

### 11 — DILATAÇÃO


**Imagens:** t9.png e t10.png.  

**Fluxo:** Imagem -> Dilatação [quadrado 3x3 ou 11x11] -> Exibição  

**Esperado:** pontos brancos crescem (11x11 evidencia mais), e  
buracos pretos pequenos  
podem diminuir ou fechar. Com Cruz, as manchas expandidas  
apresentam formato de cruz em torno de pontos isolados.  
A dilatação utiliza o MÁXIMO local (Hit para imagens binárias).  

### 12 — DIFERENÇA ABSOLUTA ENTRE DUAS IMAGENS


**Imagens:** t15.png no inputA e t16.png no inputB.  

**Fluxo:** Imagem(t15) ---inputA--> Diferença -> Exibição  
Imagem(t16) ---inputB-->  

**Ajuste:** Absoluta.  

**Esperado:** regiões que mudaram ficam claras; regiões idênticas  
ficam pretas. Inverter A/B não muda a diferença absoluta.  

### 13 — DIFERENÇA SATURADA (ORDENS IMPORTAM)


**Imagens:** t15.png no inputA e t16.png no inputB.  

**Ajuste:** Saturada (max(inputA-inputB, 0)).  

**Esperado:** só as diferenças POSITIVAS aparecem. Trocar A/B altera  
o resultado, evidenciando o limite inferior em zero.  

### 14 — DIFERENÇA COM TAMANHOS DIFERENTES


**Imagens:** t15.png (384x384) no inputA e t17.png (256x256) no inputB.  

**Ajuste:** Absoluta.  

**Esperado:** o programa redimensiona automaticamente inputB pela  
interpolação do vizinho mais próximo para 384x384.  
Algumas discrepâncias podem surgir devido ao redimensionamento.  

### 15 — GRAVAÇÃO PNG E EXIBIÇÃO EM QUALQUER PONTO


**Imagem:** t6.png ou t3.png.  

**Fluxo:** Imagem -> Otsu/Mediana -> Gravação PNG -> Exibição  

**Esperado:** a imagem recebida pelo bloco de gravação aparece na  
prévia. Ao clicar "Salvar PNG" no bloco, escolher caminho e  
salvar, o arquivo existe e pode ser aberto. A saída azul da  
gravação transporta a imagem sem modificá-la.  

**IMPORTANTE:** "Executar fluxo" sozinho não salva arquivo.  

### 16 — TESTES DE BORDA E CASO LIMITE


**Imagens:** t18.png (21x21) e t19.png (uniforme 128).  

**Para t18:** ampliar a prévia; aplicar Média 3x3 e Erosão 3x3;  
verificar influência da borda e diferenças nas convenções.  
Convolução e Mediana replicam bordas; morfologia usa exterior 0.  

**Para t19:** Otsu não encontra limiar que separe duas classes;  
resultado esperado é preto; Complemento resulta em 127.  

### 17 — TEXTURAS PARA COMPARAR FILTROS


**Imagens:** t20.png (água sintética), t21.png (pedras sintéticas).  

**Fluxo:** Imagem -> Convolução (Média / Gaussiano / Laplaciano) -> Exibição  

**Esperado:** suavização de detalhes em Média/Gaussiano; contornos  
e mudanças locais evidenciados pelo Laplaciano.  

## Sequência sugerida para o vídeo (4 a 5 minutos)

1. **t13.png:** carregar imagem RGB e mostrar conversão para cinza.
2. **t1.png:** demonstrar brilho e complemento.
3. **t3.png** (referência **t2.png**): Mediana versus Média.
4. **t4.png:** demonstrar o Laplaciano realçando bordas.
5. **t6.png:** executar Otsu e depois erosão ou dilatação.
6. **t9.png:** comparar a dilatação com elementos em Cruz e Quadrado.
7. **t15.png** e **t16.png:** mostrar diferença absoluta e saturada.
8. **Gravação PNG:** salvar uma saída do grafo e abrir o arquivo gerado.

## Observações técnicas

- Os presets de convolução possuem seus próprios coeficientes. No modo personalizado, uma matriz 3×3 preenchida com `1` **não é** a Média 3×3; para a média, use `1/9` em cada posição.
- Convolução e Mediana **replicam os pixels de borda**; Erosão e Dilatação consideram **fundo preto (0) fora da imagem**.
- Otsu é uma segmentação global: a imagem `t7.png` demonstra como a iluminação desigual pode afetar o resultado.
- No bloco Diferença, a segunda entrada é redimensionada pelo método do **vizinho mais próximo** quando as dimensões são diferentes.
- O diretório contém somente arquivos de entrada. Os PNGs gerados pelos testes podem ser salvos em outra pasta para não misturar com a massa original.
