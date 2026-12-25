| 🇺🇸 [en](README.md) | 🇧🇷 [pt-BR](README.pt-BR.md) | 🤖 [ai](README.ai.md) |
|---|---|---|

# 2. O duelo

Como funciona uma vez, do relógio ao jogador do computador. As regras estão em `Core/Duel.cs` e
`Core/Board.cs`; leia-os ao lado deste capítulo.

<table>
<tr>
<td align="center"><img src="../media/images/duel.png" alt="Um duelo na rodada 6"><br><sub>Um duelo na rodada 6: blocos azuis são seus, laranjas do rival, cinzas são entulho</sub></td>
</tr>
</table>

## O loop

O MonoGame chama `Update` 60 vezes por segundo. Cada chamada entrega ao duelo o tempo que passou
(limitado a 0,05 s, para que arrastar a janela não faça a peça saltar) e um comando:

```csharp
_duel.Update(dt, _controllers[(int)_duel.Turn].GetCommand(_duel, dt));
```

Essa linha é o coração do jogo: **só o controlador de quem está na vez é consultado**. Alternar
as vezes dispensa travas e um "é a minha vez?" em cada controlador.

## As fases de uma vez

```mermaid
stateDiagram-v2
    [*] --> Countdown
    Countdown --> Handoff: 3 s
    Handoff --> Falling: 0,35 s
    Falling --> Handoff: pousou
    Falling --> Clearing: completou linhas
    Clearing --> Handoff: 0,35 s
    Falling --> Over: pousou acima do topo
```

O `Handoff` (passagem) mostra a peça nova sem aceitar comandos. Sem ele, quem apertasse "soltar"
duas vezes na pressa jogaria também a primeira peça da vez seguinte.

## Gravidade por tempo, não por quadro

O duelo acumula tempo e desce uma linha sempre que há o suficiente:

```csharp
while (_fallTime >= secondsPerRow) { /* uma linha para baixo */ }
```

É um laço porque, na velocidade máxima, a peça desce uma linha a cada 0,03 s, quase duas em
alguns quadros, e cada uma precisa da própria checagem de colisão.

O tempo por linha encolhe a cada rodada: `início x fator^(rodada - 1)`, com um limite. Com as
regras padrão (0,45 s, 0,84):

| Rodada | Segundos por linha | Velocidade na tela |
|---|---|---|
| 1 | 0,45 | x1,0 |
| 5 | 0,22 | x2,0 |
| 10 | 0,09 | x4,8 |
| 15 | 0,04 | x11,5 |

A multiplicação parece uniforme: cada rodada é 16% mais curta que a anterior. Uma subtração seria
invisível no começo e brutal no fim.

## Quatro linhas livres acima do topo

As peças aparecem quatro linhas **acima** do tabuleiro. Na primeira versão elas surgiam bem na
borda, e as simulações mostraram algo estranho: um bot fraco vencia 55% contra o rival mais fácil
e 32% contra a campeã, perto de cara ou coroa. O motivo estava nas últimas vezes. Quando uma
torre no meio chegava ao topo, a peça nova pousava nela na hora, e ninguém, bom ou ruim, tinha
tempo de reagir. Perdia quem estivesse na vez.

Com quatro linhas livres, há tempo de contornar a torre. O mesmo bot fraco foi para 88% e 5%: a
habilidade voltou a decidir. O teste
`There_is_time_to_steer_around_a_tower_that_reaches_the_top` protege isso.

Isso também resume o fim em uma frase: *o duelo acaba quando uma peça pousa com qualquer bloco acima
do topo*. Não há uma regra separada para "a peça nova não cabe".

## Uma torre não é uma arma

As linhas livres não bastaram. Elas passavam mais rápido a cada rodada, então quem soltava tudo no
meio, por onde as peças entram, erguia uma torre que rivais mais lentos não conseguiam contornar.
Assim, um jogador médio vencia de 85% a 100% dos duelos contra os cinco primeiros rivais. Duas
mudanças acabaram com o truque:

- **No perigo, o ar é lento.** Com a pilha perto do topo (`DangerRows`), as peças atravessam as linhas
  acima da borda a 0,6 s cada, em qualquer rodada (`DangerAirSecondsPerRow`). Isso ajuda os dois
  rivais, e soltar a peça continua imediato.
- **No perigo, os bots ficam atentos.** Reagem e se movem em metade do tempo (`BotProfile.DangerPace`),
  como uma pessoa quando a pilha assusta.

Por que só no perigo? O ar lento em toda vez também funcionava, mas deixava os duelos bem mais longos
para quem espera a peça cair.

## Quem vence

Na primeira versão, quem passava do topo perdia, qualquer que fosse o placar. Alguém bem na frente
podia perder tudo com uma peça, e os pontos não valiam nada. Agora `Duel.End` faz duas coisas:

1. Quem **sobrevive** ganha o `SurvivorBonus`: 300 pontos, mais do que eliminar duas linhas de uma
   vez.
2. Vence a **maior pontuação**. No empate, vence quem sobreviveu.

Sobreviver ainda decide a maioria dos duelos, mas eliminar linhas virou um investimento: com mais de
300 pontos de vantagem, você pode se dar ao luxo de cair. Isso também permite cair *de propósito*. É
um jeito legítimo de fechar um duelo ganho, e o bônus é o ajuste: um valor maior torna isso mais
raro.

## Girar perto da parede

Uma barra em pé encostada na parede não cabe quando gira. Recusar pareceria uma tecla quebrada,
então o duelo tenta pequenos empurrões, em ordem: no lugar, uma coluna à esquerda, uma à direita,
duas à esquerda, duas à direita, uma linha acima. O primeiro que couber vale.

`FallingPiece` é imutável, então tentar é de graça: monte a peça girada, pergunte a `Board.Fits`,
fique com ela ou esqueça.

As quatro orientações são calculadas, não digitadas. Um quarto de volta leva (x, y) para
(altura - 1 - y, x). As formas são escritas como texto em `PieceCatalog`:

```csharp
new PieceShape(PieceKind.Peg, ".#.", "###"),
```

## Tempo de pouso

Uma peça que toca a pilha ainda desliza por um instante (0,5 s no começo). Movê-la reinicia esse
tempo, mas só seis vezes: sem limite, alguém poderia balançar a peça para sempre e esperar o
rival dormir. O tempo de pouso também encolhe, na metade do ritmo da queda.

## Os mesmos limites para todos

`Duel.MoveInterval` permite uma coluna a cada 0,045 s, para tecla, mouse, controle ou computador.
A espera antes de uma tecla segurada repetir (0,17 s) não é uma regra, é um conforto de teclas e
analógicos, então mora em `AutoRepeat`, na camada de entrada.

## Um saco, não dados

`PieceBag` embaralha uma de cada forma, entrega todas e embaralha de novo. Com dados, a mesma
forma ruim poderia vir quatro vezes seguidas. Os dois rivais tiram do mesmo saco, então ninguém
pode culpar o saco.

## O jogador do computador

`DuelBot` joga em quatro passos:

1. **Imaginar.** Solta a peça em cada coluna e orientação em uma cópia do tabuleiro: até cerca de
   45 pilhas por vez.
2. **Dar nota.** `StackEvaluator` avalia cada pilha com cinco medidas, todas ruins: altura total,
   buracos, irregularidade, coluna mais alta e altura das colunas do meio, por onde as peças
   entram.
3. **Pensar no rival.** Para as oito melhores posições, testa toda forma que o rival pode receber e
   tira a média das melhores respostas. Subtrai essa média, multiplicada por `Malice`. Com 0, só
   constrói; com 0,7, deixa um problema para você com gosto.
4. **Agir.** Espera o tempo de reação e aperta um "botão" por vez.

Ele nunca trapaceia. As próximas peças ficam escondidas do outro rival, e o `IDuelView`, única coisa
que um controlador recebe, nem as contém. A gravidade também age enquanto ele se move. `CanReach` o
faz percorrer o próprio trajeto antes, para evitar posições a que não daria tempo de chegar.

Um adversário que nunca erra não tem graça, então `BotProfile` tem dois tipos de erro humano:

- `Sloppiness` acrescenta ruído às notas: ele *avalia mal*.
- `SlipChance` termina uma coluna ao lado: ele *erra o alvo*. A chance cresce com a raiz quadrada
  da velocidade, como acontece com as pessoas.

Posições que perdem o duelo não recebem ruído: até um jogador desatento vê essa chegando.

O bot também conhece o placar. Linhas valem um pouco nas notas dele, e, com uma vantagem maior que
o bônus de sobrevivente, passar do topo vira a melhor jogada. Você pode fazer o mesmo.

Anterior: [1. Arquitetura](../01-architecture/README.pt-BR.md) · Próximo: [3. Receitas](../03-how-to/README.pt-BR.md)
