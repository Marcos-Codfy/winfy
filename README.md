<div align="center">

<sub>**Português** · [English](README.en.md)</sub>

<img src="docs/imagens/logo.png" width="72" alt="Ícone do Winfy" />

# Winfy

Meu aplicativo gratuito para personalizar o Windows 11, que fiz em C#.<br />
Troca ponteiro, papel de parede, ícones, cores e barra de tarefas, com prévia antes de aplicar e volta ao original.

![Windows 11](https://img.shields.io/badge/Windows%2011-0078D4)
![C#](https://img.shields.io/badge/C%23-5-512BD4)
![.NET Framework](https://img.shields.io/badge/.NET%20Framework-4.8-512BD4?logo=dotnet&logoColor=white)
![WebView2](https://img.shields.io/badge/WebView2-0F7C8A)
![JavaScript](https://img.shields.io/badge/JavaScript-F7DF1E?logo=javascript&logoColor=black)
![Arquitetura: Clean Architecture + MVVM](https://img.shields.io/badge/arquitetura-Clean%20Architecture%20%2B%20MVVM-7B2CBF)
![Idioma: português](https://img.shields.io/badge/idioma-portugu%C3%AAs-3D1466)
[![Licença: MIT](https://img.shields.io/badge/licen%C3%A7a-MIT-FF6B00)](LICENSE)

**[Baixar para Windows 11](https://github.com/Marcos-Codfy/winfy/releases/latest/download/Winfy.zip)** · [Ver as versões](https://github.com/Marcos-Codfy/winfy/releases)

<img src="docs/imagens/inicio.webp" width="800" alt="Tela inicial do Winfy: o tema e o ponteiro em uso, e abaixo três combinações salvas com papéis de parede de cubo mágico." />

</div>

## O que o Winfy tem

- **Papel de parede e ícones:** desenhos em 3D ou vetor, com pastas, programas e tipos de arquivo no mesmo estilo. Cada programa mantém o próprio logo.
- **Barra de tarefas em ilhas:** aplicativos e bandeja ficam separados, em vidro, com vários níveis de transparência, também nos outros monitores.
- **Bandeja de vidro:** Wi-Fi, Bluetooth, som, brilho, calendário e notificações em um painel próprio, com avisos de volume e brilho no mesmo visual.
- **Roletas:** menus circulares para converter arquivos e abrir ferramentas, como captura de tela e conta-gotas.
- **Cores:** cor de destaque, modo claro ou escuro e cores do Terminal, do PowerShell e do CMD.
- **Ponteiro:** estilos com cor fixa ou RGB animado.
- **Volta ao original:** o estado anterior é salvo antes da primeira mudança, e um botão devolve a aparência de antes.

<div align="center">
<img src="docs/imagens/recursos.webp" width="800" alt="Prévias do Winfy: área de trabalho com barra em ilhas, painel da bandeja de vidro, roletas de conversão e de ferramentas, pastas no Explorador de Arquivos e cores do PowerShell." />

<sub>Prévias do próprio aplicativo, com dados fictícios.</sub>
</div>

## Tecnologias

| Parte | O que usa |
|---|---|
| Programa | C# 5 e .NET Framework 4.8, com o compilador que já vem no Windows |
| Interface | HTML, CSS e JavaScript, exibidos pelo WebView2, o navegador embutido do Windows |
| Barra, bandeja e roletas | Janelas próprias desenhadas com a API do Windows (Win32), sem alterar arquivos do sistema |
| Papéis de parede e ícones | three.js para as imagens em 3D, geradas durante o desenvolvimento, e SVG |
| Conversão de arquivos | FFmpeg para vídeo, áudio e imagem, instalado à parte |

## Como usar

Requisito: Windows 11 de 64 bits. O .NET Framework 4.8 e o WebView2 já vêm nele.

1. [Baixe o `Winfy.zip`](https://github.com/Marcos-Codfy/winfy/releases/latest/download/Winfy.zip) e extraia em uma pasta fixa, como `Documentos\Winfy`. O Winfy abre junto com o Windows a partir dela, então evite mudá-la de lugar.
2. Abra o `Winfy.exe`. O programa não tem assinatura digital paga, por isso o Windows pode mostrar "O Windows protegeu o computador". Para continuar, clique em **Mais informações** e em **Executar assim mesmo**.
3. Aceite o pedido de administrador, usado para trocar o ícone padrão das pastas e os atalhos de todos os usuários. Se você recusar, o resto continua funcionando.
4. Escolha uma seção no menu, veja a prévia e clique em **Aplicar no Windows**.

Para converter vídeo, áudio e imagem pela roleta, instale o [FFmpeg](https://ffmpeg.org):

```powershell
winget install Gyan.FFmpeg.Essentials
```

O [guia de uso](docs/USO.md) explica cada recurso e os limites conhecidos.

**Para desinstalar:** na tela **Início**, clique em **Voltar ao original** no cartão do Windows e no do ponteiro. Depois, apague a pasta do Winfy e a pasta `.winfy`, dentro da sua pasta de usuário. Não apague a `.winfy` com o tema em uso: ela guarda a cópia do que havia antes.

### O que muda no computador

- As mudanças são só de aparência. Nenhum arquivo do Windows ou dos programas é alterado.
- Com as opções da barra ligadas, dois processos leves ficam abertos: um desenha a barra e o outro devolve a barra do Windows se o primeiro falhar.
- O Winfy não coleta dados, e as conversões acontecem no próprio computador.
- Testei em um único computador, com dois monitores e o Windows 11 compilação 26300. A barra depende de partes internas do Windows, que podem mudar entre versões. Se algo não funcionar no seu, [abra uma issue](https://github.com/Marcos-Codfy/winfy/issues) com a versão do Windows.

## Como compilar

No PowerShell:

```powershell
git clone https://github.com/Marcos-Codfy/winfy.git
cd winfy
powershell -ExecutionPolicy Bypass -File compilar.ps1
```

Isso gera o `Winfy.exe`. Se ele estiver em uso, compile com outro nome: `compilar.ps1 -saida "$PWD\Winfy_novo.exe"`.

Para alterar a interface, instale o [Node.js](https://nodejs.org) e o Git Bash, e junte os arquivos de `web/` em `ui/app.js`:

```powershell
npm install
npm run build
```

## Arquitetura

Usei Clean Architecture: as regras ficam no centro e não conhecem o Windows, e as partes que falam com o sistema ficam por fora, atrás de interfaces. O código é dividido por assunto, e cada assunto tem as mesmas camadas. As dependências chegam pelo construtor, o que permite testar as regras com um Windows simulado. A interface web usa MVVM, com dados, estado e tela em arquivos separados.

```
src/
  Theme/ Taskbar/ Tray/ Notice/ Wheel/ Pointer/ ...   um assunto por pasta
    Domain/          regras e cálculos, sem acesso ao Windows ou ao disco
    Application/     casos de uso e as interfaces de que eles precisam
    Infrastructure/  registro, atalhos, áudio, rede e arquivos
    Presentation/    janelas e desenhos na tela
  Program.cs, *Module.cs, *Host.cs   criação dos objetos
web/          interface: model, viewmodel, view e desenhos em art
ui/           página pronta que o programa abre
tests/        testes automáticos
docs/         guia de uso, imagens e catálogo de componentes
prototipos/   páginas usadas para escolher o visual da bandeja e das roletas
```

- **Ver os componentes:** abra `docs/design-system.html` no navegador.
- **Contribuir:** faça um fork, mantenha a divisão em camadas, inclua um teste e abra um pull request. Nomes de código em inglês; comentários e textos da tela em português.

## Testes

```powershell
powershell -ExecutionPolicy Bypass -File tests/core/testar.ps1
powershell -ExecutionPolicy Bypass -File tests/tray/testar.ps1
powershell -ExecutionPolicy Bypass -File tests/wheel/testar.ps1
npm test
```

Os testes cobrem a troca e a volta do tema, a bandeja, o volume, as roletas e a interface, com aparelhos simulados e sem mudar a aparência do Windows. Um deles lê o código e falha se uma camada depender de outra no sentido errado. O primeiro cria uma chave de teste no registro e a apaga no fim; o último abre a interface no Edge sem janela.

## Como foi feito

As ideias, a escolha do visual e a validação são minhas. Usei IA como assistente de programação.

Usei as fontes [Manrope](https://github.com/googlefonts/manrope), [JetBrains Mono](https://github.com/JetBrains/JetBrainsMono) e [Sora](https://github.com/sora-xor/sora-font), com licença OFL, o [three.js](https://threejs.org), com licença MIT, e o SDK do WebView2, da Microsoft. Os detalhes estão em [licenças de terceiros](LICENCAS-DE-TERCEIROS.md). O código do Winfy tem licença [MIT](LICENSE). Windows é marca da Microsoft; este projeto não tem ligação com ela.

## Contato

Sou **Marcos Vinicius Muniz Arruda**, estudante de Engenharia de Software em Palmas, Tocantins.

[GitHub](https://github.com/Marcos-Codfy) · [LinkedIn](https://www.linkedin.com/in/marcos-vinicius-muniz-arruda) · [vinicius.codfy@gmail.com](mailto:vinicius.codfy@gmail.com)
