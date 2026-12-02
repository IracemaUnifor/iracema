# Fase 4: O Litoral (design)

Data: 01/12/2026 · Branch: `feat/fase4-litoral`

## Objetivo

Criar a cena jogável `Fase4_Litoral`, gerada pelo menu **Iracema > Gerar Fase 4 (Litoral)**, no mesmo padrão das
Fases 3 e 5: mesma Iracema, HUD, câmera, checkpoints, coletáveis, zonas de história e arena de chefe. A fase cobre
os quadros 35 a 43 do Storyboard e liga o fim da Fase 3 ao começo da Fase 5.

Fontes (Drive do grupo, pasta *Joguinho iracema / Documentos*):

- **Documento de Narrativas**, seções 5 (enredo da Fase 4), 7 (Fantasma das Dunas) e 9 (textos do Litoral).
- **Storyboard**, quadros 35 a 43.
- **GDD**, seção 4 (ventos e dunas no litoral).

Sentido narrativo: a saudade de Martim, ligada ao mar. Iracema aprende a **atravessar em vez de enfrentar** (amuleto).
Paleta: areia clara, mar azul, céu lilás que escurece para azul profundo, brilhos fantasmagóricos em ciano e branco.

## Critério de pronto

1. O menu gera a cena sem erro e a coloca no Build.
2. A fase dá para jogar do começo ao fim: começa na areia e termina levando para `Fase5_Lagoa`.
3. Os checkpoints salvam a `Fase4_Litoral` e "Carregar Jogo" volta para ela.
4. O chefe tem barra de vida, 3 fases, falas do Documento de Narrativas e reinicia direito ao morrer na arena.
5. Funciona nas 3 dificuldades (a escala de vida e de bichos é automática via `EnemyBase`/`Dificuldade`).
6. Música `musica_fase4` na fase e `musica_chefe` na arena (já configuradas em `Music.ForScene`).

## Estrutura da fase (~225 m)

| Trecho | x (m) | Quadro | Conteúdo |
| --- | --- | --- | --- |
| A. As dunas | 0–45 | 35 | Areia em degraus, coqueiros, caranguejos, cocos/barris com Seiva, checkpoint |
| B. O vento | 45–95 | 36–37 | Rajadas contra a Iracema (anda mais devagar, pulo desvia), vãos entre dunas, areia que cede, gaivotas em rasante, checkpoint |
| C. As vozes | 95–125 | 38, 40 | Narração do q38 e primeiro fantasma saindo da areia (fala 1). Baú com o amuleto (fala do q40) e corredor baixo varrido pela onda de areia: só passa com o amuleto ou o dash. Checkpoint |
| D. O cais | 125–165 | 41 | Plataformas de madeira sobre o mar (cair na água: −2 de vida e volta ao checkpoint), vento, fantasmas, gaivotas, checkpoint |
| E. A noite | 165–185 | 42 | `Anoitecer` escurece céu e luz; baú com a tocha; só tochas e o brilho dos fantasmas iluminam. Checkpoint antes da arena |
| F. Arena | 185–210 | 38–39 | Chefe **Fantasma das Dunas** |
| G. A última duna | 210–225 | 43 | Subida final, fala do q43 e saída para a Fase 5 |

Os dois documentos divergem na ordem: o Storyboard põe os fantasmas no meio (q38–39, depois amuleto, cais e noite) e
a Narrativa diz que depois da derrota a lagoa aparece. Esta estrutura atende os dois: o primeiro fantasma surge no
meio (q38) e a luta com o chefe (coro do q39) fica no fim, logo antes da última duna (q43).

## Textos (do Documento de Narrativas, sem inventar)

- **Título da fase:** `FASE 4 — O LITORAL`. Subtítulo (q35): "As dunas mudam de lugar a cada noite. Aqui, nem o chão é fiel."
- **Trecho C (q38):** Narrador: "Entre as areias, vozes que não eram do vento chamavam seu nome."
  Fantasma das Dunas: "Foi entre areias como estas que nasceu seu filho, enquanto o pai estava longe."
- **Trecho C, amuleto (q40):** Iracema: "Que o amuleto me deixe passar como a água passa entre as pedras."
- **Arena, antes da luta (`before`):** Fantasma das Dunas: "Você o chamou Moacir, o filho do sofrimento. E quem veio
  vê-lo primeiro foi Caubi, seu irmão, que não guardou rancor."
- **Arena, fase 2 do chefe (`halfLines`, quando o coro é chamado):** Fantasmas, em coro: "A tristeza tirou sua força,
  dia após dia..." · Iracema: "Moacir... meu filho é a parte de mim que vai atravessar o mar."
- **Vitória (dica em tela):** "OS FANTASMAS SE DESFAZEM EM AREIA. SUBA A ÚLTIMA DUNA."
- **Trecho G (q43):** Iracema: "Lá está. A lagoa. Tão calma que parece esperar por mim."
- **Dicas de mecânica** (barra de dica, estilo das outras fases): vento, amuleto (K), cais, tocha.

## Código novo

Pasta `Assets/Iracema/Scripts/Litoral/`, no molde de `Scripts/Sertao/`.

### `Fantasma.cs` (fantasma comum) : `EnemyBase`

- **Escondido:** só um montinho de areia tremulando; não causa dano e não pode ser atingido.
- **Alerta:** quando a Iracema chega a ~4 m, mostra o "!" e se ergue da areia (~0,5 s).
- **Ataque:** flutua até ela em vaivém ondulado (seno vertical), atravessando chão e plataformas (sem colisão com o
  terreno). Encostar causa 1 de dano.
- 2 de vida, translúcido, com uma `Light2D` ciano fraca (é o que ilumina o trecho E).
- Ao morrer se desfaz em areia (partículas de poeira tingidas).
- Usado pela fase e como `minionTemplate` do chefe.

### `FantasmaDasDunas.cs` (chefe) : `ChefeDoRio`

Mesma base do `EspiritoDoSertao` (barra de vida, fases por vida em 2/3 e 1/3, `halfLines`, lacaios, reset na arena).
50 de vida na Guerreira Lendária (a dificuldade reduz sozinha).

- **Fase 1:** afunda na areia e ressurge sob a Iracema (montinho de areia avisa ~0,8 s antes); joga rajada de areia
  em leque de 3. Depois de cada ataque fica parado perto do chão, ao alcance da lança.
- **Fase 2:** + chama 2 fantasmas comuns da areia (o coro) e fala as `halfLines`.
- **Fase 3:** + onda de areia que varre a arena (`OndaDeAreia`); escapa pulando, com o dash ou com o amuleto. Tudo um
  pouco mais rápido.
- Ao morrer, os fantasmas que ele chamou também se desfazem.

### `OndaDeAreia.cs`

Faixa de areia que varre um corredor de um lado a outro: aviso (poeira se levantando na borda) → passagem → pausa.
Causa dano por contato (`Hazard`). Usada no trecho C (corredor baixo, ensina o amuleto) e pelo chefe na fase 3.

### `Editor/Fase4Builder.cs`

Molde do `Fase3Builder`: `ConfigureArt`, `Build`, um método por trecho (`BuildDunas`, `BuildVento`, `BuildVozes`,
`BuildCais`, `BuildNoite`, `BuildArena`, `BuildUltimaDuna`) e as peças locais (`Decor`, `Luz`, `CheckpointAt`,
`Story`, `Trecho`, `Subarma`, `Quebravel`, `Queda`, `Vento`, `Pier`, `Agua`, `Caranguejo`, `Gaivota`, `FantasmaAt`).
Usa `Fase1Builder` para Iracema, câmera, chão, plataformas, HUD, `Kill`, `Zone<T>` e `AddToBuild`.

## Reaproveitamento

| Mecânica | Peça existente |
| --- | --- |
| Vento contra (q36–37) | `VentoQuente` com `color` de areia |
| Areia que cede | `PlataformaQueda` (como `Queda` da Fase 3) |
| Cais e água | `Pier`/`Agua` da Fase 5 (copiados para o builder, como a Fase 3 fez com as peças dela) |
| Caranguejo | `Cobra` com o sprite do caranguejo do pacote (`tint` branco) |
| Gaivota | `Nadador` com `swoop`, como o carcará da Fase 3, com o sprite da gaivota do pacote |
| Noite (q42) | `Anoitecer` + `Light2D` global e luzes das tochas |
| Trechos e falas | `TrechoZone`, `StoryZone`, `BossArena`, `Checkpoint`, `LevelExit`, `Pickup`, `Breakable` |
| Efeitos | `Efeitos` (respingo, brilho, onda de choque, sombra) |

## Arte

**Do pacote `Assets/Sprites/Fases/litoral_sprites_unity` (sem criar nada):** coqueiros e vegetação (`03_vegetacao`),
cais, barco, barris, caixotes, baú, lanterna, tocha, caranguejo e gaivota (`04_objetos_cenario`), fundos
(`06_fundos_parallax`), ondas (`02_agua_ondas`). A prancha avisa que alguns recortes têm sobras: os que forem usados
serão conferidos antes.

**Reuso recolorido (sem criar arquivo novo):** vento (`Art/Fase3/Gerados/vento` com cor de areia), poeira/montinho de
areia e rajada de areia (`Art/Fase3/Gerados/poeira` tingida), onda de choque (`Art/Fase2/Gerados/onda_choque`).

**A criar (confirmar com o Luis antes de criar):**

1. **Tileset de areia** (`Art/Fase4/Tiles`): os mesmos 10 arquivos das Fases 3 e 5 (`chao_topo`, `chao_terra`,
   bordas, `plataforma*`, `parede_rocha`), feitos recolorindo os tiles da Fase 3 para a paleta de areia da prancha
   (assim o encaixe e a repetição continuam iguais aos que já funcionam).
2. **Fantasma comum** (`Art/Fase4/Inimigos/fantasma_00..02`): pixel art pequena (~32 px), 3 quadros flutuando,
   ciano/branco translúcido.
3. **Fantasma das Dunas** (`Art/Fase4/Inimigos/fantasma_das_dunas`): pixel art maior (~96 px), um quadro (o corpo é
   animado por código, como o Espírito do Sertão), feito de areia e luz ciano.

Os fantasmas ficam marcados como **arte provisória** no código e no README.

## Integração

- `SceneNames.Fase4`, `Music.Fase4` e a saída da Fase 3 já existem: nada a mudar.
- `Fase4Builder` adiciona a cena ao Build (`Fase1Builder.AddToBuild`).
- Checkpoints, `StoryZone` e `BossArena` salvam `SceneNames.Fase4`.
- `LevelExit` do trecho G leva a `SceneNames.Fase5`.
- `README.md`: status da Fase 4 e uma seção "Fase 4 — O Litoral" no formato das outras.

## Fora de escopo

- Quadros pintados do Storyboard como cutscenes (a Fase 3 também não usa).
- Vinheta escura nas bordas da tela no q42 (a noite usa a luz global, como a Fase 3).
- Ondas do mar que avançam pela praia, maré, areia movediça.
- Trocar a arte provisória dos fantasmas pela final.

## Teste

O Unity do projeto é 6000.6.9f1 e esta máquina só tem até 6000.6.1f1, então não dá para gerar a cena por linha de
comando daqui. Antes de entregar: conferir o C# novo contra as assinaturas reais (`EnemyBase`, `ChefeDoRio`,
`Fase1Builder`, `BossArena`, etc.).

Roteiro manual no Unity (o Luis):

1. **Iracema > Gerar Fase 4 (Litoral)** sem erro no Console; Play na `Fase4_Litoral`.
2. Trecho B: o vento deixa a Iracema mais lenta e desvia o pulo; dá para passar esperando a calmaria.
3. Trecho C: o fantasma sai da areia e fala; sem o amuleto a onda acerta; com o amuleto (K) ou o dash, passa.
4. Trecho D: cair no mar tira 2 de vida e volta ao checkpoint.
5. Trecho E: a noite escurece e os fantasmas brilham.
6. Arena: falas antes da luta, coro na fase 2, onda na fase 3; morrer na arena reinicia a luta; vencer abre o portão.
7. Trecho G: fala do q43 e a saída carrega a `Fase5_Lagoa`.
8. Repetir rápido na dificuldade Estudante (menos bichos, chefe com menos vida).
9. Fim da Fase 3 leva à Fase 4; "Carregar Jogo" depois de um checkpoint volta à Fase 4.

## Riscos

- Versão do Unity: quem gerar a cena precisa da 6000.6.9f1 (a do projeto).
- Cenas geradas: rodar o menu de novo recria a cena e apaga ajustes feitos à mão (como nas outras fases).
- Recortes automáticos do pacote do litoral podem ter bordas sobrando.
