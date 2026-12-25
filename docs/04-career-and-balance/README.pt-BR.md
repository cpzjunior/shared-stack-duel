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

## Uma ideia nova por rival

| # | Rival | O que muda | O que ensina |
|---|---|---|---|
| 1 | Pip, o aprendiz | Tabuleiro 8 x 9, peças de 2 e 3 blocos | A vez e a pilha compartilhada |
| 2 | Marla, a pedreira | Tabuleiro 12 x 12, peças de 3 e 4 blocos | O duelo de verdade |
| 3 | Dusty, o sucateiro | Três fileiras de entulho no começo | Cavar ou construir por cima |
| 4 | Vera, a arquiteta | Nove colunas, sem guia de queda | Ler o tabuleiro |
| 5 | Bruno, o trator | Começa rápido e acelera 16% por rodada | Decidir depressa |
| 6 | Nyx, a guarda noturna | Quatro fileiras de entulho, peças escondidas | Jogar sem plano |
| 7 | Otto, o inventor | Três formas de cinco blocos | Conviver com pilhas feias |
| 8 | Keystone, a campeã | O chão sobe a cada três rodadas | Tudo junto, contra alguém que joga contra você |

No código, um rival é uma entrada em `OpponentCatalog`:

```csharp
new(
    OpponentId.Dusty,
    new DuelRules { StartSecondsPerRow = 0.49f, SpeedUpPerRound = 0.9f, StartingRubbleRows = 3 },
    new BotProfile(1.3f, 0.38f, 8f, 0.14f, 0.1f, FinishStyle.Hurry),
    LinesForStar: 2,
    RoundsForStar: 13),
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

| Rival | Jogador fraco | Jogador médio | Jogador forte | Rodadas* | Tempo* | Tempo, esperando** |
|---|---|---|---|---|---|---|
| Pip | 76% | 96% | 99% | 12 | 0:52 | 1:25 |
| Marla | 65% | 88% | 99% | 12 | 0:53 | 1:26 |
| Dusty | 52% | 88% | 97% | 12 | 0:50 | 1:15 |
| Vera | 55% | 64% | 92% | 12 | 0:35 | 0:59 |
| Bruno | 52% | 49% | 75% | 11 | 0:29 | 0:41 |
| Nyx | 43% | 52% | 61% | 16 | 0:43 | 1:00 |
| Otto | 33% | 35% | 84% | 13 | 0:31 | 0:54 |
| Keystone | 15% | 23% | 60% | 11 | 0:25 | 0:44 |

\* Média com o jogador médio, que solta toda peça.
\** Média com um jogador fraco que nunca solta a peça (`BotProfile.Patient`).

Como ler:

- Um jogador fraco vence 76% dos duelos contra Pip e 15% contra Keystone.
- Um jogador forte vence 60% contra a campeã: ela é difícil, não injusta.
- **Quem começa não importa:** quem começou venceu entre 44% e 54% dos duelos, perto de cara ou
  coroa. Nas partidas longas o começo se alterna mesmo assim, para também *parecer* justo.
- **Todo duelo terminou.** Os tempos de queda e de pouso encolhem até ninguém mais acompanhar.
- Alguns vencedores passaram do topo eles mesmos, com vantagem maior que o bônus: 21% dos duelos
  do jogador médio contra Pip, e de 0% a 8% contra os outros.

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
| Nenhuma | 88% |
| Sem erros (`Sloppiness` e `SlipChance` em 0) | 88% |
| O dobro de erros | 90% |
| Metade do tempo de reação e de passo | 79% |
| 50% a mais de tempo de reação e de passo | 94% |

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

## Modo de debug

Nos builds de Debug, **F9** vence e **F10** perde na hora, pelos eventos normais, então estrelas
e desbloqueios funcionam como sempre. Os builds de Release não têm essas teclas.

Anterior: [3. Receitas](../03-how-to/README.pt-BR.md) · Próximo: [5. Áudio](../05-audio/README.pt-BR.md)
