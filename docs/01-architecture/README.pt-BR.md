| 🇺🇸 [en](README.md) | 🇧🇷 [pt-BR](README.pt-BR.md) | 🤖 [ai](README.ai.md) |
|---|---|---|

# 1. Arquitetura

Este capítulo explica **como o código é organizado e por quê**. O objetivo é uma estrutura
simples o bastante para ir de `Program.cs` até a última regra sem estudar um framework antes.

## A única regra: o Core não conhece o MonoGame

```mermaid
flowchart TD
    Program --> SharedStackDuelGame
    SharedStackDuelGame -->|creates| Services[GameServices]
    SharedStackDuelGame --> Scenes
    Scenes --> UI
    Scenes --> Rendering
    Scenes --> Input
    Scenes --> Audio
    Scenes --> Localization
    Scenes --> Settings
    Scenes --> Core
    Input --> Core
    Rendering --> Core
    Settings --> Core
    subgraph Core [Core: pure C#, no MonoGame]
        Duel
        Board
        FallingPiece
        DuelBot
        OpponentCatalog
        EventBus
    end
```

Tudo em `Core/` é C# puro. As setas só apontam **para dentro** do Core, nunca para fora.

- **Testável.** `DuelTests` joga duelos inteiros em milissegundos, sem janela.
- **Reutilizável.** Carreira, duelo rápido, duas pessoas ou o computador: todos usam a mesma
  classe `Duel`. Só mudam as `DuelRules` e os controladores.
- **Simulável.** Bots jogam centenas de duelos por rival em segundos. Foi assim que a carreira
  foi ajustada (veja o [capítulo 4](../04-career-and-balance/README.pt-BR.md#equilíbrio-por-simulação)).

## Pasta por pasta

| Pasta | O que mora ali | Equivalente em um sistema comercial |
|---|---|---|
| `Core/` | `Duel`, `Board`, `FallingPiece`, `DuelRules`, `DuelMatch` | Domínio |
| `Core/Pieces/` | As formas, os conjuntos e o saco embaralhado | Domínio |
| `Core/Controllers/` | A interface dos controladores e o jogador do computador | Serviços de domínio |
| `Core/Career/` | Os rivais, as estrelas e o progresso salvo | Domínio (outro agregado) |
| `Core/Simulation/` | O simulador de equilíbrio | Ferramenta de teste que acompanha o domínio |
| `Core/Events/` | O barramento e os eventos do duelo | Eventos de domínio |
| `Scenes/` | Uma classe por tela, o HUD, efeitos, a máquina de estados das telas | Aplicação / controllers |
| `UI/` | O `Menu` usado por todas as telas | Componentes de interface |
| `Rendering/` | Primitivas, arte dos blocos e retratos, temas, captura | Infraestrutura (saída) |
| `Input/` | Teclado, mouse e controle, e os controladores que os leem | Infraestrutura (entrada) |
| `Platform/` | O que muda entre desktop, navegador e Android | MonoGame |
| `Audio/`, `Audio/Music/` | Efeitos e música sintetizados no código | Infraestrutura |
| `Localization/` | Traduções lidas de `Content/Lang/*.json` | Infraestrutura |
| `Settings/` | Preferências, escolhas do duelo rápido, `JsonFileStore<T>` | Infraestrutura (persistência) |
| `SharedStackDuelGame.cs` | Cria e conecta tudo | Raiz de composição |

Há um só projeto de jogo: as camadas são separadas por pasta e namespace, não por assembly. Para
um jogo deste tamanho, basta.

## Quadrados e pixels

O Core conta em **quadrados**: (0, 0) é o quadrado do canto superior esquerdo do tabuleiro, e as
linhas acima do topo têm número negativo. A tela é uma área virtual fixa de 1280 x 720, ajustada
à janela. `Rendering/BoardLayout.cs` é o único lugar que converte entre os dois, para desenhar e
para o mouse. Um quadrado tem 30 pixels e todo tabuleiro fica sobre o mesmo chão, então um
tabuleiro de outro tamanho não exige mais nenhuma mudança.

## Um jogo, várias plataformas

`Platform/IGamePlatform.cs` lista tudo o que muda entre os sistemas: onde ficam os saves, se o
jogo pode fechar, se ele roda em uma janela, quais controles existem. As cenas fazem
perguntas ("posso sair?") e nunca verificam em que sistema estão.

| Projeto | Classe de plataforma | Saves | Fica de fora |
|---|---|---|---|
| `src/SharedStackDuel` | `DesktopPlatform` | Arquivos | — |
| `src/SharedStackDuel.Web` | `WebPlatform` | `localStorage` do navegador | Capturas, "Sair" |
| `src/SharedStackDuel.Android` | `AndroidPlatform` | Arquivos do aplicativo | Capturas, opções de janela |

Os projetos web e Android incluem os arquivos do projeto de desktop, em vez de referenciar uma
biblioteca, porque cada um compila com um pacote diferente do MonoGame.

O toque entra no mesmo lugar dos outros dispositivos. `PieceTouch` transforma dedos em um `DuelCommand` e não
sabe nada de tabuleiros: ele só recebe a coluna da peça e a última coluna onde ela cabe. Os limites de `Duel`
valem para o dedo também, então um arraste rápido não é mais rápido que uma tecla segurada.

## O caminho de uma tecla

1. `InputState` tira uma foto dos dispositivos uma vez por quadro.
2. O controlador de quem está na vez a transforma em um `DuelCommand`: "uma coluna à esquerda".
3. `Duel.Update` confere as regras, move a peça e publica `PieceMoved`.
4. `DuelScene` ouve o evento e toca um tique. O duelo não sabe que existem sons.

O computador segue o mesmo caminho a partir do passo 2. Ele não tem porta secreta.

## O que muda em relação a um sistema comercial

| Sistema comercial | Este jogo | Por quê |
|---|---|---|
| Requisições vêm e vão | Um **loop** roda 60 vezes por segundo | A peça cai mesmo sem ninguém apertar nada |
| E/S assíncrona em todo lugar | Tudo é **síncrono** dentro de um quadro | Um quadro precisa terminar em cerca de 16 ms |
| Repositórios, ORMs | Um arquivo JSON por objeto (`JsonFileStore<T>`) | Dados pequenos e locais |
| Serviços chamam uns aos outros | O duelo **publica eventos**; os outros reagem | Adicionar um som nunca toca nas regras |
| Contêiner de injeção de dependência | Uma **raiz de composição** escrita à mão | Poucos serviços; ligação explícita é mais fácil de seguir |
| IDs e horários aleatórios | **Aleatoriedade com semente** | A mesma semente dá as mesmas peças, nos testes também |

## Padrões, e onde encontrá-los

| Padrão | Onde | Em uma frase |
|---|---|---|
| Máquina de estados | `DuelPhase`, `Scenes/SceneManager.cs` | Um estado por vez; transições explícitas |
| Observer / barramento de eventos | `Core/Events/` | Quem publica não conhece quem ouve |
| Strategy | `IDuelController`: teclado, mouse, controle, toque, bot | Mesma interface, jogadores intercambiáveis |
| Command | `DuelCommand` | O controlador diz o que quer; as regras decidem |
| Valores imutáveis | `FallingPiece`, `DuelRules`, `BotProfile` | "Tente e fique com o antigo" dispensa desfazer |
| Design orientado a dados | `PieceCatalog`, `OpponentCatalog` | Variantes novas são dados novos, não caminhos novos no código |
| Visão somente leitura | `IDuelView` | O controlador olha, mas não muda nada, e as peças escondidas nem estão ali |

## Regras de qualidade garantidas pelo build

Ficam em `Directory.Build.props` e `SharedStackDuel.csproj`: avisos são erros, sem usings
implícitos, tipos de referência anuláveis, e um membro público sem `/// <summary>` quebra o build
(`CS1591`).

Próximo: [2. O duelo](../02-the-duel/README.pt-BR.md)
