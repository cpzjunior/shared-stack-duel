| 🇺🇸 [en](README.md) | 🇧🇷 [pt-BR](README.pt-BR.md) | 🤖 [ai](README.ai.md) |
|---|---|---|

# Shared Stack Duel: One Board, Two Rivals

Dois rivais, um tabuleiro. Você posiciona uma peça, o rival posiciona a próxima, e tudo cai um
pouco mais rápido a cada rodada. O duelo acaba quando uma peça pousa acima
do topo: quem sobrevive ganha 300 pontos, e vence a maior pontuação. Um duelo de blocos
por turnos feito com MonoGame (C#/.NET), contra outra pessoa ou contra o computador.

Este é um **jogo didático**, feito com a skill
[create-didactic-monogame](https://github.com/cpzjunior/skills/tree/main/game-development/create-didactic-monogame):
o código é todo documentado, e a [documentação](#aprenda-com-o-código) explica como e por que
ele foi feito assim.

## Recursos

- **Uma pilha só:** você vive na bagunça que o rival deixa, e ele na sua. A única arma é o lugar
  onde você põe a peça.
- **Mais rápido a cada rodada:** uma rodada é uma peça para cada rival.
- **As suas próximas peças são só suas:** ninguém vê o que o outro rival vai receber, nem o
  computador.
- **Dois jogadores em um teclado:** direto do menu principal.
- **Carreira com oito rivais:** cada um joga de um jeito e muda uma regra: entulho, tabuleiro
  estreito, sem guia de queda, peças escondidas, formas de cinco blocos, chão que sobe.
- **Três estrelas por rival:** vencer, eliminar linhas, vencer cedo.
- **Duelo rápido:** contra uma pessoa no mesmo computador ou três níveis de computador, com
  velocidade, tabuleiro, peças, tamanho da partida (um duelo, melhor de 3 ou de 5) e chão que
  sobe à sua escolha.
- **Opções:** 5 idiomas (English, Português, Español, Italiano, Deutsch); volume geral, da música
  e dos efeitos; teclado, mouse ou controle para cada jogador; tela cheia; 4 temas de cores;
  chave para os efeitos de movimento.
- **Os blocos têm marcas, não só cores**, então o jogo não depende de distinguir duas cores.
- **Sem arquivos de arte ou som, só as fontes:** a arte é feita de formas simples, e os efeitos e
  a música do menu são sintetizados no código.

## Telas

<table>
<tr>
<td align="center"><img src="docs/media/images/main-menu.png" alt="Menu principal"><br><sub>Menu principal</sub></td>
<td align="center"><img src="docs/media/images/career.png" alt="Carreira"><br><sub>Carreira</sub></td>
<td align="center"><img src="docs/media/images/rival.png" alt="A campeã, antes do duelo"><br><sub>A campeã, antes do duelo</sub></td>
</tr>
<tr>
<td align="center"><img src="docs/media/images/duel.png" alt="Um duelo na rodada 6"><br><sub>Um duelo na rodada 6</sub></td>
<td align="center"><img src="docs/media/images/quick-duel.png" alt="Duelo rápido"><br><sub>Duelo rápido</sub></td>
<td align="center"><img src="docs/media/images/two-players.png" alt="Duas pessoas em um teclado"><br><sub>Duas pessoas em um teclado</sub></td>
</tr>
</table>

## Vídeos

Clique em uma imagem para abrir o vídeo. Eles não têm som.

<table>
<tr>
<td align="center"><a href="docs/media/videos/video-20261224-235429.mp4"><img src="docs/media/images/video-pip.png" alt="Vídeo: um duelo contra Pip"></a><br><sub>▶ Um duelo contra Pip (1:24)</sub></td>
<td align="center"><a href="docs/media/videos/video-20261224-235559.mp4"><img src="docs/media/images/video-marla.png" alt="Vídeo: um duelo contra Marla"></a><br><sub>▶ Um duelo contra Marla (1:19)</sub></td>
<td align="center"><a href="docs/media/videos/video-20261224-235724.mp4"><img src="docs/media/images/video-dusty.png" alt="Vídeo: um duelo contra Dusty"></a><br><sub>▶ Um duelo contra Dusty (1:06)</sub></td>
</tr>
</table>

## Requisitos

O jogo de desktop só precisa do [.NET 10 SDK](https://dotnet.microsoft.com/download). As outras
versões são opcionais:

| Versão | Projeto | MonoGame | O que instalar além do .NET |
|---|---|---|---|
| Desktop (Windows, Linux, macOS) | `src/SharedStackDuel` | DesktopGL 3.8.6.1 | Nada |
| Navegador | `src/SharedStackDuel.Web` | WebGL2 3.8.7-preview.1 (uma prévia) | Workload `wasm-tools` |
| Android 9 ou mais novo | `src/SharedStackDuel.Android` | Android 3.8.6.1 | Workload `android`, Android SDK e um JDK |

Os comandos estão em [Gerar as versões de navegador e Android](docs/03-how-to/README.pt-BR.md#gerar-as-versões-de-navegador-e-android).

## Como rodar

```bash
dotnet run --project src/SharedStackDuel
dotnet test
```

O primeiro build restaura as ferramentas de conteúdo do MonoGame (`.config/dotnet-tools.json`) e
gera as fontes.

## Como jogar

| | Teclado, jogador 1 | Teclado, jogador 2 | Mouse | Controle | Toque |
|---|---|---|---|---|---|
| Mover | A, D | Esquerda, Direita | Mover o mouse | Direcional ou analógico esquerdo | Arraste em qualquer lugar |
| Girar | W (Q: ao contrário) | Cima (Ctrl direito: ao contrário) | Botão direito ou roda | A (B: ao contrário) | Toque (metade esquerda da tela: ao contrário) |
| Cair mais rápido | S | Baixo | Segurar o botão do meio | Baixo | Puxe para baixo e segure |
| Soltar e encerrar a vez | Espaço | Enter | Botão esquerdo | X ou direcional para cima | Deslize rápido para baixo |

Quando só uma pessoa usa o teclado, as duas metades funcionam. Como as vezes se alternam, duas
pessoas também podem dividir um mouse, um controle ou um celular. Entre duas pessoas, que dividem a tela, as
próximas peças só aparecem na vez do dono.

| | Tecla |
|---|---|
| Pausa | Esc, P ou Start; botão acima do tabuleiro em telas de toque |
| Menus | Setas, Enter, Esc; mouse; direcional, A, B |
| Tela cheia | F11 ou Alt+Enter |
| Captura de tela | F2 |
| Gravar vídeo (precisa do ffmpeg) | F3 |

Complete uma linha para eliminá-la: linhas dão pontos e espaço. Quando uma peça pousa acima da
linha tracejada, o duelo acaba, o outro rival ganha **300 pontos** e vence a maior pontuação (no
empate, vence quem sobreviveu). Uma vantagem grande paga o estouro; uma pequena, não. Antes de
limpar, lembre quem joga em seguida.

Nos builds de Debug, **F9** vence e **F10** perde na hora, útil para explorar a carreira. Para
recomeçar, use **Apagar progresso da carreira** na tela da carreira.

## Aprenda com o código

| Capítulo | O que você vai aprender |
|---|---|
| [1. Arquitetura](docs/01-architecture/README.pt-BR.md) | Camadas, a regra "o Core não conhece o MonoGame", padrões |
| [2. O duelo](docs/02-the-duel/README.pt-BR.md) | Loop do jogo, turnos, gravidade, girar perto da parede, tempo de pouso, o jogador do computador |
| [3. Receitas](docs/03-how-to/README.pt-BR.md) | Adicionar tela, texto, idioma, opção, forma, rival, som; capturar; publicar |
| [4. Carreira e equilíbrio](docs/04-career-and-balance/README.pt-BR.md) | Etapas como dados, estrelas e ajuste por simulação |
| [5. Áudio](docs/05-audio/README.pt-BR.md) | Como sons e música são sintetizados sem arquivos |

Regras garantidas pelo build: avisos são erros, sem usings implícitos, tipos de referência
anuláveis e **documentação XML obrigatória** em todo membro público.

## Publicação

`scripts/publish.ps1` roda os testes e gera um pacote autocontido por sistema em
`artifacts/release/<versão>/` ([detalhes](docs/03-how-to/README.pt-BR.md#publicar-uma-versão)).

## Contribuições e licença

Contribuições são bem-vindas: veja [CONTRIBUTING](CONTRIBUTING.pt-BR.md). O código está sob a
[Licença MIT](LICENSE).

## Créditos

Conceito original: [Shared Stack Duel: One Board, Two Rivals](https://github.com/cpzjunior/project-ideas/tree/main/game-concepts/beginner/shared-stack-duel-one-board-two-rivals),
do repositório [project-ideas](https://github.com/cpzjunior/project-ideas).

Fontes: [Archivo Black](https://github.com/Omnibus-Type/ArchivoBlack) e Anonymous Pro (Mark
Simonson), ambas sob a SIL Open Font License (veja `src/SharedStackDuel/Content/Fonts`).
Música e efeitos sonoros: originais, gerados pelo código do jogo.
