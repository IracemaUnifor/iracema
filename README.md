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
| Fase 1 — A Mata | 🚧 Cena provisória |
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

## Controles

| Ação | Teclado | Controle |
| --- | --- | --- |
| Navegar | Setas / WASD | Direcional / analógico |
| Ajustar valor | ← → | ← → |
| Confirmar | Enter / Espaço / Z | A / Start |
| Voltar | Esc / Backspace / X | B |

O mouse também funciona nos menus.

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
  Editor/          ferramentas do Editor (menu "Iracema")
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
