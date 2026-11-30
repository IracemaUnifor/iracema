# Iracema: Caminho das Águas — Telas Iniciais (Unity)

Tela de Título, Menu Principal e Opções, montadas sobre a arte de referência do projeto,
mais a Introdução (quadros 1–6 do storyboard) e uma cena provisória da Fase 1.

## Como usar

1. Crie um projeto no Unity Hub com o template **2D** (Unity 6 LTS ou 2022.3 LTS).
2. Importe o pacote: **Assets > Import Package > Custom Package…** e escolha
   `Iracema_TelasIniciais.unitypackage` (ou descompacte o .zip dentro da pasta `Assets`).
3. No menu superior do Unity, clique em **Iracema > Gerar Telas Iniciais**.
   Isso configura os sprites, cria as 4 cenas em `Assets/Iracema/Scenes` e as coloca na
   ordem certa no Build.
4. Com a cena **Titulo** aberta, aperte **Play**.

O script funciona tanto com o *Input System* novo quanto com o *Input Manager* antigo
(Edit > Project Settings > Player > Active Input Handling).

## Fluxo

`Titulo` → (qualquer tecla) → `MenuPrincipal`
- **Novo Jogo** → `Introducao` (narração dos quadros 1–6) → `Fase1_Mata` (provisória)
- **Carregar Jogo** → última fase salva (fica apagado enquanto não existe save)
- **Opções** → volume da música, volume dos efeitos, tela cheia, legendas (salvos automaticamente)
- **Sair** → fecha o jogo (no Editor, para o Play)

## Controles

| Ação | Teclado | Controle |
| --- | --- | --- |
| Navegar | Setas / WASD | Direcional / analógico |
| Ajustar valor | ← → | ← → |
| Confirmar | Enter / Espaço / Z | A / Start |
| Voltar | Esc / Backspace / X | B |

O mouse também funciona: passar por cima seleciona, clicar confirma, clicar nas setas ◀ ▶ ajusta.

## Onde mexer

| O quê | Onde |
| --- | --- |
| Músicas (menu, introdução, fases, chefe) | Arquivos `musica_*` e `ambiente_museu` em `Resources/Iracema/Audio`. Veja **Música** abaixo |
| Sons de interface | `Resources/Iracema/Audio/ui_*.wav` (substitua mantendo o nome) |
| Arte dos quadros da introdução | Substitua os arquivos em `Resources/Iracema/Intro/` (mesmo nome). Veja `Art/Intro/LEIA-ME-INTRODUCAO.md` |
| Textos da narração | Componente *IntroCutscene* na cena Introducao |
| Ações dos botões | Evento *On Confirm* de cada botão (Inspector) |
| Nomes das cenas | `Scripts/Core/SceneNames.cs` |
| Testar "Carregar Jogo" do zero | Menu **Iracema > Apagar Save (teste)** |

> Rodar **Gerar Telas Iniciais** de novo recria as cenas e apaga ajustes feitos à mão nelas.
> Depois que o time começar a editar as cenas manualmente, não rode mais.

## Música

Cada cena procura sua faixa pelo **nome do arquivo** em `Assets/Iracema/Resources/Iracema/Audio/`
(sem extensão no nome; use `.ogg`, `.mp3` ou `.wav`, porque o Unity não importa `.flac`).
Sem o arquivo, aquele trecho fica em silêncio e nada quebra: basta soltar o arquivo com o nome certo.

| Arquivo | Onde toca |
| --- | --- |
| `musica_menu` | Título e Menu Principal (a mesma faixa continua de uma tela para a outra) |
| `ambiente_museu` | Introdução, do 1º quadro até a pintura começar a se mover (`quadro_5`), quando o murmúrio some |
| `musica_portal` | Introdução, no `quadro_5`: música de magia enquanto Yara toca a tela e atravessa o portal |
| `musica_intro` | Introdução, a partir do quadro em que a mata sai da moldura (`quadro_5b`): percussão indígena |
| `musica_fase1` | Fase 1, A Mata |
| `musica_fase2` | Fase 2, O Rio (canoa). Sem ela, o rio usa `musica_fase1` |
| `musica_travessia` | Opcional: Fase2_Travessia. Sem ela, a travessia continua com `musica_fase2` |
| `musica_fase3` | Fase 3, O Sertão |
| `musica_fase4` | Fase 4, O Litoral (quando existir) |
| `musica_fase5` | Fase 5, A Lagoa de Messejana |
| `musica_chefe` | Lutas contra chefes. Sem ela, a música da fase continua; depois da luta, volta a da fase |
| `musica_conclusao` | Conclusão (quando existir). Sem ela, usa `ambiente_museu` |

- **Loop e fade:** toda música toca em loop e troca com crossfade (1,5 s; 2,5 s na entrada da percussão da introdução).
  Os fades usam tempo sem escala, então funcionam com o jogo pausado.
- **Volume:** segue o volume de Música das Opções, inclusive durante um fade.
- **Importação:** ao importar um `musica_*` ou `ambiente_*` pela primeira vez, o Unity já o configura como
  *Streaming* + *Vorbis* (`Editor/MusicImporter.cs`). Ajustes feitos depois no Inspector são mantidos.
- **Trocar a ordem/tabela:** `Music.ForScene` em `Scripts/Core/SceneNames.cs`. Os quadros da introdução em que o som
  muda ficam no componente *IntroCutscene* (seção *Som*).
- **Créditos:** faixas CC-BY exigem crédito ao autor nos créditos do jogo. Anote autor, link e licença de cada arquivo.

## Estrutura

```
Iracema/
  Art/UI/          fundos (sem texto), recortes "PRESS START" e "©", botões, setas, barra
  Fonts/           Pixelify Sans SemiBold (licença OFL)
  Resources/Iracema/Audio/   sons de interface, efeitos e músicas (musica_*, ambiente_museu)
  Scripts/Core/    GameSettings, AudioManager, SceneFader, SaveSystem, MenuInput, SceneNames
  Scripts/UI/      MenuList, MenuEntry, MenuSlider, MenuToggle, MenuArrow, BlinkGraphic, UIBob
  Scripts/Screens/ TitleScreen, MainMenuScreen, OptionsScreen, IntroCutscene, PhasePlaceholder
  Editor/          IracemaSceneBuilder (menu "Iracema")
```

A UI usa um "palco" de 1024×576 (16:9), na mesma proporção da arte. Em telas com outra
proporção aparecem faixas pretas em vez de cortar a moldura.

## Próximos passos sugeridos

- Trocar `Fase1_Mata` pela fase jogável (Unity Tilemap + controle da Iracema).
- Ampliar `SaveSystem` com vida, Seiva, subarma e conchas.
- Reaproveitar `OptionsScreen` no menu de pausa.
- Acrescentar ao menu de Opções as opções de acessibilidade do GDD (reduzir tremor/flash, alto contraste).

Fonte: Pixelify Sans © The Pixelify Sans Project Authors, SIL Open Font License 1.1.
Adaptação livre de *Iracema* (1865), de José de Alencar.
