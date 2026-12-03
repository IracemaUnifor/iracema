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

## O que tem no jogo

O jogo está completo: dá para jogar do título até a conclusão da história.

| Parte | Situação |
| --- | --- |
| Tela de título, menu principal e opções | ✅ |
| Introdução no acervo da UNIFOR (quadros 1 a 6, com arte e narração) | ✅ |
| Movimento e combate (andar, correr, pular, agachar, dash, combo de lança, 4 subarmas, nado) | ✅ |
| Fase 1 · A Mata, com a Onça da Mata | ✅ |
| Fase 2 · O Rio (canoa) e a Travessia, com a Criatura do Rio, o Jacaré Gigante e o Grande Espírito do Rio | ✅ |
| Fase 3 · O Sertão, com o Espírito do Sertão | ✅ |
| Fase 4 · O Litoral, com o Fantasma das Dunas | ✅ |
| Fase 5 · A Lagoa, com o Espírito da Lagoa | ✅ |
| Conclusão (quadros 56 a 60 e a frase final do romance) | ✅ |
| Dificuldade, pausa, inventário, save e música por fase | ✅ |

## Jogar sem o Unity

1. Baixe o `Iracema-Jogo.zip` na [Release v1.0](https://github.com/IracemaUnifor/iracema/releases/latest) e extraia a pasta inteira (Windows 10/11, 64 bits). Não abra o `.exe` de dentro do zip.
2. Abra `Iracema.exe`. Se o Windows mostrar "O Windows protegeu o computador", clique em **Mais informações** e depois em **Executar assim mesmo**.
3. No menu, escolha **Novo Jogo** e a dificuldade.

Para gerar o build: no Unity, **File → Build Profiles → Windows → Build**. Na hora de distribuir, deixe de fora a pasta `Iracema_BackUpThisFolder_ButDontShipItWithYourGame`.

## Como abrir o projeto

1. Instale o **Unity Hub** e o Unity **6000.6.9f1** (a versão fica em `ProjectSettings/ProjectVersion.txt`).
2. Clone o repositório:
   ```bash
   git clone https://github.com/IracemaUnifor/iracema.git
   ```
3. No Unity Hub, clique em **Add → Add project from disk** e selecione a pasta do repositório.
4. A primeira abertura demora alguns minutos enquanto o Unity importa os arquivos.
5. Abra a cena **Assets/Iracema/Scenes/Titulo** e aperte **Play**. Para testar uma fase direto, abra a cena dela e aperte Play.

## Controles

**Menus:** setas ou WASD navegam, ← → ajustam valores, Enter / Espaço / Z confirmam e Esc / Backspace / X voltam. O mouse também funciona.

| Ação na fase | Teclado | Controle |
| --- | --- | --- |
| Andar | ← → / A D | Analógico / direcional |
| Correr | Toque duplo na direção (ou Shift) e segure | Toque duplo no direcional (ou RT) |
| Dash para frente (~3,5 m, invulnerável durante e logo depois) | Toque em Shift; segurando, emenda na corrida | RT ou B |
| Pular (segure para ir mais alto) | Espaço / Z | A |
| Agachar | ↓ / S | ↓ |
| Lança (até 3 seguidas: estocada → cabo em arco para cima → lança para baixo, dano dobrado) | J / C / W | X |
| Subarma equipada (gasta Seiva) | K / L / E | Y |
| Trocar de subarma | Tab (próxima) ou 1, 2, 3, 4 (direto) | RB / LB |
| Pausa | Esc / P / Enter | Start |
| Avançar diálogo e quadros da história | Enter / Espaço / Z | A |
| Nadar no fundo do rio | Espaço / Z dá braçada, ↓ mergulha | A, ↓ |
| Conduzir a canoa (Fase 2) | Setas / WASD, nos 4 sentidos | Analógico |

## Mecânicas e requisitos do GDD

- **Máquina de estados** dos inimigos e chefes (`Scripts/Gameplay/Enemies`): Parado → Patrulha → Alerta → Ataque → Recuperando, mais Dano e Morto.
- **Grafo + A\*** para a Onça perseguir a jogadora entre plataformas (`Scripts/Gameplay/LevelGraph.cs`; nós e arestas aparecem como *gizmos* na cena).
- **Pilha de subarmas** (`Scripts/Gameplay/RunState.cs`): a última coletada fica equipada; o inventário leva a escolhida para o topo (`RunState.Select` / `Cycle`).
- **Subarmas:** arco (1 Seiva, flecha reta, dano 2), faca (2 Seiva, arremesso curto girando, dano 3), tocha (2 Seiva, cai em arco e o fogo queima o chão por 2,6 s) e amuleto (5 Seiva, intangível por 3 s). Código em `IracemaCombat.Launch` e `Fogo.cs`.
- **Física e matemática:** flecha em linha reta, veneno e bote da Onça em arco parabólico (`Ballistics`), vento, correnteza e plataformas que caem ou se movem; colisões por camadas (`Layers.cs`).
- **Chefes em três fases:** o padrão de ataque muda quando a vida chega a 2/3 e a 1/3. Todos avisam antes de atacar e ficam expostos depois.
- **Vida e checkpoints:** as tochas são checkpoints e guardam Seiva, conchas e subarmas. Cair num buraco ou na água custa 2 de vida e devolve à última tocha. Ao morrer aparece **IRACEMA CAIU**: Enter volta à tocha com a vida cheia, Esc vai ao menu.

## As fases

Todas as fases usam a mesma Iracema, o mesmo HUD e as mesmas peças. Cada cena é montada por um menu do Editor (veja [Ferramentas do Editor](#ferramentas-do-editor)).

### Fase 1 · A Mata

Percurso de ~150 m em três partes. Cada parte ensina e cobra uma mecânica. Checkpoints em 24, 50, 71 e 106 m.

| Parte | Trecho (m) | O que tem |
| --- | --- | --- |
| Começo | 0–49 | Andar, pular o buraco, golpe de lança em duas cobras, **paredão que só sobe segurando o pulo**, fogueiras de Seiva e o arco |
| Meio | 49–104 | Cobra cuspideira no alto (arco), **buraco largo de 3 m (segure o pulo ou corra)**, espinhos com plataformas, faca de pedra, subida com cobra e conchas no alto |
| Fim | 104–153 | Caju e Seiva para se preparar, tocha no baú, arena da **Onça da Mata** (35 de vida; diálogo, luta, fúria abaixo de 50%) e saída para a Fase 2 |

### Fase 2 · O Rio

Duas cenas:

- `Fase2_Rio`: quadros de abertura (00, 17 a 17_4) e as corredeiras vistas de cima. A canoa só desvia de pedras e troncos (`RioTopo.cs`) e o trecho termina no quadro 17_5, quando a canoa se parte.
- `Fase2_Travessia`: plataforma, como a Fase 1.

| Parte da travessia | O que tem |
| --- | --- |
| A. Pedras do rio (x 0–135) | Pedras soltas, troncos, **cardumes de piranhas** saltando alto, **jatos d'água** (borbulham antes), **barranco desmoronando** (sombra avisa), **vitórias-régias** que sobem e descem; cair na água custa 2 de vida |
| Chefe: Criatura do Rio (30) | Surge num lado da poça (acerte das plataformas rentes à água). Fase 2: jatos sob as plataformas e leque de 5. Fase 3: chama piranhas e salta mais |
| Redemoinho | Quadros 22 e 22_1 levam ao fundo do rio |
| B. Fundo do rio (x 195–272) | Nado, **correntezas** que empurram, **poraquês** que dão choque em volta, túnel com ouriços; quadros 22_2 a 23_5 e a tocha |
| C. Caverna do templo (x 295–404) | **Estalactites caindo**, **morcegos que mergulham**, cobras, pedras que cedem |
| Chefe: Jacaré Gigante (40) | Bote pelo chão; batendo na parede derruba estalactites e fica tonto. Fase 2: salto com ondas de choque (pule!). Fase 3: dois botes seguidos |
| Amuleto | Quadros 24_1 a 24_3 (K: intangível, 5 Seiva) |
| Chefe: Grande Espírito do Rio (55) | Rajada, chuva e rasante, com rastro de luz. Fase 2: gêiseres sob a Iracema. Fase 3: anéis de orbes em espiral. Fala na metade da vida; final 24_7 a 25_2 |

Scripts em `Scripts/Rio` (canoa) e `Scripts/Rio/Travessia` (plataformas, nado, inimigos e chefes).

### Fase 3 · O Sertão

`Fase3_Sertao`, quadros 26 a 34. Tileset de terra seca (`Art/Fase3/Tiles`), arte de `Assets/Sprites/Fases/sertao_sprites_unity` e fundos pintados (`Art/Fase3/Fundos`). Checkpoints em 21, 48, 81, 108 e 154 m.

| Parte | x | O que tem |
| --- | --- | --- |
| A. O planalto | -6–46 | Cactos que machucam, terreno irregular, **rajadas de vento quente** (espere a calmaria ou corra para pular) e a tocha |
| B. Os bichos do sertão | 46–80 | Arco, cascavéis e carcarás que atacam sem aviso |
| C. Os pilares | 80–106 | Colunas de pedra sobre buracos e pedra que desmorona |
| D. A gruta e a rota alta | 106–152 | Fruto escondido do sol, corações extras no alto e a faca de pedra |
| Chefe: Espírito do Sertão (45) | 152–189 | Anoitece. Redemoinho de poeira e brasas que luta com uma cascavel: redemoinho pela arena (pule) e brasas em arco. Fase 2: chuva de brasas e outra cascavel. Fase 3: anéis de brasas |
| F. O cheiro de sal | 189–214 | Amanhece e a saída leva às dunas do litoral |

Scripts em `Scripts/Sertao` (`EspiritoDoSertao`, `VentoQuente`, `Anoitecer`).

### Fase 4 · O Litoral

`Fase4_Litoral`, quadros 35 a 43: a luz vai do dia à noite, com o tileset de areia (`Art/Fase4/Tiles`), os fundos do pôr do sol (`Art/Fase4/Fundos`) e a arte de `Assets/Sprites/Fases/litoral_sprites_unity`.

| Parte | x | O que tem |
| --- | --- | --- |
| A. As dunas | 0–45 | Areia em degraus, coqueiros, caranguejos, cocos com Seiva |
| B. O vento | 45–95 | Rajadas contra a Iracema (anda devagar, pulo encurta), areia solta que cede, gaivotas |
| C. As vozes | 95–125 | O primeiro fantasma sai da areia; **amuleto** no baú; corredor baixo varrido pela **onda de areia** (amuleto ou dash) |
| D. O cais | 125–163 | Tábuas sobre o mar (cair custa 2 de vida), tábua podre, barco que vai e volta, vento e gaivotas |
| E. A noite | 163–186 | O céu escurece; tocha no baú; só as tochas e os fantasmas iluminam |
| Chefe: Fantasma das Dunas (50) | 186–211 | Afunda e ressurge embaixo da Iracema, rajadas de areia. Fase 2: chama o coro de fantasmas. Fase 3: onda de areia pela arena |
| G. A última duna | 211–232 | A lagoa ao longe e a saída para a Fase 5 |

Scripts em `Scripts/Litoral` (`Fantasma`, `FantasmaDasDunas`, `OndaDeAreia`); o vento é o `VentoQuente` do Sertão. A arte dos fantasmas (`Art/Fase4/Inimigos`) foi gerada para o protótipo e pode ser trocada mantendo os nomes dos arquivos.

### Fase 5 · A Lagoa

`Fase5_Lagoa`: noite de lua, tileset noturno (`Art/Fase5/Tiles`) e a arte de `Assets/Sprites/Fases/lagoa_sprites_unity`. Checkpoints em 28, 86 e 145 m.

| Parte | x | O que tem |
| --- | --- | --- |
| A. A margem | 0–58 | Poças com vitórias-régias, cobras, garças em rasante, piranhas, lanternas (Seiva) |
| B. O trapiche | 58–120 | Píeres, tábuas podres que afundam, jatos d'água, vitória-régia que vai e volta, vão longo (correr + dash) |
| C. A ilha dos vaga-lumes | 120–150 | Cobras cuspideiras, garças, a lembrança de Moacir |
| D. O coração da lagoa | 150–191 | Chefe final **Espírito da Lagoa** (60 de vida, no padrão do Grande Espírito do Rio) e o fim da jornada |

### Conclusão

`Conclusao`: quadros 56 a 60 com narração e a frase final do romance. Depois volta ao menu.

## Dificuldade, pausa e save

**Novo Jogo** pergunta a dificuldade (fica salva para os próximos jogos; código em `Scripts/Core/Dificuldade.cs`):

| | Estudante | Lutadora | Guerreira Lendária |
| --- | --- | --- | --- |
| Corações no começo de cada fase | 8 | 6 | 5 |
| Vida de inimigos e chefes | 50% | 75% | 100% |
| Bichos comuns na fase | ~50% | ~75% | todos |
| Intervalo de pedras caindo e jatos | 1,7× | 1,3× | 1× |

Os bichos que saem são sempre os mesmos (sorteio pela posição). Chefes e lacaios chamados por chefes nunca saem.

**Pausa (Esc / P / Start):** continuar, salvar, carregar, volume da música e dos efeitos, tela cheia e sair para o menu. Salvar guarda a fase, a Seiva e as subarmas; ao carregar, a jornada recomeça no início da fase.

**Inventário:** quatro espaços (arco, faca, tocha, amuleto), trocados com as teclas 1 a 4 ou Tab. Uma subarma que a Iracema já tem vira Seiva no baú.

## Fluxo das telas

```
Titulo → MenuPrincipal ─┬─ Novo Jogo → Introducao → Fase1_Mata → Fase2_Rio → Fase2_Travessia
                        │              → Fase3_Sertao → Fase4_Litoral → Fase5_Lagoa → Conclusao → MenuPrincipal
                        ├─ Carregar Jogo → última fase salva
                        ├─ Opções (volumes, tela cheia, legendas)
                        └─ Sair
```

## Estrutura

```
Assets/Iracema/
  Scenes/            Titulo, MenuPrincipal, Introducao, Fase1_Mata, Fase2_Rio, Fase2_Travessia,
                     Fase3_Sertao, Fase4_Litoral, Fase5_Lagoa, Conclusao
  Scripts/Core/      configurações, dificuldade, áudio e música, transições, save, entrada dos menus
  Scripts/Player/    IracemaController (movimento, dash) e IracemaCombat (vida, lança, subarmas)
  Scripts/Gameplay/  inimigos, grafo A*, projéteis, coletáveis, zonas, HUD, pausa, câmera
  Scripts/Rio/       Fase 2: canoa, corredeiras e, em Travessia/, plataformas, nado, inimigos e chefes
  Scripts/Sertao/    Fase 3: Espírito do Sertão, vento quente, anoitecer
  Scripts/Litoral/   Fase 4: fantasmas, onda de areia, Fantasma das Dunas
  Scripts/Screens/   título, menu, opções, introdução
  Scripts/UI/        componentes de menu
  Art/               arte de cada fase (Fase1 a Fase5), Intro, Conclusao e UI
  Resources/Iracema/ músicas, efeitos sonoros e ícones carregados em tempo de execução
  Editor/            ferramentas do Editor (menu "Iracema") que montam as cenas
  Fonts/             Pixelify Sans (licença OFL)
Assets/Sprites/      sprites e animações da Iracema e pacotes de arte das fases
docs/                especificações de design
```

## Ferramentas do Editor

O menu **Iracema** do Unity monta cada cena a partir do código. Cada item **recria a cena do zero**, e os ajustes feitos à mão nela se perdem.

| Menu | Cena |
| --- | --- |
| Gerar Fase 1 (Mata) | `Fase1_Mata` (mantém o objeto `Player` e a câmera) |
| Gerar Fase 2 (Rio) | `Fase2_Rio` |
| Gerar Fase 2 (Travessia) | `Fase2_Travessia` |
| Gerar Fase 3 (Sertão) | `Fase3_Sertao` |
| Gerar Fase 4 (Litoral) | `Fase4_Litoral` |
| Gerar Fase 5 (Lagoa) | `Fase5_Lagoa` |
| Gerar Conclusão | `Conclusao` |
| Atualizar animações da Iracema | estados do `Player.controller` |
| Apagar Save (teste) | apaga o progresso salvo |

> Não use **Gerar Telas Iniciais**: ele recria título e menus do zero e apaga os ajustes feitos à mão.

## Tecnologias

- **Unity 6** (6000.6.9f1), 2D com URP e luzes 2D, em C#
- UI do Unity (Canvas, *Canvas Scaler*, sprites *9-slice*)
- *Input System* novo, com suporte ao *Input Manager* antigo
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
- Código e preparação da arte feitos com apoio de IA (Claude), a partir dos documentos e das imagens do grupo.
