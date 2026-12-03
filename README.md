# Iracema: Caminho das Águas

Jogo de ação e plataforma 2D no estilo *Classicvania*, feito em Unity para a disciplina de Computação Gráfica da Universidade de Fortaleza (UNIFOR).

O jogo é uma releitura livre do romance *Iracema* (1865), de José de Alencar. Uma estudante visita o acervo de arte da UNIFOR e, diante da pintura de Iracema, é levada para dentro da lenda. No corpo de Iracema, ela atravessa a Mata, o Rio, o Sertão e o Litoral até a Lagoa de Messejana, e cada vilão que enfrenta conta um pedaço da história da personagem.

- Baixar o jogo (Windows): [Release v1.0](https://github.com/IracemaUnifor/iracema/releases/latest)
- Vídeo da gameplay completa: [YouTube](https://www.youtube.com/watch?v=sDFhXXAd3n0)

## Equipe

| Integrante | Matrícula |
| --- | --- |
| Marcelo Carvalho De Assis Filho | 2210353 |
| Luis Eduardo De Paula Albuquerque | 2323230 |
| Francisca Kellory Meneses Mauricio | 2623858 |
| Victor Sucupira Soares | 1410777 |
| Vinicius Alexander Bezerra Oliveira | 2220298 |

## Como jogar

1. Baixe o `Iracema-Jogo.zip` na [Release v1.0](https://github.com/IracemaUnifor/iracema/releases/latest) e extraia a pasta inteira. O jogo roda no Windows 10 ou 11 (64 bits).
2. Abra o `Iracema.exe`. Se aparecer o aviso "O Windows protegeu o computador", clique em "Mais informações" e depois em "Executar assim mesmo".
3. No menu, escolha Novo Jogo e a dificuldade. Na Estudante a Iracema tem mais vida e os inimigos têm menos.

### Controles

| Ação | Tecla |
| --- | --- |
| Andar | ← → ou A D |
| Correr | Toque duas vezes na direção e segure |
| Pular | Espaço ou Z (segure para pular mais alto) |
| Agachar | ↓ ou S |
| Atacar com a lança | J (aperte até 3 vezes seguidas para o combo) |
| Dash | Shift |
| Usar a subarma | K |
| Trocar de subarma | Tab, ou as teclas 1 a 4 |
| Pausar | Esc |
| Avançar os diálogos | Enter, Espaço ou Z |

No fundo do rio, Espaço dá braçadas e ↓ mergulha. Na descida de canoa, as setas movem a canoa para os quatro lados. O jogo também aceita controle.

## A jornada

A história começa no acervo da UNIFOR e passa por cinco fases, cada uma com seu próprio cenário, obstáculos e chefe:

1. A Mata: a Iracema aprende a pular, lutar e usar as subarmas. O chefe é a Onça da Mata.
2. O Rio: uma descida de canoa pelas corredeiras e depois a travessia a pé, com um trecho nadando no fundo do rio. São três chefes: a Criatura do Rio, o Jacaré Gigante e o Grande Espírito do Rio.
3. O Sertão: vento quente, cactos e pilares sobre buracos. O chefe é o Espírito do Sertão.
4. O Litoral: dunas, vento contra, o cais sobre o mar e a chegada da noite. O chefe é o Fantasma das Dunas.
5. A Lagoa: trapiches, vitórias-régias e a ilha dos vaga-lumes. O chefe final é o Espírito da Lagoa.

Depois da Lagoa vem a conclusão, que fecha a história com a frase final do romance.

## Mecânicas e onde estão no código

| Mecânica | Onde está |
| --- | --- |
| Movimento: andar, correr, pulo mais alto segurando o botão, agachar, dash com invulnerabilidade e nado | `Scripts/Player/IracemaController.cs` |
| Combate: combo de três golpes de lança e quatro subarmas (arco, faca, tocha e amuleto) que gastam Seiva | `Scripts/Player/IracemaCombat.cs` |
| Subarmas guardadas em pilha: a última coletada fica equipada | `Scripts/Gameplay/RunState.cs` |
| Inimigos controlados por máquina de estados (parado, patrulha, alerta, ataque, recuperando) | `Scripts/Gameplay/Enemies/EnemyBase.cs` |
| A Onça persegue a Iracema entre as plataformas usando um grafo com busca A* | `Scripts/Gameplay/LevelGraph.cs` e `Enemies/Onca.cs` |
| Chefes que mudam o padrão de ataque quando a vida cai para 2/3 e para 1/3 | `Scripts/Rio/Travessia/ChefeDoRio.cs` e os chefes de cada fase |
| Física: flechas em linha reta, botes e tiros em arco parabólico, vento, correnteza e plataformas que caem ou se movem | `Scripts/Gameplay/Combat.cs`, `Scripts/Sertao`, `Scripts/Rio/Travessia` |
| Checkpoints, save, pausa e três níveis de dificuldade | `Scripts/Gameplay/World/Checkpoint.cs`, `Scripts/Core/SaveSystem.cs`, `Scripts/Core/Dificuldade.cs` |

## Como abrir o projeto no Unity

1. Instale o Unity Hub e o Unity 6000.6.9f1 (a versão fica em `ProjectSettings/ProjectVersion.txt`).
2. Clone o repositório:
   ```bash
   git clone https://github.com/IracemaUnifor/iracema.git
   ```
3. No Unity Hub, clique em Add → Add project from disk e escolha a pasta clonada. A primeira abertura demora alguns minutos.
4. Abra a cena `Assets/Iracema/Scenes/Titulo` e aperte Play. Para testar uma fase direto, abra a cena dela.

## Estrutura do projeto

```
Assets/Iracema/
  Scenes/            uma cena por tela e por fase: Titulo, MenuPrincipal, Introducao,
                     Fase1_Mata, Fase2_Rio, Fase2_Travessia, Fase3_Sertao,
                     Fase4_Litoral, Fase5_Lagoa e Conclusao
  Scripts/Player/    movimento e combate da Iracema
  Scripts/Gameplay/  inimigos, projéteis, itens, checkpoints, HUD, pausa e câmera
  Scripts/Rio/       Fase 2: canoa, nado, inimigos e chefes do rio
  Scripts/Sertao/    Fase 3: Espírito do Sertão, vento quente e anoitecer
  Scripts/Litoral/   Fase 4: fantasmas, onda de areia e Fantasma das Dunas
  Scripts/Core/      configurações, dificuldade, áudio, save e transição entre cenas
  Scripts/Screens/   título, menu, opções, introdução e conclusão
  Scripts/UI/        componentes dos menus
  Editor/            scripts que montam as cenas das fases dentro do Unity
  Art/               arte de cada fase, da introdução, da conclusão e da interface
  Resources/         músicas, efeitos sonoros e ícones
  Fonts/             Pixelify Sans
Assets/Sprites/      sprites e animações da Iracema e pacotes de arte das fases
```

## Tecnologias

Unity 6 (2D, URP com luzes 2D), C#, Input System e Git com GitHub.

## Créditos

- Obra original: *Iracema: lenda do Ceará*, José de Alencar (1865).
- Fonte: [Pixelify Sans](https://github.com/eifetx/Pixelify-Sans), licença SIL Open Font 1.1.
- Código e preparação da arte feitos com apoio de IA (Claude), a partir dos documentos e das imagens do grupo.
