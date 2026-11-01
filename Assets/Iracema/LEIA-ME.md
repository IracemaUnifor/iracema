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
| Música do menu | Coloque um arquivo chamado `musica_menu` (.ogg/.wav/.mp3) em `Resources/Iracema/Audio` |
| Sons de interface | `Resources/Iracema/Audio/ui_*.wav` (substitua mantendo o nome) |
| Arte dos quadros da introdução | Coloque `quadro_1.png` … `quadro_6.png` em `Art/Intro` e rode o menu de novo, ou arraste no componente *IntroCutscene* |
| Textos da narração | Componente *IntroCutscene* na cena Introducao |
| Ações dos botões | Evento *On Confirm* de cada botão (Inspector) |
| Nomes das cenas | `Scripts/Core/SceneNames.cs` |
| Testar "Carregar Jogo" do zero | Menu **Iracema > Apagar Save (teste)** |

> Rodar **Gerar Telas Iniciais** de novo recria as cenas e apaga ajustes feitos à mão nelas.
> Depois que o time começar a editar as cenas manualmente, não rode mais.

## Estrutura

```
Iracema/
  Art/UI/          fundos (sem texto), recortes "PRESS START" e "©", botões, setas, barra
  Fonts/           Pixelify Sans SemiBold (licença OFL)
  Resources/Iracema/Audio/   sons de interface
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
