# Winfy

Aplicativo gratuito e de código aberto para personalizar o Windows 11: ponteiro do mouse, papel de parede, ícones, cores, barra de tarefas e avisos de volume e brilho. Tudo tem prévia antes de aplicar e pode voltar ao original.

![Tela inicial do Winfy](docs/imagens/inicio.png)

## Baixar e usar

**[Baixar o Winfy para Windows 11](https://github.com/Marcos-Codfy/winfy/releases/latest/download/Winfy.zip)**

1. Extraia o `Winfy.zip` em uma pasta fixa, como `Documentos\Winfy`. O Winfy abre junto com o Windows a partir dela, então evite mudá-la de lugar.
2. Abra o `Winfy.exe`. O programa não tem assinatura digital paga, por isso o Windows pode mostrar "O Windows protegeu o computador". Para continuar, clique em **Mais informações** e em **Executar assim mesmo**.
3. Aceite o pedido de administrador. Ele é usado para trocar o ícone padrão das pastas e os atalhos de todos os usuários. Se você recusar, o resto continua funcionando.
4. Escolha uma seção no menu, veja a prévia e clique em **Aplicar no Windows**.

**Requisitos:** Windows 11 de 64 bits. O .NET Framework 4.8 e o WebView2, usados pelo Winfy, já vêm no Windows 11.

**Testado em:** um único computador, com o Windows 11 compilação 26300. A barra de tarefas depende de partes internas do Windows, que podem mudar entre versões. Se algo não funcionar no seu, [abra uma issue](https://github.com/Marcos-Codfy/winfy/issues) com a versão do Windows.

### Voltar ao original e desinstalar

1. Na tela **Início**, clique em **Voltar ao original** no cartão do Windows e no do ponteiro.
2. Apague a pasta do Winfy e a pasta `.winfy`, dentro da sua pasta de usuário.

Não apague a pasta `.winfy` com o tema em uso: ela guarda a cópia do que havia antes.

## O que ele faz

| Seção | Opções |
|---|---|
| Papel de parede | Desenhos em 3D ou vetor, em todos os monitores |
| Ícones | Pastas, programas e tipos de arquivo no mesmo estilo, mantendo o logo de cada programa |
| Barra de tarefas | Inteira ou em ilhas separadas, com vários níveis de transparência |
| Bandeja | Wi-Fi, Bluetooth, som, brilho, calendário e notificações em painéis de vidro |
| Avisos | Volume e brilho em vidro, no lugar do aviso do Windows |
| Roletas | Converter arquivos e abrir ferramentas por um menu circular |
| Cores e janelas | Cor de destaque, modo claro ou escuro e cores do Terminal, do PowerShell e do CMD |
| Ponteiro | Estilos com cor fixa ou RGB animado |

| Bandeja | Roletas |
|---|---|
| ![Seção Bandeja](docs/imagens/bandeja.png) | ![Seção Roletas](docs/imagens/roletas.png) |

Para converter vídeo, áudio e imagem, a roleta usa o [FFmpeg](https://ffmpeg.org), que é instalado à parte. No Terminal do Windows:

```powershell
winget install Gyan.FFmpeg.Essentials
```

O [guia de uso](docs/USO.md) explica cada recurso e os limites conhecidos.

## O que muda no computador

- As mudanças são só de aparência. Nenhum arquivo do Windows ou dos programas é alterado.
- Antes da primeira mudança, o estado atual é salvo em `%USERPROFILE%\.winfy`.
- Com as opções da barra ligadas, dois processos leves ficam abertos: um desenha a barra e o outro devolve a barra do Windows se o primeiro falhar.
- O Winfy não coleta dados. As conversões de arquivo acontecem no próprio computador.

## Desenvolvimento

O programa é em C#, compilado com o compilador que já vem no Windows. A interface é em HTML, CSS e JavaScript, exibida pelo WebView2.

### Compilar

Na pasta do projeto, com o PowerShell:

```powershell
powershell -ExecutionPolicy Bypass -File compilar.ps1
```

Isso gera o `Winfy.exe`. Se ele estiver em uso, compile com outro nome: `compilar.ps1 -saida "$PWD\Winfy_novo.exe"`.

Para alterar a interface, instale o [Node.js](https://nodejs.org) e junte os arquivos de `web/` em `ui/app.js` (o script usa o Git Bash):

```powershell
npm install
npm run build
```

### Organização do código

| Pasta | Conteúdo |
|---|---|
| `src/` | Programa em C#, dividido por assunto: `Theme`, `Taskbar`, `Tray`, `Notice`, `Wheel`, `Pointer`, `Startup` e outros |
| `web/` | Interface em MVVM: `model`, `viewmodel` e `view`, mais os desenhos em `art` |
| `ui/` | Página pronta que o programa abre |
| `tests/` | Testes automáticos |
| `docs/` | Guia de uso, imagens e catálogo de componentes visuais |
| `prototipos/` | Páginas usadas para escolher o visual da bandeja e das roletas |

Cada assunto de `src/` segue a Clean Architecture:

- `Domain`: regras e cálculos, sem acesso ao Windows ou ao disco.
- `Application`: casos de uso e as interfaces de que eles precisam.
- `Infrastructure`: implementação dessas interfaces (registro, atalhos, áudio, rede e arquivos).
- `Presentation`: janelas e desenhos na tela.

As classes recebem suas dependências pelo construtor. A montagem fica em `src/Program.cs` e nos arquivos `*Module.cs` e `*Host.cs`. Um teste lê o código e falha se uma camada depender de outra no sentido errado.

### Testar

Os testes usam aparelhos simulados e não alteram a aparência do Windows. O primeiro cria uma chave de teste no registro e a apaga no fim.

```powershell
powershell -ExecutionPolicy Bypass -File tests/core/testar.ps1
powershell -ExecutionPolicy Bypass -File tests/tray/testar.ps1
powershell -ExecutionPolicy Bypass -File tests/wheel/testar.ps1
npm test
```

O último abre a interface no Edge sem janela.

## Contribuir

1. Para uma mudança grande, abra uma issue antes, para combinar o caminho.
2. Faça um fork e crie uma branch.
3. Mantenha a divisão em camadas e inclua um teste para o que mudou.
4. Rode os testes e abra um pull request. Se a mudança for visual, inclua uma imagem de antes e depois.

O código usa nomes em inglês; comentários e textos da tela são em português.

## Como foi feito

Projeto pessoal de [Marcos-Codfy](https://github.com/Marcos-Codfy), estudante de Engenharia de Software. As ideias, as escolhas de visual e a validação são do autor; o código foi escrito com IA como assistente de programação.

## Licença

[MIT](LICENSE). Componentes de terceiros estão em [LICENCAS-DE-TERCEIROS.md](LICENCAS-DE-TERCEIROS.md). Windows é marca da Microsoft; este projeto não tem ligação com ela.
