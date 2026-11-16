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
| Fase 1 — A Mata (começo, meio e fim + Onça da Mata) | ✅ Jogável; diálogos da Onça provisórios |
| Fase 2 — O Rio | ⏳ Cartela provisória (o fim da Fase 1 já leva até ela) |
| Fases 3 a 5 e conclusão | ⏳ A fazer |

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
| Correr | Toque duplo na direção (ou Shift) e segure | Toque duplo no direcional |
| Pular (segure para ir mais alto) | Espaço / Z | A |
| Agachar | ↓ / S | ↓ |
| Lança | J / W / C | X |
| Subarma equipada (gasta Seiva) | K / L | Y |
| Trocar de subarma | Tab (próxima) / 1, 2, 3 (direto) | RB / LB |
| Pausa | Esc / P / Enter | Start |
| Na pausa: sair para o menu | Q / Backspace | Select |
| Avançar diálogo | Enter / Espaço / Z | A |

## Fase 1 — A Mata

Percurso de ~150 m em três partes. Cada parte ensina e cobra uma mecânica:

| Parte | Trecho (m) | O que tem |
| --- | --- | --- |
| Começo | 0–49 | Andar, pular o buraco, golpe de lança em duas cobras, **paredão que só sobe segurando o pulo**, fogueiras de Seiva e o arco |
| Meio | 49–104 | Cobra cuspideira no alto (arco), **buraco largo de 3 m (segure o pulo ou corra)**, espinhos com plataformas, faca de pedra, subida com cobra e conchas no alto |
| Fim | 104–153 | Caju e Seiva para se preparar, tocha no baú, arena da **Onça da Mata** (diálogo, luta, fúria abaixo de 50%) e saída para a **Fase 2** |

Quatro checkpoints (tochas): 24, 50, 71 e 106 m. Medidas usadas no desenho: pulo normal ~2 m de altura e ~2,6 m de distância; segurando, ~2,7 m de altura; correndo, ~4,5 m de distância.

Recursos pedidos no GDD e onde estão:

- **Máquina de estados** dos inimigos: `Scripts/Gameplay/Enemies` (Parado → Patrulha → Alerta → Ataque → Recuperando).
- **Grafo + A\*** para a onça perseguir a jogadora entre plataformas: `LevelGraph.cs` (nós e arestas aparecem como *gizmos* na cena).
- **Pilha de subarmas** (a última coletada fica equipada): `RunState.cs`. O inventário troca de arma levando a escolhida para o topo da pilha (`RunState.Select` / `Cycle`); o HUD mostra os três espaços embaixo da arma equipada.
- **Subarmas**: arco (1 Seiva, flecha reta, dano 2), faca (2 Seiva, arremesso curto girando, dano 3) e tocha (2 Seiva, arco parabólico que vira fogo no chão por 2,6 s e queima quem estiver nele). Código em `IracemaCombat.Launch` e `Fogo.cs`.
- **Física e matemática**: flecha em linha reta, veneno e bote da onça em arco parabólico (`Ballistics` em `Combat.cs`), colisões por camadas (`Layers.cs`).

Checkpoints (tochas) salvam Seiva, conchas e subarmas. Ao cair num buraco a Iracema perde 2 de vida e volta ao checkpoint.
A tela pisca vermelha ao levar dano e os corações piscam com 3 de vida ou menos. Ao morrer aparece a tela **IRACEMA CAIU**: Enter volta à última tocha com a vida cheia, Esc vai ao menu.

> As falas da Onça (`Fase1Builder.cs` → `BuildArena`) são provisórias, escritas a partir do resumo do GDD.
> Troquem pelas do **Documento de Narrativas** no componente *BossArena* da cena.

## Fase 2 — O Rio (em andamento)

Menu **Iracema → Gerar Fase 2 (Rio)** recria a cena `Fase2_Rio` do zero. O roteiro fica em `Scripts/Rio/RioDirector.cs`
e a arte em `Art/Fase2` (quadros e fundos do Drive; pedras, troncos e coletáveis reaproveitados da Fase 1).

| Trecho | O que tem |
| --- | --- |
| Abertura | Quadros 00, 17, 17_1 a 17_4 |
| Corredeiras (vista de cima) | Canoa desviando de pedras e troncos, sem combate (`RioTopo.cs`); termina no quadro 17_5 |
| A Criatura | Criatura do Rio (vaivém ondulado, fala no 1º golpe); pausa na margem, quadros 21_1 a 21_3 |
| Águas fundas | Redemoinhos e peixes; redemoinho gigante, quadros 22 a 23_5 (Espírito do Rio) |
| O Jacaré | Jacaré Gigante (fala no 1º golpe); templo e amuleto, quadros 24_1 a 24_3 |
| O Guardião | Grande Espírito do Rio (chefe); final, quadros 24_7 a 25_2 |

No barco: ↑ ↓ ← → / WASD conduzem, J / C / Espaço / Z arremessam a lança, K usa a subarma (o amuleto deixa
intangível). Para testar, o `RioDirector` tem **Start Act** (começar num trecho) e **Skip Story** (pular quadros).

> A fazer: trecho de plataforma pulando de pedra em pedra depois que a canoa se parte (quadros 18 a 20).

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
