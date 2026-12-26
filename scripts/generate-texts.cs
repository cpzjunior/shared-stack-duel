#:property PublishAot=false
// Generates src/SharedStackDuel/Content/Lang/{en,pt-BR,es,it,de}.json from the table below.
// Every text lives in one place with all five languages side by side, so a key can never be
// added to one language and forgotten in another. Run from the repository root:
//
//     dotnet run scripts/generate-texts.cs
//
// Rules (checked by the tests): Latin-1 characters only (the fonts have nothing else), and
// placeholders {0}, {1}... must match across languages.
using System;
using System.Collections.Generic;
using System.IO;
using System.Text.Encodings.Web;
using System.Text.Json;

var codes = new[] { "en", "pt-BR", "es", "it", "de" };

// Key, English, Portuguese (Brazil), Spanish, Italian, German.
var texts = new (string Key, string En, string Pt, string Es, string It, string De)[]
{
    // Shared by every screen.
    ("language.choose", "Choose your language", "Escolha seu idioma", "Elige tu idioma", "Scegli la tua lingua", "Wähle deine Sprache"),
    ("options.language", "Language", "Idioma", "Idioma", "Lingua", "Sprache"),
    ("options.masterVolume", "Master volume", "Volume geral", "Volumen general", "Volume generale", "Gesamtlautstärke"),
    ("options.musicVolume", "Music", "Música", "Música", "Musica", "Musik"),
    ("options.sfxVolume", "Sound effects", "Efeitos sonoros", "Efectos de sonido", "Effetti sonori", "Soundeffekte"),
    ("options.control", "Controls", "Controles", "Controles", "Comandi", "Steuerung"),
    ("options.display", "Display", "Tela", "Pantalla", "Schermo", "Anzeige"),
    ("options.theme", "Theme", "Tema", "Tema", "Tema", "Farbschema"),
    ("options.visualEffects", "Motion effects", "Efeitos de movimento", "Efectos de movimiento", "Effetti di movimento", "Bewegungseffekte"),
    ("options.visualEffects.help", "Screen shake and particles. Turn them off if motion bothers you.", "Tremor de tela e partículas. Desligue se o movimento incomodar.", "Temblor de pantalla y partículas. Desactívalos si el movimiento te molesta.", "Tremolio dello schermo e particelle. Disattivali se il movimento ti disturba.", "Bildschirmwackeln und Partikel. Schalte sie aus, wenn Bewegung dich stört."),
    ("options.on", "On", "Ligado", "Sí", "Sì", "An"),
    ("options.off", "Off", "Desligado", "No", "No", "Aus"),
    ("display.windowed", "Window", "Janela", "Ventana", "Finestra", "Fenster"),
    ("display.fullscreen", "Fullscreen", "Tela cheia", "Pantalla completa", "Schermo intero", "Vollbild"),
    ("theme.RetroGreen", "Retro green", "Verde retrô", "Verde retro", "Verde retrò", "Retro-Grün"),
    ("theme.Sunset", "Sunset", "Pôr do sol", "Atardecer", "Tramonto", "Sonnenuntergang"),
    ("theme.Paper", "Paper", "Papel", "Papel", "Carta", "Papier"),
    ("control.keyboard", "Keyboard", "Teclado", "Teclado", "Tastiera", "Tastatur"),
    ("control.gamepad", "Gamepad", "Controle", "Mando", "Gamepad", "Gamepad"),
    ("control.touch", "Touch", "Toque", "Táctil", "Tocco", "Touch"),
    ("control.disconnected", "{0} (not connected)", "{0} (desconectado)", "{0} (desconectado)", "{0} (non collegato)", "{0} (nicht verbunden)"),
    ("capture.screenshotSaved", "Screenshot saved", "Captura de tela salva", "Captura guardada", "Screenshot salvato", "Screenshot gespeichert"),
    ("capture.recordingStarted", "Recording... (F3 to stop)", "Gravando... (F3 para parar)", "Grabando... (F3 para parar)", "Registrazione... (F3 per fermare)", "Aufnahme... (F3 zum Beenden)"),
    ("capture.videoSaved", "Video saved", "Vídeo salvo", "Vídeo guardado", "Video salvato", "Video gespeichert"),
    ("capture.ffmpegMissing", "Recording needs ffmpeg installed", "A gravação precisa do ffmpeg instalado", "La grabación necesita ffmpeg instalado", "La registrazione richiede ffmpeg installato", "Die Aufnahme braucht installiertes ffmpeg"),
    ("capture.failed", "Capture failed", "A captura falhou", "La captura falló", "Cattura non riuscita", "Aufnahme fehlgeschlagen"),
    ("saves.temporary", "Saves are in a temporary folder and may be lost", "Os saves estão em uma pasta temporária e podem se perder", "Las partidas están en una carpeta temporal y pueden perderse", "I salvataggi sono in una cartella temporanea e possono andare persi", "Spielstände liegen in einem temporären Ordner und können verloren gehen"),
    ("pause.title", "Paused", "Pausado", "Pausa", "Pausa", "Pause"),
    ("pause.resume", "Resume", "Continuar", "Continuar", "Riprendi", "Weiter"),
    ("pause.restart", "Restart", "Recomeçar", "Reiniciar", "Ricomincia", "Neu starten"),
    ("pause.options", "Options", "Opções", "Opciones", "Opzioni", "Optionen"),

    // Main menu.
    ("menu.subtitle", "One board. Two rivals.", "Um tabuleiro. Dois rivais.", "Un tablero. Dos rivales.", "Un tabellone. Due rivali.", "Ein Brett. Zwei Rivalen."),
    ("menu.career", "Career", "Carreira", "Carrera", "Carriera", "Karriere"),
    ("menu.twoPlayers", "Two players", "Dois jogadores", "Dos jugadores", "Due giocatori", "Zwei Spieler"),
    ("menu.quickDuel", "Quick duel", "Duelo rápido", "Duelo rápido", "Duello veloce", "Schnelles Duell"),
    ("menu.options", "Options", "Opções", "Opciones", "Opzioni", "Optionen"),
    ("menu.quit", "Quit", "Sair", "Salir", "Esci", "Beenden"),
    ("quit.confirm", "Quit the game?", "Sair do jogo?", "¿Salir del juego?", "Uscire dal gioco?", "Spiel beenden?"),
    ("quit.yes", "Yes, quit", "Sim, sair", "Sí, salir", "Sì, esci", "Ja, beenden"),
    ("quit.no", "Cancel", "Cancelar", "Cancelar", "Annulla", "Abbrechen"),
    ("menu.hint", "Arrows: navigate  ·  Enter: select  ·  Esc: back", "Setas: navegar  ·  Enter: escolher  ·  Esc: voltar", "Flechas: navegar  ·  Enter: elegir  ·  Esc: volver", "Frecce: naviga  ·  Invio: scegli  ·  Esc: indietro", "Pfeile: wählen  ·  Enter: bestätigen  ·  Esc: zurück"),
    ("menu.hint.touch", "Tap: select  ·  Tap again or OK: confirm", "Toque: selecionar  ·  Toque de novo ou OK: confirmar", "Toque: seleccionar  ·  Otro toque u OK: confirmar", "Tocco: seleziona  ·  Altro tocco o OK: conferma", "Tippen: auswählen  ·  Nochmal oder OK: bestätigen"),
    ("options.title", "Options", "Opções", "Opciones", "Opzioni", "Optionen"),
    ("options.controlTwo", "Controls, player 2", "Controles, jogador 2", "Controles, jugador 2", "Comandi, giocatore 2", "Steuerung, Spieler 2"),
    ("common.start", "Start!", "Começar!", "¡Empezar!", "Via!", "Los!"),
    ("common.back", "Back", "Voltar", "Volver", "Indietro", "Zurück"),
    ("theme.Blueprint", "Blueprint", "Planta baixa", "Plano", "Progetto", "Bauplan"),

    // Controls. "Both" is one player alone at the keyboard; Left and Right share it.
    ("control.mouse", "Mouse", "Mouse", "Ratón", "Mouse", "Maus"),
    ("control.keyboard.help.Both", "Arrows or WASD: move, turn, faster  ·  Q or right Ctrl: turn back  ·  Space or Enter: drop", "Setas ou WASD: mover, girar, acelerar  ·  Q ou Ctrl direito: girar ao contrário  ·  Espaço ou Enter: soltar", "Flechas o WASD: mover, girar, acelerar  ·  Q o Ctrl derecho: girar al revés  ·  Espacio o Enter: soltar", "Frecce o WASD: muovi, ruota, accelera  ·  Q o Ctrl destro: ruota al contrario  ·  Spazio o Invio: lascia cadere", "Pfeile oder WASD: bewegen, drehen, schneller  ·  Q oder Strg rechts: zurückdrehen  ·  Leertaste oder Enter: fallen lassen"),
    ("control.keyboard.help.Left", "A D: move  ·  W Q: turn  ·  S: faster  ·  Space: drop", "A D: mover  ·  W Q: girar  ·  S: acelerar  ·  Espaço: soltar", "A D: mover  ·  W Q: girar  ·  S: acelerar  ·  Espacio: soltar", "A D: muovi  ·  W Q: ruota  ·  S: accelera  ·  Spazio: lascia cadere", "A D: bewegen  ·  W Q: drehen  ·  S: schneller  ·  Leertaste: fallen lassen"),
    ("control.keyboard.help.Right", "Left/right: move  ·  Up, right Ctrl: turn  ·  Down: faster  ·  Enter: drop", "Esquerda/direita: mover  ·  Cima, Ctrl direito: girar  ·  Baixo: acelerar  ·  Enter: soltar", "Izquierda/derecha: mover  ·  Arriba, Ctrl derecho: girar  ·  Abajo: acelerar  ·  Enter: soltar", "Sinistra/destra: muovi  ·  Su, Ctrl destro: ruota  ·  Giù: accelera  ·  Invio: lascia cadere", "Links/rechts: bewegen  ·  Hoch, Strg rechts: drehen  ·  Runter: schneller  ·  Enter: fallen lassen"),
    ("control.mouse.help", "Move the mouse: move  ·  Right button or wheel: turn  ·  Middle: faster  ·  Left button: drop", "Mover o mouse: mover  ·  Botão direito ou roda: girar  ·  Do meio: acelerar  ·  Esquerdo: soltar", "Mover el ratón: mover  ·  Botón derecho o rueda: girar  ·  Central: acelerar  ·  Izquierdo: soltar", "Muovi il mouse: muovi  ·  Tasto destro o rotella: ruota  ·  Centrale: accelera  ·  Sinistro: lascia cadere", "Maus bewegen: bewegen  ·  Rechte Taste oder Rad: drehen  ·  Mitte: schneller  ·  Linke Taste: fallen lassen"),
    ("control.gamepad.help", "Stick or D-pad: move  ·  A B: turn  ·  Down: faster  ·  X or up: drop  ·  Start: pause", "Analógico ou direcional: mover  ·  A B: girar  ·  Baixo: acelerar  ·  X ou cima: soltar  ·  Start: pausa", "Stick o cruceta: mover  ·  A B: girar  ·  Abajo: acelerar  ·  X o arriba: soltar  ·  Start: pausa", "Levetta o croce: muovi  ·  A B: ruota  ·  Giù: accelera  ·  X o su: lascia cadere  ·  Start: pausa", "Stick oder Steuerkreuz: bewegen  ·  A B: drehen  ·  Runter: schneller  ·  X oder hoch: fallen lassen  ·  Start: Pause"),
    ("control.touch.help", "Drag: move  ·  Tap left or right: turn  ·  Pull down: faster  ·  Flick down: drop", "Arraste: mover  ·  Toque à esquerda ou direita: girar  ·  Puxe: acelerar  ·  Deslize rápido: soltar", "Arrastra: mover  ·  Toca a izquierda o derecha: girar  ·  Tira: acelerar  ·  Desliza rápido: soltar", "Trascina: muovi  ·  Tocca a sinistra o destra: ruota  ·  Tira: accelera  ·  Scorri veloce: lascia cadere", "Ziehen: bewegen  ·  Links oder rechts tippen: drehen  ·  Herunterziehen: schneller  ·  Wischen: fallen lassen"),
    ("debug.hint", "F9: win  ·  F10: lose", "F9: vencer  ·  F10: perder", "F9: ganar  ·  F10: perder", "F9: vinci  ·  F10: perdi", "F9: gewinnen  ·  F10: verlieren"),
    ("pause.quit", "Give up", "Desistir", "Rendirse", "Arrenditi", "Aufgeben"),

    // Career list.
    ("career.title", "Career", "Carreira", "Carrera", "Carriera", "Karriere"),
    ("career.locked", "Locked", "Bloqueado", "Bloqueado", "Bloccato", "Gesperrt"),
    ("career.locked.help", "Beat {0} to open this duel.", "Vença {0} para abrir este duelo.", "Vence a {0} para abrir este duelo.", "Batti {0} per aprire questo duello.", "Besiege {0}, um dieses Duell zu öffnen."),
    ("career.record", "Wins: {0}  ·  Losses: {1}", "Vitórias: {0}  ·  Derrotas: {1}", "Victorias: {0}  ·  Derrotas: {1}", "Vittorie: {0}  ·  Sconfitte: {1}", "Siege: {0}  ·  Niederlagen: {1}"),
    ("career.best", "Best score: {0}", "Melhor pontuação: {0}", "Mejor puntuación: {0}", "Miglior punteggio: {0}", "Bestwert: {0}"),
    ("career.reset", "Reset career progress", "Apagar progresso da carreira", "Borrar progreso de la carrera", "Azzera la carriera", "Karriere zurücksetzen"),
    ("career.resetConfirm", "Press again to erase", "Pressione de novo para apagar", "Pulsa otra vez para borrar", "Premi di nuovo per cancellare", "Nochmal drücken zum Löschen"),
    ("career.reset.help", "Erases stars, records and unlocked rivals. It cannot be undone.", "Apaga estrelas, recordes e rivais liberados. Não dá para desfazer.", "Borra estrellas, récords y rivales desbloqueados. No se puede deshacer.", "Cancella stelle, record e rivali sbloccati. Non si può annullare.", "Löscht Sterne, Rekorde und freigeschaltete Rivalen. Das lässt sich nicht rückgängig machen."),
    ("career.help", "Beat each rival to open the next one. Every duel has three stars.", "Vença cada rival para abrir o próximo. Cada duelo tem três estrelas.", "Vence a cada rival para abrir el siguiente. Cada duelo tiene tres estrellas.", "Batti ogni rivale per aprire il successivo. Ogni duello ha tre stelle.", "Besiege jeden Rivalen, um den nächsten zu öffnen. Jedes Duell hat drei Sterne."),
    ("career.champion", "You are the champion of the shared stack!", "Você é o campeão da pilha compartilhada!", "¡Eres el campeón de la pila compartida!", "Sei il campione della pila condivisa!", "Du bist Champion des geteilten Stapels!"),

    // Stars.
    ("goal.win", "Finish with more points than your rival", "Termine com mais pontos que o rival", "Termina con más puntos que tu rival", "Finisci con più punti del rivale", "Hab am Ende mehr Punkte als dein Rivale"),
    ("goal.builder", "Win. Lines to clear: {0}", "Vença. Linhas a eliminar: {0}", "Gana. Líneas por eliminar: {0}", "Vinci. Linee da eliminare: {0}", "Gewinne. Reihen abräumen: {0}"),
    ("goal.quick", "Win by round {0}", "Vença até a rodada {0}", "Gana antes de acabar la ronda {0}", "Vinci entro il round {0}", "Gewinne bis Runde {0}"),

    // Rivals: name, title, what changes in the rules, and what they say.
    ("opponent.Pip.name", "Pip", "Pip", "Pip", "Pip", "Pip"),
    ("opponent.Pip.title", "The Apprentice", "O Aprendiz", "El Aprendiz", "L'Apprendista", "Der Lehrling"),
    ("opponent.Pip.rule", "A small board and small pieces of two and three blocks. Pip is still learning which end of the hammer to hold.", "Um tabuleiro pequeno e peças pequenas, de dois e três blocos. Pip ainda está aprendendo de que lado se segura o martelo.", "Un tablero pequeño y piezas pequeñas, de dos y tres bloques. Pip aún está aprendiendo por qué lado se agarra el martillo.", "Un tabellone piccolo e pezzi piccoli, di due e tre blocchi. Pip sta ancora imparando da che parte si tiene il martello.", "Ein kleines Brett und kleine Teile aus zwei und drei Blöcken. Pip lernt noch, an welchem Ende man den Hammer hält."),
    ("opponent.Pip.intro", "My first real site! We share the wall, right? That sounds fun.", "Minha primeira obra de verdade! A gente divide a parede, né? Parece divertido.", "¡Mi primera obra de verdad! Compartimos la pared, ¿no? Suena divertido.", "Il mio primo vero cantiere! Dividiamo il muro, vero? Sembra divertente.", "Meine erste richtige Baustelle! Wir teilen uns die Mauer, oder? Klingt lustig."),
    ("opponent.Pip.win", "I won? Wait, I won! Can I call my mom?", "Eu ganhei? Espera, eu ganhei! Posso ligar para a minha mãe?", "¿Gané? Espera, ¡gané! ¿Puedo llamar a mi madre?", "Ho vinto? Aspetta, ho vinto! Posso chiamare la mamma?", "Gewonnen? Moment, ich hab gewonnen! Darf ich meine Mama anrufen?"),
    ("opponent.Pip.lose", "Oops. That one was a bit too high, I think.", "Opa. Acho que essa ficou alta demais.", "Uy. Creo que esa quedó un poco alta.", "Ops. Quello era un po' troppo in alto, mi sa.", "Hoppla. Das war wohl ein bisschen zu hoch."),
    ("opponent.Marla.name", "Marla", "Marla", "Marla", "Marla", "Marla"),
    ("opponent.Marla.title", "The Mason", "A Pedreira", "La Albañil", "La Muratrice", "Die Maurerin"),
    ("opponent.Marla.rule", "The full board and pieces of three and four blocks: the duel as it was meant to be.", "O tabuleiro completo e peças de três e quatro blocos: o duelo como ele deve ser.", "El tablero completo y piezas de tres y cuatro bloques: el duelo tal como debe ser.", "Il tabellone completo e pezzi di tre e quattro blocchi: il duello come dev'essere.", "Das volle Brett und Teile aus drei und vier Blöcken: das Duell, wie es sein soll."),
    ("opponent.Marla.intro", "Thirty years of straight walls. Try not to ruin mine.", "Trinta anos de paredes retas. Tente não estragar a minha.", "Treinta años de paredes rectas. Intenta no estropear la mía.", "Trent'anni di muri dritti. Cerca di non rovinare il mio.", "Dreißig Jahre gerade Mauern. Mach mir meine nicht kaputt."),
    ("opponent.Marla.win", "Straight, level and yours to clean up.", "Reta, nivelada e agora é sua para limpar.", "Recta, nivelada y ahora te toca limpiar.", "Dritto, a livello e ora pulisci tu.", "Gerade, im Lot und du darfst aufräumen."),
    ("opponent.Marla.lose", "Hm. Good hands. Crooked ideas, but good hands.", "Hum. Boas mãos. Ideias tortas, mas boas mãos.", "Hum. Buenas manos. Ideas torcidas, pero buenas manos.", "Mh. Buone mani. Idee storte, ma buone mani.", "Hm. Gute Hände. Schiefe Ideen, aber gute Hände."),
    ("opponent.Dusty.name", "Dusty", "Dusty", "Dusty", "Dusty", "Dusty"),
    ("opponent.Dusty.title", "The Scrap Collector", "O Sucateiro", "El Chatarrero", "Il Rigattiere", "Der Schrottsammler"),
    ("opponent.Dusty.rule", "Two rows of rubble are already on the board. Each has one gap: dig through or build over.", "Duas fileiras de entulho já estão no tabuleiro. Cada uma tem um buraco: cave ou construa por cima.", "Dos filas de escombros ya están en el tablero. Cada una tiene un hueco: excava o construye encima.", "Due file di macerie sono già sul tabellone. Ognuna ha un buco: scava o costruisci sopra.", "Zwei Reihen Schutt liegen schon auf dem Brett. Jede hat eine Lücke: grab dich durch oder bau darüber."),
    ("opponent.Dusty.intro", "Junk? This is my collection. Mind where you step.", "Lixo? Isso é a minha coleção. Cuidado onde pisa.", "¿Basura? Es mi colección. Mira dónde pisas.", "Robaccia? È la mia collezione. Attento a dove metti i piedi.", "Müll? Das ist meine Sammlung. Pass auf, wo du hintrittst."),
    ("opponent.Dusty.win", "Another one for the pile. Literally.", "Mais um para a pilha. Literalmente.", "Otro más para el montón. Literalmente.", "Un altro per il mucchio. Letteralmente.", "Noch einer für den Haufen. Wortwörtlich."),
    ("opponent.Dusty.lose", "You threw away my best stuff!", "Você jogou fora as minhas melhores coisas!", "¡Tiraste mis mejores cosas!", "Hai buttato via le mie cose migliori!", "Du hast meine besten Sachen weggeworfen!"),
    ("opponent.Vera.name", "Vera", "Vera", "Vera", "Vera", "Vera"),
    ("opponent.Vera.title", "The Architect", "A Arquiteta", "La Arquitecta", "L'Architetta", "Die Architektin"),
    ("opponent.Vera.rule", "A narrow board of nine columns, and no landing guide: you have to see it in your head.", "Um tabuleiro estreito, de nove colunas, e sem guia de queda: você precisa imaginar.", "Un tablero estrecho, de nueve columnas, y sin guía de caída: tienes que imaginarla.", "Un tabellone stretto, di nove colonne, e senza guida di caduta: devi immaginarla.", "Ein schmales Brett mit neun Spalten und ohne Landehilfe: du musst es dir vorstellen."),
    ("opponent.Vera.intro", "I do not need lines on the floor. Do you?", "Eu não preciso de linhas no chão. Você precisa?", "Yo no necesito líneas en el suelo. ¿Y tú?", "Io non ho bisogno di linee per terra. E tu?", "Ich brauche keine Linien auf dem Boden. Du etwa?"),
    ("opponent.Vera.win", "Exactly as I drew it.", "Exatamente como eu desenhei.", "Exactamente como lo dibujé.", "Esattamente come l'avevo disegnato.", "Genau wie gezeichnet."),
    ("opponent.Vera.lose", "That was not in the plan.", "Isso não estava no projeto.", "Eso no estaba en el plano.", "Questo non era nel progetto.", "Das stand nicht im Plan."),
    ("opponent.Bruno.name", "Bruno", "Bruno", "Bruno", "Bruno", "Bruno"),
    ("opponent.Bruno.title", "The Bulldozer", "O Trator", "La Excavadora", "Il Bulldozer", "Der Bulldozer"),
    ("opponent.Bruno.rule", "Pieces fall fast from the first round, and speed up more every round.", "As peças caem rápido desde a primeira rodada e aceleram mais a cada rodada.", "Las piezas caen rápido desde la primera ronda y aceleran más en cada ronda.", "I pezzi cadono veloci dal primo round e accelerano di più a ogni round.", "Die Teile fallen ab der ersten Runde schnell und werden jede Runde deutlich schneller."),
    ("opponent.Bruno.intro", "Less thinking, more stacking! Go, go, go!", "Menos pensar, mais empilhar! Vai, vai, vai!", "¡Menos pensar y más apilar! ¡Vamos, vamos!", "Meno pensare, più impilare! Dai, dai, dai!", "Weniger denken, mehr stapeln! Los, los, los!"),
    ("opponent.Bruno.win", "Done before lunch!", "Pronto antes do almoço!", "¡Listo antes de comer!", "Finito prima di pranzo!", "Fertig vor der Mittagspause!"),
    ("opponent.Bruno.lose", "I blinked. It was one blink!", "Eu pisquei. Foi uma piscada só!", "Parpadeé. ¡Fue un solo parpadeo!", "Ho sbattuto le palpebre. Una volta sola!", "Ich hab geblinzelt. Ein einziges Mal!"),
    ("opponent.Nyx.name", "Nyx", "Nyx", "Nyx", "Nyx", "Nyx"),
    ("opponent.Nyx.title", "The Night Guard", "A Guarda Noturna", "La Guardia Nocturna", "La Guardiana Notturna", "Die Nachtwächterin"),
    ("opponent.Nyx.rule", "Three rows of rubble, and nobody sees the next pieces: every turn is a surprise.", "Três fileiras de entulho, e ninguém vê as próximas peças: cada vez é uma surpresa.", "Tres filas de escombros, y nadie ve las próximas piezas: cada turno es una sorpresa.", "Tre file di macerie, e nessuno vede i prossimi pezzi: ogni turno è una sorpresa.", "Drei Reihen Schutt, und niemand sieht die nächsten Teile: jeder Zug ist eine Überraschung."),
    ("opponent.Nyx.intro", "At night you learn to expect nothing. It helps.", "À noite a gente aprende a não esperar nada. Ajuda.", "De noche aprendes a no esperar nada. Ayuda.", "Di notte impari a non aspettarti niente. Aiuta.", "Nachts lernt man, nichts zu erwarten. Das hilft."),
    ("opponent.Nyx.win", "Good night.", "Boa noite.", "Buenas noches.", "Buonanotte.", "Gute Nacht."),
    ("opponent.Nyx.lose", "You see well in the dark. I will remember that.", "Você enxerga bem no escuro. Vou me lembrar disso.", "Ves bien en la oscuridad. Lo recordaré.", "Vedi bene al buio. Me ne ricorderò.", "Du siehst gut im Dunkeln. Das merke ich mir."),
    ("opponent.Otto.name", "Otto", "Otto", "Otto", "Otto", "Otto"),
    ("opponent.Otto.title", "The Inventor", "O Inventor", "El Inventor", "L'Inventore", "Der Erfinder"),
    ("opponent.Otto.rule", "Three new shapes of five blocks join the bag: a bridge, a cross and a big corner.", "Três formas novas, de cinco blocos, entram no jogo: uma ponte, uma cruz e um canto grande.", "Tres formas nuevas de cinco bloques entran en juego: un puente, una cruz y una esquina grande.", "Tre nuove forme da cinque blocchi entrano in gioco: un ponte, una croce e un grande angolo.", "Drei neue Formen aus fünf Blöcken kommen dazu: eine Brücke, ein Kreuz und eine große Ecke."),
    ("opponent.Otto.intro", "Nobody asked for a cross-shaped brick. That is why I made one!", "Ninguém pediu um tijolo em forma de cruz. Por isso eu fiz um!", "Nadie pidió un ladrillo en forma de cruz. ¡Por eso hice uno!", "Nessuno voleva un mattone a croce. Ecco perché l'ho fatto!", "Niemand wollte einen Ziegel in Kreuzform. Genau darum gibt es ihn!"),
    ("opponent.Otto.win", "It works! It actually works!", "Funciona! Funciona mesmo!", "¡Funciona! ¡De verdad funciona!", "Funziona! Funziona davvero!", "Es klappt! Es klappt wirklich!"),
    ("opponent.Otto.lose", "Back to the drawing board. A bigger one.", "De volta à prancheta. Uma maior.", "De vuelta a la mesa de dibujo. A una más grande.", "Si torna al tavolo da disegno. Uno più grande.", "Zurück ans Reißbrett. An ein größeres."),
    ("opponent.Keystone.name", "Keystone", "Keystone", "Keystone", "Keystone", "Keystone"),
    ("opponent.Keystone.title", "The Champion", "A Campeã", "La Campeona", "La Campionessa", "Die Meisterin"),
    ("opponent.Keystone.rule", "Every three rounds the floor rises one row. And she always thinks about what she leaves for you.", "A cada três rodadas o chão sobe uma fileira. E ela sempre pensa no que vai deixar para você.", "Cada tres rondas el suelo sube una fila. Y ella siempre piensa en lo que te deja.", "Ogni tre round il pavimento sale di una fila. E lei pensa sempre a cosa ti lascia.", "Alle drei Runden steigt der Boden um eine Reihe. Und sie denkt immer daran, was sie dir hinterlässt."),
    ("opponent.Keystone.intro", "Every wall has one stone that holds it all. Tonight, that is me.", "Toda parede tem uma pedra que segura tudo. Hoje, essa pedra sou eu.", "Toda pared tiene una piedra que lo sostiene todo. Hoy soy yo.", "Ogni muro ha una pietra che regge tutto. Stasera sono io.", "Jede Mauer hat einen Stein, der alles hält. Heute bin ich das."),
    ("opponent.Keystone.win", "You built well. I built last.", "Você construiu bem. Eu construí por último.", "Construiste bien. Yo construí la última.", "Hai costruito bene. Io ho costruito per ultima.", "Du hast gut gebaut. Ich habe zuletzt gebaut."),
    ("opponent.Keystone.lose", "So this is how it feels from below. Well played.", "Então é assim que se sente aqui de baixo. Bem jogado.", "Así que esto se siente desde abajo. Bien jugado.", "Allora è così che ci si sente da sotto. Ben giocato.", "So fühlt sich das also von unten an. Gut gespielt."),

    // What a computer rival says during a duel (three lines per moment).
    ("banter.Start.1", "Shall we build something?", "Vamos construir alguma coisa?", "¿Construimos algo?", "Costruiamo qualcosa?", "Wollen wir was bauen?"),
    ("banter.Start.2", "Your side, my side, same wall.", "Seu lado, meu lado, mesma parede.", "Tu lado, mi lado, la misma pared.", "Il tuo lato, il mio lato, lo stesso muro.", "Deine Seite, meine Seite, eine Mauer."),
    ("banter.Start.3", "May the best stacker stay.", "Que fique quem empilhar melhor.", "Que quede quien apile mejor.", "Resti chi impila meglio.", "Wer besser stapelt, bleibt."),
    ("banter.Proud.1", "Nice and clean!", "Limpinho!", "¡Bien limpio!", "Bello pulito!", "Schön sauber!"),
    ("banter.Proud.2", "That one is mine.", "Essa é minha.", "Esa es mía.", "Quella è mia.", "Die gehört mir."),
    ("banter.Proud.3", "A bit more air for me.", "Um pouco mais de ar para mim.", "Un poco más de aire para mí.", "Un po' d'aria in più per me.", "Etwas mehr Luft für mich."),
    ("banter.Impressed.1", "Thanks, I needed that room.", "Obrigado, eu precisava desse espaço.", "Gracias, necesitaba ese espacio.", "Grazie, mi serviva quello spazio.", "Danke, den Platz brauchte ich."),
    ("banter.Impressed.2", "Not bad at all.", "Nada mal.", "Nada mal.", "Niente male.", "Gar nicht übel."),
    ("banter.Impressed.3", "Hey, I was saving that one!", "Ei, eu estava guardando essa!", "¡Oye, esa la estaba guardando!", "Ehi, quella la tenevo da parte!", "He, die hatte ich mir aufgehoben!"),
    ("banter.Nervous.1", "It is getting tight up here...", "Está ficando apertado aqui em cima...", "Esto se está poniendo estrecho...", "Quassù si sta stretti...", "Es wird eng hier oben..."),
    ("banter.Nervous.2", "Careful. One of us falls soon.", "Cuidado. Um de nós cai logo.", "Cuidado. Uno de los dos caerá pronto.", "Attento. Uno di noi cade presto.", "Vorsicht. Einer von uns fällt bald."),
    ("banter.Nervous.3", "I do not like that tower.", "Não gosto dessa torre.", "No me gusta esa torre.", "Quella torre non mi piace.", "Der Turm gefällt mir nicht."),

    // During a duel.
    ("player.you", "You", "Você", "Tú", "Tu", "Du"),
    ("player.one", "Player 1", "Jogador 1", "Jugador 1", "Giocatore 1", "Spieler 1"),
    ("player.two", "Player 2", "Jogador 2", "Jugador 2", "Giocatore 2", "Spieler 2"),
    ("player.computer", "Computer ({0})", "Computador ({0})", "Máquina ({0})", "Computer ({0})", "Computer ({0})"),
    ("hud.turn", "Placing now", "Jogando agora", "Jugando ahora", "Sta giocando", "Am Zug"),
    ("hud.next", "Next", "Próximas", "Siguientes", "Prossimi", "Nächste"),
    ("hud.score", "Score", "Pontos", "Puntos", "Punti", "Punkte"),
    ("hud.lines", "Lines", "Linhas", "Líneas", "Linee", "Reihen"),
    ("hud.pieces", "Pieces", "Peças", "Piezas", "Pezzi", "Teile"),
    ("hud.round", "Round {0}  ·  Speed x{1}", "Rodada {0}  ·  Velocidade x{1}", "Ronda {0}  ·  Velocidad x{1}", "Round {0}  ·  Velocità x{1}", "Runde {0}  ·  Tempo x{1}"),
    ("hud.goal.builder", "Lines {0}/{1}", "Linhas {0}/{1}", "Líneas {0}/{1}", "Linee {0}/{1}", "Reihen {0}/{1}"),
    ("hud.goal.quick", "Win by round {0}", "Vença até a rodada {0}", "Gana hasta la ronda {0}", "Vinci entro il round {0}", "Sieg bis Runde {0}"),
    ("duel.youWin", "You win!", "Você venceu!", "¡Ganaste!", "Hai vinto!", "Du gewinnst!"),
    ("duel.youLose", "You lose!", "Você perdeu!", "¡Perdiste!", "Hai perso!", "Du verlierst!"),
    ("duel.reason", "Over the top: {0}  ·  Survivor bonus +{1}: {2}", "Passou do topo: {0}  ·  Bônus de sobrevivente +{1}: {2}", "Se pasó del tope: {0}  ·  Bono de superviviente +{1}: {2}", "Oltre la cima: {0}  ·  Bonus sopravvissuto +{1}: {2}", "Zu hoch gebaut: {0}  ·  Überlebensbonus +{1}: {2}"),
    ("duel.sideWins", "{0} wins!", "{0} venceu!", "¡Gana {0}!", "Vince {0}!", "{0} gewinnt!"),

    // Result.
    ("result.length", "Round {0}  ·  {1}", "Rodada {0}  ·  {1}", "Ronda {0}  ·  {1}", "Round {0}  ·  {1}", "Runde {0}  ·  {1}"),
    ("result.newBest", "New best score!", "Novo recorde!", "¡Nuevo récord!", "Nuovo record!", "Neuer Rekord!"),
    ("result.unlocked", "New rival: {0}", "Novo rival: {0}", "Nuevo rival: {0}", "Nuovo rivale: {0}", "Neuer Rivale: {0}"),
    ("result.next", "Next rival: {0}", "Próximo rival: {0}", "Siguiente rival: {0}", "Prossimo rivale: {0}", "Nächster Rivale: {0}"),
    ("result.rematch", "Rematch", "Revanche", "Revancha", "Rivincita", "Revanche"),

    // Quick duel.
    ("quick.rival", "Rival", "Rival", "Rival", "Rivale", "Rivale"),
    ("quick.pace", "Speed", "Velocidade", "Velocidad", "Velocità", "Tempo"),
    ("quick.board", "Board", "Tabuleiro", "Tablero", "Tabellone", "Brett"),
    ("quick.pieces", "Pieces", "Peças", "Piezas", "Pezzi", "Teile"),
    ("quick.bestOf", "Match", "Partida", "Partida", "Partita", "Partie"),
    ("quick.oneDuel", "One duel", "Um duelo", "Un duelo", "Un duello", "Ein Duell"),
    ("quick.bestOfValue", "Best of {0}", "Melhor de {0}", "Al mejor de {0}", "Al meglio di {0}", "Best of {0}"),
    ("quick.guide", "Landing guide", "Guia de queda", "Guía de caída", "Guida di caduta", "Landehilfe"),
    ("quick.floor", "Rising floor", "Chão que sobe", "Suelo que sube", "Pavimento che sale", "Steigender Boden"),
    ("quick.rival.help", "Two people can share the keyboard, or use any two devices (see Options).", "Duas pessoas podem dividir o teclado ou usar dois dispositivos quaisquer (veja Opções).", "Dos personas pueden compartir el teclado o usar dos dispositivos (mira Opciones).", "Due persone possono dividere la tastiera o usare due dispositivi (vedi Opzioni).", "Zwei Personen können sich die Tastatur teilen oder zwei Geräte nutzen (siehe Optionen)."),
    ("quick.pace.help", "How fast pieces fall at the start and how much they speed up per round.", "A velocidade inicial da queda e quanto ela aumenta por rodada.", "La velocidad inicial de caída y cuánto aumenta por ronda.", "La velocità iniziale di caduta e quanto aumenta a ogni round.", "Wie schnell die Teile anfangs fallen und wie stark es pro Runde zunimmt."),
    ("quick.board.help", "A narrow board clears more lines; a low one makes short duels.", "O estreito elimina mais linhas; o baixo faz duelos curtos.", "El estrecho elimina más líneas; el bajo hace duelos cortos.", "Quello stretto elimina più linee; quello basso fa duelli brevi.", "Schmal räumt mehr Reihen ab; niedrig macht kurze Duelle."),
    ("quick.pieces.help", "Small: 2 and 3 blocks. Standard: 3 and 4. Wild: 3 to 5.", "Pequenas: 2 e 3 blocos. Padrão: 3 e 4. Malucas: 3 a 5.", "Pequeñas: 2 y 3 bloques. Estándar: 3 y 4. Locas: de 3 a 5.", "Piccoli: 2 e 3 blocchi. Standard: 3 e 4. Folli: da 3 a 5.", "Klein: 2 und 3 Blöcke. Standard: 3 und 4. Wild: 3 bis 5."),
    ("quick.bestOf.help", "The rivals take turns starting each duel.", "Os rivais se alternam para começar cada duelo.", "Los rivales se alternan para empezar cada duelo.", "I rivali si alternano nell'iniziare ogni duello.", "Die Rivalen beginnen abwechselnd."),
    ("quick.guide.help", "Shows where the piece will land. Red: it ends the duel and your rival gets a bonus.", "Mostra onde a peça vai cair. Vermelho: o duelo acaba e o rival ganha um bônus.", "Muestra dónde caerá la pieza. Rojo: el duelo termina y tu rival gana un bono.", "Mostra dove cadrà il pezzo. Rosso: il duello finisce e il rivale riceve un bonus.", "Zeigt, wo das Teil landet. Rot: Das Duell endet und dein Rivale bekommt einen Bonus."),
    ("quick.floor.help", "A row of rubble pushes the stack up every four rounds.", "Uma fileira de entulho empurra a pilha para cima a cada quatro rodadas.", "Una fila de escombros empuja la pila hacia arriba cada cuatro rondas.", "Una fila di macerie spinge su la pila ogni quattro round.", "Alle vier Runden drückt eine Reihe Schutt den Stapel hoch."),
    ("quick.start.help", "Place your piece. Leave the problem to your rival.", "Posicione a sua peça. Deixe o problema para o rival.", "Coloca tu pieza. Deja el problema a tu rival.", "Piazza il tuo pezzo. Lascia il problema al rivale.", "Setz dein Teil. Überlass das Problem deinem Rivalen."),
    ("quick.back.help", "Your choices are saved.", "Suas escolhas ficam salvas.", "Tus elecciones se guardan.", "Le tue scelte vengono salvate.", "Deine Auswahl wird gespeichert."),
    ("rival.Human", "Another person", "Outra pessoa", "Otra persona", "Un'altra persona", "Andere Person"),
    ("rival.Easy", "Computer: easy", "Computador: fácil", "Máquina: fácil", "Computer: facile", "Computer: leicht"),
    ("rival.Medium", "Computer: medium", "Computador: médio", "Máquina: media", "Computer: medio", "Computer: mittel"),
    ("rival.Hard", "Computer: hard", "Computador: difícil", "Máquina: difícil", "Computer: difficile", "Computer: schwer"),
    ("level.Easy", "easy", "fácil", "fácil", "facile", "leicht"),
    ("level.Medium", "medium", "médio", "media", "medio", "mittel"),
    ("level.Hard", "hard", "difícil", "difícil", "difficile", "schwer"),
    ("pace.Relaxed", "Relaxed", "Tranquila", "Tranquila", "Rilassata", "Ruhig"),
    ("pace.Normal", "Normal", "Normal", "Normal", "Normale", "Normal"),
    ("pace.Frantic", "Frantic", "Frenética", "Frenética", "Frenetica", "Hektisch"),
    ("board.Narrow", "Narrow (9 x 10)", "Estreito (9 x 10)", "Estrecho (9 x 10)", "Stretto (9 x 10)", "Schmal (9 x 10)"),
    ("board.Standard", "Standard (12 x 10)", "Padrão (12 x 10)", "Estándar (12 x 10)", "Standard (12 x 10)", "Standard (12 x 10)"),
    ("board.Wide", "Wide (14 x 10)", "Largo (14 x 10)", "Ancho (14 x 10)", "Largo (14 x 10)", "Breit (14 x 10)"),
    ("board.Low", "Low (12 x 8)", "Baixo (12 x 8)", "Bajo (12 x 8)", "Basso (12 x 8)", "Niedrig (12 x 8)"),
    ("pieces.Small", "Small", "Pequenas", "Pequeñas", "Piccoli", "Klein"),
    ("pieces.Standard", "Standard", "Padrão", "Estándar", "Standard", "Standard"),
    ("pieces.Wild", "Wild", "Malucas", "Locas", "Folli", "Wild"),
};

var root = args.Length > 0 ? args[0] : Directory.GetCurrentDirectory();
var folder = Path.Combine(root, "src", "SharedStackDuel", "Content", "Lang");
Directory.CreateDirectory(folder);

var seen = new HashSet<string>();
foreach (var entry in texts)
{
    if (!seen.Add(entry.Key))
    {
        throw new InvalidOperationException($"Duplicate key: {entry.Key}");
    }
}

// Keep accents readable in the files instead of \u00e9 escapes.
var options = new JsonSerializerOptions { WriteIndented = true, Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping };
for (var language = 0; language < codes.Length; language++)
{
    var table = new Dictionary<string, string>();
    foreach (var entry in texts)
    {
        table[entry.Key] = language switch
        {
            0 => entry.En,
            1 => entry.Pt,
            2 => entry.Es,
            3 => entry.It,
            _ => entry.De,
        };
    }

    var path = Path.Combine(folder, $"{codes[language]}.json");
    File.WriteAllText(path, JsonSerializer.Serialize(table, options) + "\n");
    Console.WriteLine($"{path}: {table.Count} texts");
}
