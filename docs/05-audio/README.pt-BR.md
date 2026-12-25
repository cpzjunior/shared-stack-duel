| 🇺🇸 [en](README.md) | 🇧🇷 [pt-BR](README.pt-BR.md) | 🤖 [ai](README.ai.md) |
|---|---|---|

# 5. Áudio: sons e música sem arquivos de áudio

O jogo não traz arquivos `.wav` nem `.mp3`. Todo som é **sintetizado no código** quando o jogo
abre e entregue ao MonoGame como um `SoundEffect`.

## Como se faz um som

Som é uma lista de números (*amostras*), dezenas de milhares por segundo, que descreve como o
alto-falante se move. `ToneGenerator` escreve esses números:

1. **Oscilador:** uma onda que se repete. A *quadrada* soa zumbida; a *triangular* soa suave.
2. **Deslize de altura:** a frequência vai de um valor inicial a um final. Subir soa alegre,
   descer soa como perda ou peso.
3. **Envelope:** uma subida de 4 ms evita estalos; o fade linear dá o "blip".
4. **PCM de 16 bits:** cada amostra vira um número entre -32768 e 32767.

Exemplo: `ToneGenerator.Generate(210f, 60f, 0.16f, Waveform.Triangle, 0.7f)` dura 160 ms, então
tem `44100 x 0,16 = 7056` amostras, e a altura cai quase duas oitavas: um tijolo batendo na
parede.

## Os sons do duelo

| Som | Receita | Sensação |
|---|---|---|
| `Move` | Triangular, 300 Hz, 25 ms | Um tique; toca muitas vezes, então é curto e baixo |
| `Turn` | Triangular, 420 → 560 Hz, 50 ms | Um pequeno clique para cima |
| `Land` | Triangular, 170 → 110 Hz, 90 ms | Um baque suave |
| `Drop` | Triangular, 210 → 60 Hz, 160 ms | Um baque pesado: foi de propósito |
| `Clear` | Triangular, 440 → 880 Hz, 280 ms | Alívio; mais agudo com mais linhas de uma vez |
| `Rumble` | Quadrada, 70 → 95 Hz, 400 ms | O chão sobe |
| `Danger` | Triangular, 620 → 470 Hz, 300 ms | A pilha está perto do topo; toca uma vez, não o tempo todo |
| `Countdown`, `Go` | Triangular, 440 Hz e depois 880 Hz | 3, 2, 1, uma oitava acima no início |
| `Win`, `Lose` | Subida longa, descida longa | O fim |
| `Star` | Subida curta, mais aguda a cada estrela | Estrelas aparecendo uma a uma |

Os sons do jogador um vêm um pouco da esquerda e os do jogador dois da direita, os mesmos lados
dos painéis (`pan` em `AudioService.Play`).

## A música

`Audio/Music/` guarda um pequeno sintetizador:

- `Song` e `Note` descrevem música como dados (altura, início, duração, instrumento).
- `MenuTheme` é a partitura: 16 compassos a 96 BPM em sol maior, acordes G - Em - C - D, e uma
  seção central (Am - C - G - D) sem bateria.
- Nas seções principais, uma **frase grave e uma resposta aguda se alternam**, compasso a
  compasso: dois rivais, uma melodia.
- `SongRenderer` transforma a partitura em amostras: melodia com vibrato leve, acordes quebrados,
  baixo e um bumbo suave, e depois um filtro passa-baixa.

### Regras que a mantêm agradável por horas

| Regra | Por quê | Quem confere |
|---|---|---|
| Melodia só em G A B D E (pentatônica de sol maior) | Nenhuma nota dissonante sobre os acordes | `MusicTests` |
| Nada acima de G5 (784 Hz) | Agudos cansam o ouvido | `MusicTests` |
| Loop completo de 16 compassos (64 tempos) | O loop nunca tropeça | `MusicTests` |
| Toda nota termina dentro do loop | Nenhuma nota é cortada no recomeço | `MusicTests` |
| Pico de 0,55 | Nunca mais alta que o jogo | `MusicTests` |
| Ondas triangulares, filtro passa-baixa, pausas | Timbre suave e respiros | — |

`MusicService` toca em loop com fades: soa nos menus (e no menu de pausa), some durante os duelos
e volta de onde parou.

Anterior: [4. Carreira e equilíbrio](../04-career-and-balance/README.pt-BR.md) · Voltar ao [README](../../README.pt-BR.md)
