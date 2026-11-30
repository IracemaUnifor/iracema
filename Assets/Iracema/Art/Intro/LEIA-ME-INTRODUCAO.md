# Introdução — artes dos quadros

As artes da introdução ficam em `Assets/Iracema/Resources/Iracema/Intro/`. A `IntroCutscene`
carrega cada uma pelo nome, e o `IntroArtImporter` importa como Sprite (filtro Bilinear, sem
compressão). Para trocar uma arte, salve a nova **por cima, com o mesmo nome**. Não precisa
mexer na cena.

Sequência (GDD, Introdução em seis quadros, com o quadro 5 dividido em dois):

| Arquivo | Quadro do storyboard | Arte original |
| --- | --- | --- |
| `quadro_1.png` | 1. Visão geral da UNIFOR | Campus Unifor (a caixa de texto embutida foi apagada) |
| `quadro_2.png` | 2. Protagonista caminhando pelo acervo | Protagonista caminhando pela Galeria de Arte |
| `quadro_3.png` | 3. Sala ampla com a pintura em destaque | Pintura Iracema na Galeria de Arte |
| `quadro_4.png` | 4. Aproximação da pintura | Protagonista admirando a pintura de Iracema |
| `quadro_5.png` | 5. A pintura abre a passagem | Portal se abrindo |
| `quadro_5b.png` | 5. (continuação) A mata invade a sala e Yara se transforma | Portal se abrindo e fundindo com a mata |
| `quadro_6.png` | 6. Transição para a Mata, já como Iracema | Protagonista na mata |

## Regras para novas artes

- Formato 16:9. As atuais têm 1376×768.
- **Não coloque texto na imagem.** O jogo escreve a narração numa caixa abaixo da arte. A
  moldura decorativa pode ficar.
- O jogo aplica um zoom lento de 2%. Não encoste nada importante nas bordas.
- Mantenha a Yara igual em todos os quadros: cabelo escuro trançado, jaqueta verde, calça
  escura e mochila marrom.

Os textos da narração ficam no componente *IntroCutscene* da cena `Introducao`. Cada painel tem
um campo `art` com o nome do arquivo. Painéis seguidos com a mesma arte trocam só o texto.
