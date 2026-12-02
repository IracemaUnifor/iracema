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
| Fase 3 — O Sertão | ✅ Jogável (gerada pelo menu) |
| Fase 4 — O Litoral (dunas, vento, cais, Fantasma das Dunas) | ✅ Jogável (gerada pelo menu); arte dos fantasmas provisória |
| Fase 5 — A Lagoa (margem, trapiche, ilha, Espírito da Lagoa) | ✅ Jogável (gerada pelo menu); falas provisórias |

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
| Correr | Toque duplo na direção (ou Shift) e segure | Toque duplo no direcional (ou RT) |
| Dash para frente (~3,5 m, invulnerável durante e logo depois) | Apertar Shift — segurando, emenda na corrida | RT ou B |
| Pular (segure para ir mais alto) | Espaço / Z | A |
| Agachar | ↓ / S | ↓ |
| Lança (aperte até 3x seguidas: estocada → cabo em arco para cima → lança para baixo, dano dobrado) | J / W / C | X |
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

## Fase 2 — O Rio

Duas cenas, cada uma com seu menu de geração (recriam a cena do zero):

- **Iracema → Gerar Fase 2 (Rio)** → `Fase2_Rio`: quadros de abertura (00, 17 a 17_4) e as corredeiras vistas de
  cima — a canoa só desvia de pedras e troncos (`RioTopo.cs`). Termina no quadro 17_5 (a canoa se parte).
- **Iracema → Gerar Fase 2 (Travessia)** → `Fase2_Travessia`: plataforma como a Fase 1, com a mesma Iracema e HUD.

| Parte da travessia | O que tem |
| --- | --- |
| A. Pedras do rio (x 0–135) | Pedras soltas, troncos, **cardumes de piranhas** saltando alto, **jatos d'água** (borbulham antes), **barranco desmoronando** (sombra avisa), **vitórias-régias** que sobem e descem; cair na água custa 2 de vida |
| Chefe: Criatura do Rio (30 de vida) | Surge num lado da poça (acerte das plataformas rentes à água). Fase 2: jatos sob as plataformas e leque de 5. Fase 3: chama piranhas e salta mais |
| Redemoinho | Quadros 22 e 22_1 levam ao fundo do rio |
| B. Fundo do rio (x 195–272) | Nado (Espaço / Z braçada, ↓ mergulha), **correntezas** que empurram, **poraquês** que dão choque em volta, túnel com ouriços; quadros 22_2 a 23_5 e a tocha |
| C. Caverna do templo (x 295–404) | **Estalactites caindo**, **morcegos que mergulham**, cobras, pedras que cedem |
| Chefe: Jacaré Gigante (40) | Bote pelo chão; batendo na parede derruba estalactites e fica tonto. Fase 2: salto com ondas de choque (pule!). Fase 3: dois botes seguidos |
| Amuleto | Quadros 24_1 a 24_3 (K: intangível, 5 Seiva) |
| Chefe: Grande Espírito do Rio (55) | Rajada, chuva e rasante, com rastro de luz. Fase 2: gêiseres sob a Iracema. Fase 3: anéis de orbes em espiral. Fala na metade da vida; final 24_7 a 25_2 |

As fases dos chefes mudam com a vida: até 2/3, até 1/3 e o fim.

Scripts em `Scripts/Rio` (canoa) e `Scripts/Rio/Travessia` (plataformas, nado, inimigos e chefes).
As falas dos vilões são as do Documento de Narrativas. A arte vem do Drive (`Art/Fase2`: quadros e trechos do rio);
pedras, água, canoa vista de cima, água-viva e redemoinho foram gerados.

## Fase 4 — O Litoral

**Iracema → Gerar Fase 4 (Litoral)** → `Fase4_Litoral` (recria a cena do zero). Quadros 35 a 43: a luz vai do dia
à noite, com o tileset de areia (`Art/Fase4/Tiles`), os fundos do pôr do sol (`Art/Fase4/Fundos`) e a arte de
`Assets/Sprites/Fases/litoral_sprites_unity`.

| Parte | x | O que tem |
| --- | --- | --- |
| A. As dunas | 0–45 | Areia em degraus, coqueiros, caranguejos, cocos com Seiva |
| B. O vento | 45–95 | Rajadas contra a Iracema (anda devagar, pulo encurta), areia solta que cede, gaivotas |
| C. As vozes | 95–125 | O primeiro fantasma sai da areia; **amuleto** no baú; corredor baixo varrido pela **onda de areia** (amuleto ou dash) |
| D. O cais | 125–163 | Tábuas sobre o mar (cair custa 2 de vida), tábua podre, barco que vai e volta, vento e gaivotas |
| E. A noite | 163–186 | O céu escurece; tocha no baú; só as tochas e os fantasmas iluminam |
| Chefe: Fantasma das Dunas (50) | 186–211 | Afunda e ressurge embaixo da Iracema, rajadas de areia. Fase 2: chama o coro de fantasmas (fala). Fase 3: onda de areia pela arena |
| G. A última duna | 211–232 | A lagoa ao longe e a saída para a Fase 5 |

Scripts em `Scripts/Litoral` (`Fantasma`, `FantasmaDasDunas`, `OndaDeAreia`); o vento é o `VentoQuente` do Sertão.
As falas são as do Documento de Narrativas. A arte dos fantasmas (`Art/Fase4/Inimigos`) é **provisória**, gerada para o
protótipo: troquem pela final mantendo os nomes dos arquivos.

## Fase 5 — A Lagoa

**Iracema → Gerar Fase 5 (Lagoa)** → `Fase5_Lagoa` (recria a cena do zero). Noite de lua, tileset noturno
(`Art/Fase5/Tiles`) e a arte de `Assets/Sprites/Fases/lagoa_sprites_unity`.

| Parte | x | O que tem |
| --- | --- | --- |
| A. A margem | 0–58 | Poças com vitórias-régias, cobras, garças em rasante, piranhas, lanternas (Seiva) |
| B. O trapiche | 58–120 | Píeres, tábuas podres que afundam, jatos d'água, vitória-régia que vai e volta, vão longo (correr + dash) |
| C. A ilha dos vaga-lumes | 120–150 | Cobras cuspideiras, garças, a lembrança de Moacir |
| D. O coração da lagoa | 150–191 | Chefe final **Espírito da Lagoa** (60 de vida, comportamento do Grande Espírito do Rio) e o fim da jornada |

As falas da Fase 5 (`Fase5Builder.cs`) são provisórias: troquem pelas do Documento de Narrativas.

## Dificuldade, pausa e final

**Novo Jogo** pergunta a dificuldade (fica salva para os próximos jogos; código em `Scripts/Core/Dificuldade.cs`):

| | Estudante | Lutadora | Guerreira Lendária |
| --- | --- | --- | --- |
| Corações no começo de cada fase | 8 | 6 | 5 |
| Vida de inimigos e chefes | 50% | 75% | 100% |
| Bichos comuns na fase | ~50% | ~75% | todos |
| Intervalo de pedras caindo e jatos | 1,7× | 1,3× | 1× |

Os bichos que saem são sempre os mesmos (sorteio pela posição). Chefes e lacaios chamados por chefes nunca saem.

**Pausa (Esc / P / Start):** continuar, salvar, carregar, volume da música e dos efeitos, tela cheia e sair para o menu.
Salvar guarda a fase, a Seiva e as subarmas; ao carregar, a jornada recomeça no início da fase.

**Inventário:** quatro espaços (arco, faca, tocha, amuleto) — teclas 1 a 4 ou Tab. Uma subarma que a Iracema já tem
vira Seiva no baú (nada de item repetido entre fases).

**Final:** menu **Iracema → Gerar Conclusão** cria a cena `Conclusao` (quadros 56 a 60 do Drive e a frase final do
romance). O fim da Fase 5 já leva até ela; depois volta ao menu.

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
