# Guia de uso

## Como usar
1. Abra o `Winfy.exe`. A tela **Início** mostra o que está em uso e as suas combinações salvas; **Usar agora** aplica uma delas.
2. Para montar outra, escolha uma seção no menu lateral (papel de parede, ícones, barra de tarefas, cores e janelas, pastas ou ponteiro). A prévia ao lado muda na hora, e nada vai para o Windows ainda.
3. A barra de baixo diz quantas alterações faltam aplicar. Use **Aplicar**, **Desfazer** (Ctrl+Z), **Descartar** ou **Salvar combinação** (Ctrl+S).
4. **Voltar ao original** devolve o que havia antes. Fica só um ajuste invisível no registro, que aponta a pasta padrão para o ícone do próprio Windows. Na primeira instalação, se as pastas continuarem amarelas, saia e entre no Windows uma vez.

A janela não precisa ficar aberta.

## O que o tema muda
- Papel de parede em todos os monitores, em 3D ou em vetor (SVG), cor de destaque e modo claro ou escuro.
- Barra de tarefas: posição, cor e transparência (vidro fosco, translúcida, transparente ou sólida).
- Ícones da Lixeira, das pastas, dos atalhos de programas e dos tipos de arquivo. O desenho usa o logo original do programa, então um PDF aberto pelo Brave mantém o leão.
- Cores do Terminal, do PowerShell e do Prompt de Comando (CMD). Valem para as janelas abertas depois de aplicar.
- Formato da barra de tarefas: inteira ou em ilhas separadas, uma para os aplicativos e outra para a bandeja (rede, som, bateria e relógio). As ilhas acompanham a quantidade de ícones e o espaço entre elas deixa o clique passar.
- Bandeja de vidro, quando a barra está em ilhas: sete vidros, três desenhos de ícone (traço fino, cheio ou dois tons), quatro paletas ou cores próprias, em ilha única ou gotas. A opção "Original" mantém a bandeja do Windows.
- Botão Iniciar, com opção de manter o original.
- Apps da Microsoft Store fixados no menu Iniciar. O tema cria atalhos com o ícone novo na pasta "Apps do tema" do menu e troca os fixados por eles, na mesma ordem.
- Lugares do Explorador: Início, Galeria, Área de Trabalho, Downloads, Documentos, Imagens, Músicas, Vídeos, Este Computador, discos, Rede, Linux e Painel de Controle.

Todas as pastas do Windows usam o ícone do tema, em qualquer tamanho. Por isso, elas deixam de mostrar a miniatura dos arquivos que têm dentro. Fotos e vídeos continuam com miniatura. O Explorador de Arquivos fica laranja, para se destacar na barra.

O menu Iniciar pode mostrar alguns ícones antigos até o próximo login. O Winfy não reinicia o menu sozinho, porque isso pode apagar itens fixados.

## Bandeja de vidro
- **Rede, som e bateria** abrem o painel rápido: Wi-Fi, Bluetooth, modo avião, música, Projetar, luz noturna, economia de energia, brilho, volume e atalhos.
- **Wi-Fi** abre a lista de redes, para conectar, desconectar, digitar a senha ou esquecer uma rede. **Bluetooth** abre os aparelhos pareados e mostra a carga do fone ligado, quando ele a informa ao Windows. O botão ao lado do volume abre as saídas de som e o volume de cada programa. O botão direito em Wi-Fi e Bluetooth liga e desliga direto. Esc volta uma tela.
- A lista de Wi-Fi mostra a rede conectada e, abaixo, as outras do sinal mais forte para o mais fraco. As de sinal muito fraco ficam atrás de um botão.
- **Setinha** mostra os programas ocultos, começando pela última lista conhecida. O botão esquerdo abre o programa e o direito mostra o menu dele. "Escolher ícones" abre a página do Windows que define o que fica na barra.
- **Relógio** abre o calendário e as notificações. No calendário, clique no título para escolher o mês e, de novo, para escolher o ano. As setas e a roda do mouse avançam e voltam, Esc volta uma página e **Hoje** traz de volta a data atual. **Idioma** troca o teclado. A roda do mouse sobre a ilha muda o volume.
- **Música:** o painel comanda o programa que está tocando. Se nenhum estiver, vale o último que você usou.
- **Cores próprias:** se uma cor deixar o texto ou o ícone difícil de ler, o Winfy usa o tom legível mais próximo e avisa.

## Ilha dos aplicativos e avisos
- **Vidro da bandeja**, na seção Barra de tarefas, deixa a ilha dos aplicativos com o mesmo vidro da bandeja e os ícones com a cor cheia. Os cliques continuam indo para a barra do Windows.
- **Avisos** troca o aviso de volume e brilho do Windows por um de vidro, que aceita arrastar. A opção original continua disponível.

## Roletas
Ficam desligadas até serem ligadas na seção **Roletas**.
- **Converter arquivos:** segure um arquivo com o mouse, aperte a tecla escolhida (apóstrofo, de início) e solte no formato. O arquivo novo nasce na mesma pasta e o original não muda. Soltar no meio ou apertar Esc cancela. Dá para arrastar vários do mesmo tipo.
- **Ferramentas:** Ctrl + Espaço (ou outro atalho) abre copiar texto da tela, conta-gotas, captura, gravação, itens copiados, fixar janela, não dormir e foco de 25 minutos.
- Nos editores de código, o atalho pode ficar com o editor, que o usa para sugestões.
- Vídeo, áudio e imagem usam o FFmpeg, instalado à parte com `winget install Gyan.FFmpeg.Essentials`. O Winfy também aceita o `ffmpeg.exe` em uma pasta `ffmpeg` ao lado do programa. PDF e leitura de texto usam recursos do Windows. Documentos do Word precisam do Word instalado. Tudo acontece neste computador.

## O que não muda
- Arquivos abertos por alguns aplicativos da Microsoft Store: trocar o ícone deles mudaria o programa que abre o arquivo. O Bloco de Notas é exceção: `.txt` e `.log` mudam e continuam abrindo nele.
- Pastas de fora do Windows, como as do Linux (WSL), que podem usar um ícone próprio.
- Aplicativos da Store na lista "Todos" do menu Iniciar.

Se uma janela do Explorador já estava aberta ao aplicar, feche e abra de novo para ver os ícones da barra lateral.

O ícone do botão Iniciar e as ilhas são mantidos por um processo leve do Winfy, que abre junto com o Windows. Sem ele, o botão volta ao desenho original. Um segundo processo, menor, acompanha o primeiro: se ele for encerrado à força, a barra volta inteira e o Winfy reabre a parte das ilhas.

Na lista "Todos" do menu Iniciar, os apps da Store continuam também com o ícone original, porque ele fica dentro do pacote de cada app.

## Segurança
- Pede administrador para trocar a pasta padrão e os atalhos de todos os usuários. Se a permissão for negada, o resto funciona.
- Não altera arquivos do Windows nem dos programas.
- O estado anterior é salvo em `%USERPROFILE%\.winfy` antes de qualquer mudança, com uma cópia de cada atalho. Não apague essa pasta com o tema em uso.
- Cada pasta personalizada recebe um `desktop.ini` oculto. Em repositórios Git, ele é ignorado só na cópia local.
- A transparência da barra é refeita a cada login pelo Winfy. Com o ícone do botão Iniciar ligado, ele continua aberto em segundo plano; sem ele, encerra sozinho.
- Os itens fixados originais ficam copiados em `fixados_original.json`, na mesma pasta.

## Linha de comando
`Winfy.exe --aplicar ponteiro|windows`, `Winfy.exe --restaurar ponteiro|windows`.

`Winfy.exe --tela SEÇÃO ARQUIVO.png [LARGURA ALTURA]` salva a imagem de uma seção, sem alterar nada.
