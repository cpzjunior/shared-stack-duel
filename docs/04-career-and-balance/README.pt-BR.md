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
| 1 | Pip, o aprendiz | Tabuleiro 10 x 11, peças de 2 e 3 blocos, lento | A vez e a pilha compartilhada |
| 2 | Marla, a pedreira | Tabuleiro 12 x 14, peças de 3 e 4 blocos | O duelo de verdade |
| 3 | Dusty, o sucateiro | Quatro fileiras de entulho no começo | Cavar ou construir por cima |
| 4 | Vera, a arquiteta | Nove colunas, sem guia de queda | Ler o tabuleiro |
| 5 | Bruno, o trator | Começa rápido e acelera 13% por rodada | Decidir depressa |
| 6 | Nyx, a guarda noturna | Cinco fileiras de entulho, peças escondidas | Jogar sem plano |
| 7 | Otto, o inventor | Três formas de cinco blocos | Conviver com pilhas feias |
| 8 | Keystone, a campeã | O chão sobe a cada três rodadas | Tudo junto, contra alguém que joga contra você |

No código, um rival é uma entrada em `OpponentCatalog`:

```csharp
new(
    OpponentId.Dusty,
    new DuelRules { StartSecondsPerRow = 0.75f, SpeedUpPerRound = 0.92f, StartingRubbleRows = 4 },
    new BotProfile(1f, 0.28f, 8f, 0.14f, 0.1f, false),
    LinesForStar: 3,
    RoundsForStar: 18),
```

O chão que sobe nunca decide um duelo: ele fica parado quando a linha do topo está ocupada. Só
uma peça posicionada por um jogador pode encerrar.

## Estrelas

| Estrela | Como | Por quê |
|---|---|---|
| Sobrevivente | Vencer | Abre o próximo rival |
| Construtor | Vencer e eliminar algumas linhas | Pede que você ajude a pilha, o que também ajuda o rival |
| Rápido | Vencer até certa rodada | Pede que você seja malvado |

As duas últimas puxam para lados opostos, então pode levar dois duelos para ter ambas. Por isso
as estrelas se somam: `CareerProgress` lembra de cada uma.

## Equilíbrio por simulação

`BalanceSimulator` joga duelos entre um bot que representa o humano e o rival. São 300 duelos por
célula, alternando quem começa. Parcela de duelos **vencidos pelo jogador**:

| Rival | Jogador fraco | Jogador médio | Jogador forte | Rodadas* | Tempo* |
|---|---|---|---|---|---|
| Pip | 86% | 96% | 98% | 23 | 2:01 |
| Marla | 62% | 91% | 99% | 18 | 1:24 |
| Dusty | 60% | 84% | 98% | 18 | 1:11 |
| Vera | 45% | 59% | 90% | 18 | 0:52 |
| Bruno | 48% | 47% | 74% | 15 | 0:43 |
| Nyx | 40% | 50% | 57% | 24 | 1:08 |
| Otto | 19% | 29% | 60% | 18 | 0:43 |
| Keystone | 7% | 27% | 50% | 15 | 0:35 |

\* Média com o jogador médio.

Como ler:

- Um jogador fraco vence quase nove em cada dez duelos contra Pip e quase nenhum contra Keystone,
  caindo na maior parte do caminho.
- Mesmo um bot forte só vence cerca de metade dos duelos contra a campeã: ela é difícil, não
  injusta.
- **Quem começa não importa:** quem começou venceu entre 44% e 53% dos duelos, o que é acaso com
  essa quantidade. Nas partidas longas o começo se alterna mesmo assim, para também *parecer*
  justo.
- **Todo duelo terminou.** Os tempos de queda e de pouso encolhem até ninguém mais acompanhar.
- Nyx é quem menos separa os jogadores. Com as peças escondidas, ninguém consegue planejar um
  problema para o rival, então o duelo é de nervos.

Bots não são pessoas. A tabela mostra a *forma* da curva e encontra desastres; saber se um rival é
divertido exige jogar.

### O que os números ensinaram

**Em uma pilha compartilhada, construir bem não basta.** Nas primeiras simulações, toda disputa
ficava perto de 50%, qualquer que fosse a habilidade. Um rival descuidado estraga a pilha para os
dois, e o cuidadoso herda a bagunça. A habilidade só aparecia nas últimas vezes, e ali as peças
não tinham tempo de se mover. Subir o ponto de partida para quatro linhas acima do topo resolveu
([capítulo 2](../02-the-duel/README.pt-BR.md#quatro-linhas-livres-acima-do-topo)).

**Mãos e cabeça pesam mais ou menos o mesmo.** Contra Marla, o jogador médio vence 91%. Mudando
uma coisa nela por vez (300 duelos cada):

| Mudança em Marla | O jogador médio vence |
|---|---|
| Nenhuma | 91% |
| Sem erros (`Sloppiness` e `SlipChance` em 0) | 69% |
| O dobro de erros | 95% |
| Metade do tempo de reação e de passo | 77% |
| 50% a mais de tempo de reação e de passo | 95% |

Piorar um rival fácil muda pouco. Melhorá-lo é o que move os números.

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

O jogo usa a última, com mãos um pouco mais lentas para Marla. Para encurtar um duelo, aproxime o
fim antes de acelerar o caminho.

## Modo de debug

Nos builds de Debug, **F9** vence e **F10** perde na hora, pelos eventos normais, então estrelas
e desbloqueios funcionam como sempre. Os builds de Release não têm essas teclas.

Anterior: [3. Receitas](../03-how-to/README.pt-BR.md) · Próximo: [5. Áudio](../05-audio/README.pt-BR.md)
