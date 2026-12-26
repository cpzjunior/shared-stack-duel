| 🇺🇸 [en](README.md) | 🇧🇷 [pt-BR](README.pt-BR.md) | 🤖 [ai](README.ai.md) |
|---|---|---|

# 3. Receitas

Guias passo a passo para as mudanças mais comuns, com os arquivos que cada uma toca. Os
comentários no código continuam em inglês, como o resto do projeto.

## Adicionar uma tela (cena)

1. Crie `Scenes/MyScene.cs`, derivando de `Scene`.
2. Monte um `Menu` no construtor e receba a tela para onde voltar.
3. Implemente `Update` (chamando `_menu.Update(Input, Services.Audio)`) e `Draw`.
4. Abra a tela a partir de outra: `Services.Scenes.Switch(new MyScene(Services, this));`

```csharp
/// <summary>Example screen with a single button.</summary>
public sealed class MyScene : Scene
{
    private readonly Menu _menu;

    /// <summary>Builds the menu.</summary>
    public MyScene(GameServices services, IScene back)
        : base(services)
    {
        _menu = new Menu { OnBack = () => Services.Scenes.Switch(back) }
            .Add(new ButtonItem(() => Text.Get("common.back"), () => Services.Scenes.Switch(back)));
    }

    /// <inheritdoc />
    public override void Update(float deltaSeconds) => _menu.Update(Input, Services.Audio);

    /// <inheritdoc />
    public override void Draw(Renderer renderer) => _menu.Draw(renderer);
}
```

A troca acontece no começo do próximo update (`SceneManager`), então uma tela pode pedir uma
troca no meio do próprio `Update` com segurança.

## Adicionar um texto traduzido

Todos os textos ficam em **um** lugar: a tabela de `scripts/generate-texts.cs`, com os cinco
idiomas lado a lado.

1. Adicione uma linha: `("my.key", "English", "Português", "Español", "Italiano", "Deutsch"),`.
2. Rode `dotnet run scripts/generate-texts.cs` na raiz do repositório. Ele reescreve
   `src/SharedStackDuel/Content/Lang/*.json`.
3. Use o texto: `Text.Get("my.key")`, ou `Text.Format("my.key", valor)` para os marcadores
   `{0}`.
4. Rode `dotnet test`. Ele falha se faltar uma chave em algum idioma, se os marcadores forem
   diferentes entre os idiomas, se faltar uma chave montada a partir dos dados do jogo (por
   exemplo `opponent.{Id}.rule` para um rival novo) ou se um texto usar um caractere que as fontes
   não desenham (só o Latin-1 está incluído).

Mantenha os textos curtos: as linhas de menu têm largura fixa. Textos longos (falas,
regras) são desenhados com `Renderer.DrawWrapped`, que os quebra em linhas.

## Adicionar um idioma

1. Adicione uma coluna à tabela de `scripts/generate-texts.cs` e o código em `codes`.
2. Registre o idioma em `Localization/LanguageCatalog.cs` (`All` e, se quiser,
   `FromCulture`).
3. Se o idioma precisar de caracteres além do Latin-1, adicione uma `CharacterRegion` aos
   arquivos `.spritefont` em `Content/Fonts/` e use uma fonte que os tenha.

## Adicionar uma opção

1. Adicione a propriedade em `Settings/GameSettings.cs` e corrija valores ruins em `Sanitize`.
2. Adicione um método em `Scenes/GameServices.cs` que altera, aplica e salva.
3. Adicione uma linha em `Scenes/OptionsScene.cs` (`ChoiceItem`, `SliderItem` ou `ButtonItem`).
4. Adicione o rótulo à tabela de textos e gere de novo.

As opções do duelo rápido ficam em `Settings/QuickDuelSettings.cs`; `ToRules` as transforma em
`DuelRules`, e `Scenes/QuickDuelScene.cs` as mostra.

## Adicionar uma forma

1. Adicione um valor a `PieceKind`.
2. Desenhe a forma como texto em `PieceCatalog` e coloque-a em um conjunto:

   ```csharp
   new PieceShape(PieceKind.Peg, ".#.", "###"),
   ```

3. Rode `dotnet test`. `PieceTests` confere se ela pertence a um conjunto e se volta ao lugar
   depois de girar.

As quatro orientações, a prévia, o fundo do menu e o jogador do computador não precisam de mais
nada. Depois rode a simulação de equilíbrio: formas difíceis encurtam os duelos.

## Adicionar uma regra

1. Adicione uma propriedade a `DuelRules`, com um padrão que não muda nada.
2. Use-a em `Duel` (ou em `DuelHud`, se ela só esconde informação).
3. Cubra com um teste em `DuelTests`.
4. Dê a regra a um rival em `OpponentCatalog` ou a `QuickDuelSettings.ToRules`.

## Adicionar um rival

1. Adicione um valor a `OpponentId`. A ordem é a ordem da carreira.
2. Adicione uma entrada em `OpponentCatalog`: regras, `BotProfile`, linhas e rodadas das estrelas.
3. Adicione os seis textos: `opponent.{Id}.name`, `.title`, `.rule`, `.intro`, `.win`, `.lose`.
4. Dê um rosto em `Rendering/PortraitArt.cs`: cores em `Look`, cabelo em
   `DrawBehindHead` e chapéus em `DrawOnHead`. Use `dome` nos chapéus: um círculo inteiro cobriria o
   rosto.
5. Rode os testes e a simulação de equilíbrio.

A tela da carreira tem espaço para oito rivais; para mais, diminua `RowHeight` em `CareerScene`.

## Ajustar a dificuldade

`BalanceSimulator` joga duelos entre dois bots sem janela. `BotProfile.Easy`, `Medium` e `Hard`
representam três tipos de jogador humano:

```csharp
var report = BalanceSimulator.Measure(OpponentCatalog.Get(OpponentId.Marla), BotProfile.Medium, duels: 300);
Console.WriteLine($"{report.WinRate:P0} won, {report.AverageRounds:F0} rounds, {report.Unfinished} endless");
```

Rode a partir de um teste ou de um pequeno projeto de console que referencie o jogo. Os ajustes:

- `ReactionSeconds` e `StepSeconds` no perfil do rival: muitos duelos são perdidos por uma peça
  que não chegou a tempo;
- `Sloppiness` e `SlipChance`: quanto ele erra. Pesam mais ou menos tanto quanto as mãos;
- `Malice`: quanto ele joga contra você;
- as regras: um tabuleiro menor e uma aceleração maior encurtam o duelo.

Os números atuais estão no
[capítulo 4](../04-career-and-balance/README.pt-BR.md#equilíbrio-por-simulação). `BalanceTests`
protege o primeiro e o último rival e confere que todo duelo termina e que soltar tudo no meio
(`MiddlePlayer`) não compensa. Achou outro truque? Escreva um jogador para ele.

## Adicionar um efeito sonoro

1. Adicione um valor a `SoundCue` em `Audio/AudioService.cs`.
2. Sintetize o som no construtor de `AudioService` com `ToneGenerator.Generate`.
3. Toque em um tratador de evento de `DuelScene`: `Services.Audio.Play(SoundCue.MyCue);`

## Mudar a música

`Audio/Music/MenuTheme.cs` é a partitura: acordes, melodia, baixo e bateria como listas de notas.
Mude as notas, rode o jogo e escute. `MusicTests` protegem as regras de conforto (nada acima de
G5, melodia na escala pentatônica de sol maior, um loop completo de 16 compassos).

## Mudar o ícone

O ícone é desenhado no código por `scripts/make-icon.cs`. Mude as formas e rode
`dotnet run scripts/make-icon.cs` na raiz do repositório: ele reescreve
`src/SharedStackDuel/Icon.ico` (vários tamanhos, para o Windows) e `Icon.bmp` (o ícone da
janela).

## Capturar tela e vídeo

Ambos funcionam nos builds de Debug e de Release. As capturas vão para
`Pictures/Shared Stack Duel/` e os vídeos para `Videos/Shared Stack Duel/` (ou para a pasta pessoal,
onde essas pastas não existem).

- **F2** salva um PNG da tela virtual de 1280x720, sem as barras pretas, qualquer que seja o
  tamanho da janela.
- **F3** começa e termina uma gravação em MP4 (H.264, 60 fps). Um ponto vermelho piscando
  aparece na janela durante a gravação; ele não entra no vídeo.

Uma mensagem curta no rodapé da janela confirma que cada captura foi salva, ou explica uma
falha (ffmpeg não encontrado, arquivo não salvo). Como o ponto vermelho, ela é desenhada só na
janela e nunca aparece nas capturas nem nos vídeos.

A gravação precisa do [ffmpeg](https://ffmpeg.org) no `PATH` (no Windows:
`winget install Gyan.FFmpeg`, depois reabra o terminal ou a IDE). Sem ele, o F3 só mostra uma
mensagem.

Como funciona (`Rendering/FrameCapture.cs`): depois de `Renderer.EndFrame`, o quadro continua
no `RenderTarget2D` do renderer. A captura de tela chama `SaveAsPng` nele; o gravador copia o
quadro com `GetData` e escreve os pixels crus na entrada padrão de um processo `ffmpeg`, que
os codifica. Bom saber:

- O vídeo é mudo: o MonoGame não expõe o áudio mixado. Use o
  [OBS Studio](https://obsproject.com) quando um trailer precisar de som.
- Ler a GPU a cada quadro custa alguns milissegundos, e o jogo espera se o ffmpeg ficar para
  trás. Nenhum quadro é perdido, mas uma máquina lenta roda mais devagar durante a gravação.
- Fechar o jogo encerra a gravação e ainda deixa um arquivo que toca. Parar o jogo com o botão
  Stop do depurador mata o processo e pode deixar um arquivo quebrado: pare com F3 antes.

## Gerar as versões de navegador e Android

As duas compilam os mesmos arquivos do jogo de desktop; cada projeto só acrescenta um ponto de
entrada e uma classe de plataforma. Elas não estão na solution, porque precisam de ferramentas
extras e o jogo de desktop não.

### Navegador

**Usa:** o projeto `src/SharedStackDuel.Web`, o .NET compilado para WebAssembly e uma prévia do
MonoGame, a primeira com suporte à web.

**Instale**, só uma vez (o `dotnet-serve` é um pequeno servidor web para testar):

```bash
dotnet workload restore src/SharedStackDuel.Web/SharedStackDuel.Web.csproj
dotnet tool install -g dotnet-serve
```

**Gere e teste:**

```bash
dotnet publish src/SharedStackDuel.Web -c Release -o artifacts/web
dotnet serve -d artifacts/web/wwwroot -p 8080
```

Abra `http://localhost:8080`. Abrir o `index.html` direto do disco não funciona. Para publicar,
envie o conteúdo de `artifacts/web/wwwroot` para o itch.io ou o GitHub Pages como está. Os saves
ficam no navegador do jogador.

### Android

**Usa:** o projeto `src/SharedStackDuel.Android`, o MonoGame estável, o Android SDK e um JDK. O Visual
Studio não é necessário.

**Instale**, só uma vez. O segundo comando baixa o Android SDK e o JDK para `C:\android` e aceita
as licenças do Android; os dois últimos dizem ao build onde eles estão. No Linux e no macOS, troque
as pastas e defina as duas variáveis no seu shell.

```powershell
dotnet workload install android
dotnet build src/SharedStackDuel.Android -t:InstallAndroidDependencies -f net10.0-android "-p:AndroidSdkDirectory=C:\android\sdk" "-p:JavaSdkDirectory=C:\android\jdk" -p:AcceptAndroidSDKLicenses=True
[Environment]::SetEnvironmentVariable('ANDROID_HOME', 'C:\android\sdk', 'User')
[Environment]::SetEnvironmentVariable('JAVA_HOME', 'C:\android\jdk', 'User')
```

Depois, abra um novo terminal. Se você usa o Visual Studio, a carga de trabalho "Desenvolvimento de
interface do usuário de aplicativo multiplataforma do .NET" substitui este passo.

**Gere e teste**, com um celular conectado (depuração USB ligada) ou um emulador aberto:

```bash
dotnet build src/SharedStackDuel.Android -t:Run
```

Para ter um `.apk` e copiar para o celular, use `./scripts/publish.ps1 -Android`
([Publicar uma versão](#publicar-uma-versão)).

Para atender outro sistema, implemente `Platform/IGamePlatform.cs` em um projeto como esses.

## Publicar uma versão

`scripts/publish.ps1` gera os pacotes que os jogadores baixam. Ele roda no PowerShell 7.4+
(Windows, Linux ou macOS):

1. Mude a versão em **dois** lugares: `<Version>` no `SharedStackDuel.csproj` e
   `GameInfo.Version` (mostrada no menu). O script para se os dois não baterem.
2. Rode `./scripts/publish.ps1` na raiz do repositório. Ele roda os testes, publica um build
   Release autocontido por sistema (o jogador não precisa do .NET) e empacota cada um em
   `artifacts/release/<versão>/`.
3. Crie a tag `v<versão>` (por exemplo `v1.2.0`) no GitHub e anexe os pacotes na release.

O padrão são todos os sistemas desktop que o MonoGame suporta: Windows, Linux e macOS, cada um
em x64 e ARM64. Escolha menos com `-Runtimes win-x64, linux-x64`. Builds Release não têm as
teclas de debug (F9/F10). Os pacotes de Windows são `.zip`; os de Linux e macOS são `.tar.gz`,
que guarda a permissão de executar o jogo. O build de macOS não é notarizado pela Apple, então
na primeira abertura o jogador precisa autorizá-lo nos ajustes de privacidade e segurança do
sistema.

O script vem da skill e encontra sozinho o projeto, o nome e a versão. `-Web` acrescenta a
versão de navegador em `.zip` e `-Android` acrescenta um `.apk`, assinado com a chave de debug
do computador que o gera: o celular só atualiza o jogo se o `.apk` novo tiver a mesma chave.

Anterior: [2. O duelo](../02-the-duel/README.pt-BR.md) · Próximo: [4. Carreira e equilíbrio](../04-career-and-balance/README.pt-BR.md)
