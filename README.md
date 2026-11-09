# Iracema: Caminho das Águas

Jogo de ação e plataforma 2D no estilo *Classicvania*, desenvolvido para a disciplina de **Computação Gráfica** da Universidade de Fortaleza (UNIFOR).

É uma interpretação livre e alegórica do romance *Iracema* (1865), de José de Alencar. Uma estudante visita o acervo de arte da UNIFOR e, diante da pintura de Iracema, é levada para dentro da lenda. No corpo de Iracema, ela atravessa a Mata, o Rio, o Sertão e o Litoral até a Lagoa de Messejana. Cada vilão enfrentado conta um capítulo da história da personagem.

## Equipe

| Integrante | Matrícula |
| --- | --- |
| Marcelo Carvalho De Assis Filho | 2210353 |
| Luis Eduardo De Paula Albuquerque | 2323230 |
| Francisca Kellory Meneses Mauricio | 2623858 |
| Victor Sucupira Soares | 1410777 |
| Vinicius Alexander Bezerra Oliveira | 2220298 |

## Status

| Etapa | Situação |
| --- | --- |
| Tela de título, menu principal e opções | ✅ Concluído |
| Introdução no acervo da UNIFOR (quadros 1–6) | ✅ Narração pronta; falta a arte dos quadros |
| Movimentação da Iracema (andar, pular, agachar, lança) | ✅ Concluído |
| Fase 1 — A Mata (quadros 7–16 + Onça da Mata) | ✅ Jogável; diálogos da Onça provisórios |
| Fases 2 a 5 e conclusão | ⏳ A fazer |

## Como abrir o projeto

1. Instale o **Unity Hub** e a mesma versão do Unity usada pelo grupo. A versão está em `ProjectSettings/ProjectVersion.txt`.
2. Clone o repositório:
   ```bash
   git clone <url-do-repositorio>
   ```
3. No Unity Hub, clique em **Add → Add project from disk** e selecione a pasta do repositório.
4. A primeira abertura demora alguns minutos enquanto o Unity importa os arquivos.
5. Abra a cena **Assets/Iracema/Scenes/Titulo** e aperte **Play**.

> Não use o menu **Iracema → Gerar Telas Iniciais**: ele recria as cenas do zero e apaga os ajustes feitos à mão.
> (Ele não mexe mais na `Fase1_Mata` se a cena já existir.)

### Gerar / atualizar a Fase 1

Menu **Iracema → Gerar Fase 1 (Mata)**. Ele remonta a cena `Fase1_Mata` **mantendo o objeto `Player`
(a Iracema com `IracemaController` e o Animator) e a câmera**, e recria o resto: cenário, inimigos, HUD,
diálogo e pausa. Também acrescenta o estado `Arco_Iracema` ao `Player.controller` e coloca o pivô nos pés
dos quadros `hit_damage`, `death` e `attack_bow`. Ajustes feitos à mão no cenário se perdem se rodar de novo.

## Controles

| Ação | Teclado | Controle |
| --- | --- | --- |
| Navegar | Setas / WASD | Direcional / analógico |
| Ajustar valor | ← → | ← → |
| Confirmar | Enter / Espaço / Z | A / Start |
| Voltar | Esc / Backspace / X | B |

O mouse também funciona nos menus.

### Na fase

| Ação | Teclado | Controle |
| --- | --- | --- |
| Andar | ← → / A D | Analógico / direcional |
| Pular | Espaço / Z | A |
| Agachar | ↓ / S | ↓ |
| Lança | J / C | X |
| Subarma (arco; gasta Seiva) | K / L | Y |
| Pausa | Esc / P / Enter | Start |
| Na pausa: sair para o menu | Q / Backspace | Select |
| Avançar diálogo | Enter / Espaço / Z | A |

## Fase 1 — A Mata

Percurso linear seguindo o storyboard:

| Quadro | Trecho |
| --- | --- |
| 7 | Entrada da mata (dicas de controle) |
| 8 | Movimentação: buraco e degrau |
| 9–10 | Primeiras cobras; golpe de lança |
| 11 | Área vertical com plataformas (caju e conchas no alto) |
| 12 | Fogueiras e planta sagrada que liberam Seiva |
| 13 | Arco e flecha |
| 14 | Cobra cuspideira no alto: use o arco |
| 15 | Espinhos, plataformas e várias cobras |
| — | Arena da **Onça da Mata**: diálogo, luta e fúria abaixo de 50% da vida |
| 16 | Saída da mata, visão do rio → fim da fase |

Recursos pedidos no GDD e onde estão:

- **Máquina de estados** dos inimigos: `Scripts/Gameplay/Enemies` (Parado → Patrulha → Alerta → Ataque → Recuperando).
- **Grafo + A\*** para a onça perseguir a jogadora entre plataformas: `LevelGraph.cs` (nós e arestas aparecem como *gizmos* na cena).
- **Pilha de subarmas** (a última coletada fica equipada): `RunState.cs`.
- **Física e matemática**: flecha em linha reta, veneno e bote da onça em arco parabólico (`Ballistics` em `Combat.cs`), colisões por camadas (`Layers.cs`).

Checkpoints (tochas) salvam Seiva, conchas e subarmas. Ao cair num buraco a Iracema perde 2 de vida e volta ao checkpoint.
Ao morrer, volta com a vida cheia.

> As falas da Onça (`Fase1Builder.cs` → `BuildArena`) são provisórias, escritas a partir do resumo do GDD.
> Troquem pelas do **Documento de Narrativas** no componente *BossArena* da cena.

## Fluxo das telas

```
Titulo → MenuPrincipal ─┬─ Novo Jogo → Introducao → Fase1_Mata
                        ├─ Carregar Jogo → última fase salva
                        ├─ Opções (volumes, tela cheia, legendas)
                        └─ Sair
```

## Estrutura

```
Assets/Iracema/
  Art/UI/          fundos, botões e elementos de interface
  Fonts/           Pixelify Sans (licença OFL)
  Resources/Iracema/Audio/   sons de interface e música
  Scenes/          Titulo, MenuPrincipal, Introducao, Fase1_Mata
  Scripts/Core/    configurações, áudio, transições, save, entrada
  Scripts/UI/      componentes de menu
  Scripts/Screens/ lógica de cada tela
  Scripts/Player/  IracemaController (movimento) e IracemaCombat (vida, lança, arco)
  Scripts/Gameplay/ inimigos, grafo, projéteis, coletáveis, zonas, HUD, câmera
  Art/Fase1/       tiles, fundos, vegetação, itens e inimigos da Mata (do Drive) + sprites pequenos gerados
  Editor/          ferramentas do Editor (menu "Iracema")
Assets/Sprites/    sprites e animações da Iracema (Animator "Player.controller")
```

## Tecnologias

- **Unity 6** (2D) com C#
- UI do Unity (Canvas, *Canvas Scaler*, sprites *9-slice*)
- Compatível com o *Input System* novo e com o *Input Manager* antigo
- Git + GitHub para versionamento

## Documentação

Os documentos de design ficam com o grupo:

- **GDD:** mecânicas, sistemas e escopo
- **Documento de Narrativas:** enredo, personagens e diálogos
- **Storyboard:** sequência visual em 60 quadros

## Boas práticas do grupo

- Faça `git pull` antes de abrir o Unity e commit antes de fechar.
- Combinem quem edita cada cena: o Unity não junta bem mudanças feitas na mesma cena por duas pessoas.
- Sempre envie os arquivos `.meta` junto com os arquivos que eles acompanham.

## Créditos

- Obra original: *Iracema: lenda do Ceará*, José de Alencar (1865).
- Fonte: [Pixelify Sans](https://github.com/eifetx/Pixelify-Sans), SIL Open Font License 1.1.
- Código e preparação da arte das telas iniciais feitos com apoio de IA (Claude), a partir dos documentos e das imagens do grupo.
