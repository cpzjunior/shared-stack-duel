| 🇺🇸 [en](README.md) | 🇧🇷 [pt-BR](README.pt-BR.md) | 🤖 [ai](README.ai.md) |
|---|---|---|

# 4. Carreira e equilíbrio

Oito rivais, cada um uma entrada de dados, ajustados com números em vez de palpites.

<table>
<tr>
<td align="center"><img src="../media/images/career.png" alt="Carreira"><br><sub>Carreira</sub></td>
<td align="center"><img src="../media/images/rival.png" alt="A campeã, antes do duelo"><br><sub>A campeã, antes do duelo</sub></td>
</tr>
</table>

Os três primeiros rivais em vídeo (clique em uma imagem para abrir):

<table>
<tr>
<td align="center"><a href="../media/videos/video-20261224-235429.mp4"><img src="../media/images/video-pip.png" alt="Vídeo: um duelo contra Pip"></a><br><sub>▶ Um duelo contra Pip (1:24)</sub></td>
<td align="center"><a href="../media/videos/video-20261224-235559.mp4"><img src="../media/images/video-marla.png" alt="Vídeo: um duelo contra Marla"></a><br><sub>▶ Um duelo contra Marla (1:19)</sub></td>
<td align="center"><a href="../media/videos/video-20261224-235724.mp4"><img src="../media/images/video-dusty.png" alt="Vídeo: um duelo contra Dusty"></a><br><sub>▶ Um duelo contra Dusty (1:06)</sub></td>
</tr>
</table>

## Uma ideia nova por rival

| # | Rival | O que muda | O que ensina |
|---|---|---|---|
| 1 | Pip, o aprendiz | Tabuleiro 8 x 7, peças de 2 e 3 blocos | A vez e a pilha compartilhada |
| 2 | Marla, a pedreira | Tabuleiro 12 x 10, peças de 3 e 4 blocos | O duelo de verdade |
| 3 | Dusty, o sucateiro | Duas fileiras de entulho no começo | Cavar ou construir por cima |
| 4 | Vera, a arquiteta | Nove colunas, sem guia de queda | Ler o tabuleiro |
| 5 | Bruno, o trator | Começa rápido e acelera 19% por rodada | Decidir depressa |
| 6 | Nyx, a guarda noturna | Três fileiras de entulho, peças escondidas | Jogar sem plano |
| 7 | Otto, o inventor | Três formas de cinco blocos | Conviver com pilhas feias |
| 8 | Keystone, a campeã | O chão sobe a cada três rodadas | Tudo junto, contra alguém que joga contra você |

No código, um rival é uma entrada em `OpponentCatalog`:

```csharp
new(
    OpponentId.Dusty,
    new DuelRules { StartSecondsPerRow = 0.49f, SpeedUpPerRound = 0.88f, StartingRubbleRows = 2 },
    new BotProfile(1.3f, 0.38f, 8f, 0.14f, 0.1f, FinishStyle.Hurry),
    LinesForStar: 2,
    RoundsForStar: 15),
```

O chão que sobe nunca decide um duelo: ele fica parado quando a linha do topo está ocupada. Só
uma peça posicionada por um jogador pode encerrar.

## Estrelas

| Estrela | Como | Por quê |
|---|---|---|
| Vencedor | Vencer | Abre o próximo rival |
| Construtor | Vencer e eliminar algumas linhas | Pede que você ajude a pilha, o que também ajuda o rival |
| Rápido | Vencer até certa rodada | Pede que você seja malvado |

As duas últimas puxam para lados opostos, então pode levar dois duelos para ter ambas. Por isso
as estrelas se somam: `CareerProgress` lembra de cada uma.

## Equilíbrio por simulação

`BalanceSimulator` joga duelos entre um bot que representa o humano e o rival. São 300 duelos por
célula, alternando quem começa. Parcela de duelos **vencidos pelo jogador**:

| Rival | Jogador fraco | Jogador médio | Jogador forte | Só no meio*** | Rodadas* | Tempo* | Tempo, esperando** |
|---|---|---|---|---|---|---|---|
| Pip | 75% | 83% | 89% | 77% | 11 | 0:47 | 1:25 |
| Marla | 72% | 83% | 89% | 83% | 14 | 0:54 | 1:30 |
| Dusty | 56% | 71% | 77% | 66% | 15 | 0:53 | 1:25 |
| Vera | 39% | 63% | 69% | 57% | 14 | 0:34 | 1:01 |
| Bruno | 36% | 60% | 70% | 63% | 15 | 0:38 | 0:57 |
| Nyx | 38% | 59% | 80% | 51% | 19 | 0:44 | 1:12 |
| Otto | 29% | 47% | 52% | 50% | 14 | 0:29 | 0:56 |
| Keystone | 23% | 42% | 52% | 43% | 12 | 0:22 | 0:46 |

\* Média com o jogador médio, que solta toda peça.
\** Média com um jogador fraco que nunca solta a peça (`BotProfile.Patient`).
\*** O jogador médio, soltando tudo no meio (`MiddlePlayer`).

Como ler:

- Um jogador fraco vence 75% dos duelos contra Pip e 23% contra Keystone.
- Um jogador forte vence 52% contra a campeã: ela é difícil, não injusta.
- **Quem começa não importa:** quem começou venceu entre 43% e 53% dos duelos, perto de cara ou
  coroa. Nas partidas longas o começo se alterna mesmo assim, para também *parecer* justo.
- **Todo duelo terminou.** Os tempos de queda e de pouso encolhem até ninguém mais acompanhar.
- Alguns vencedores passaram do topo eles mesmos, com vantagem maior que o bônus: de 5% a
  32% dos duelos do jogador médio, conforme o rival.

Bots não são pessoas. A tabela mostra a *forma* da curva e encontra desastres; saber se um rival é
divertido exige jogar.

### O que os números ensinaram

**Em uma pilha compartilhada, construir bem não basta.** Nas primeiras simulações, toda disputa
ficava perto de 50%, qualquer que fosse a habilidade. Um rival descuidado estraga a pilha para os
dois, e o cuidadoso herda a bagunça. A habilidade só aparecia nas últimas vezes, e ali as peças
não tinham tempo de se mover. Subir o ponto de partida para quatro linhas acima do topo resolveu
([capítulo 2](../02-the-duel/README.pt-BR.md#quatro-linhas-livres-acima-do-topo)).

**As mãos pesam mais que a cabeça.** Mudando uma coisa em Marla por vez (300 duelos cada):

| Mudança em Marla | O jogador médio vence |
|---|---|
| Nenhuma | 83% |
| Sem erros (`Sloppiness` e `SlipChance` em 0) | 81% |
| O dobro de erros | 85% |
| Metade do tempo de reação e de passo | 75% |
| 50% a mais de tempo de reação e de passo | 95% |

**Só velocidade transforma o fim em sorte.** A primeira versão do jogo demorava demais. Dobrar o
ganho de velocidade por rodada era a resposta óbvia, e encurtou os duelos, mas as peças ficavam
impossíveis de controlar antes de a pilha subir, e a habilidade pesava menos. Um tabuleiro mais
baixo com o mesmo ganho termina ainda antes e mantém a habilidade no comando. Marla contra o
jogador fraco, 200 duelos cada:

| Versão | Tempo | O jogador fraco vence |
|---|---|---|
| Primeira: 4% por rodada, 18 linhas | 2:43 | 70% |
| Ganho dobrado (8%), 18 linhas | 1:59 | 45% |
| Ganho dobrado (8%), 14 linhas | 1:37 | 58% |

Para encurtar um duelo, aproxime o fim antes de acelerar o caminho.

**Meça o jogador que você tem, não o que imagina.** Essa versão ainda pareceu interminável para a
primeira pessoa que jogou. Os bots sempre soltavam as peças, e as pessoas muitas vezes as deixam
cair. Um bot que espera (`BotProfile.Patient`) mostrou a verdade: o primeiro duelo levava quase
quatro minutos, não dois e meio. A resposta foi um *começo* mais rápido, porque as primeiras rodadas
são as mais longas, e tabuleiros ainda mais baixos. `BalanceTests` agora mede o primeiro duelo com o
bot que espera.

**Um truque que sempre vence é um defeito nas regras.** Um jogador descobriu que soltar toda peça no
meio vencia os bots sempre. O simulador nunca tinha tentado isso, porque seus bots jogam *bem*, não
com *esperteza*. `MiddlePlayer` copia o truque e confirmou o relato: o jogador médio ia de 55% para
85% contra Vera e de 48% para 86% contra Bruno. A correção está no
[capítulo 2](../02-the-duel/README.pt-BR.md#uma-torre-não-é-uma-arma). Agora o truque vale
quase o mesmo que jogar, ou menos: no máximo 3 pontos a mais, dentro do ruído de 300 duelos.
`BalanceTests` falha se ele voltar a compensar.

## Modo de debug

Nos builds de Debug, **F9** vence e **F10** perde na hora, pelos eventos normais, então estrelas
e desbloqueios funcionam como sempre. Os builds de Release não têm essas teclas.

Anterior: [3. Receitas](../03-how-to/README.pt-BR.md) · Próximo: [5. Áudio](../05-audio/README.pt-BR.md)
