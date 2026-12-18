---
name: outsystems-flow-organize
description: >-
  Reposiciona os nós de actions do OutSystems 11 — server actions, client
  actions e screen actions (Reactive/Mobile e Traditional Web) — no canvas do
  Service Studio sem alterar lógica, conectores ou expressões. Use quando o
  usuário pedir para organizar, arrumar, alinhar ou corrigir o layout de um
  fluxo, action ou diagrama OutSystems, ou quando nós ficarem sobrepostos e
  setas cruzadas depois de uma edição via Model API. Exige a skill
  servicestudio-mcp-oml e o módulo aberto. Não publica.
---

# Organizar fluxo OutSystems

Reposiciona o grafo. Não muda `Target`, `TrueTarget`, `FalseTarget`, `CycleTarget`, condições, expressões, nós nem dados.

Leia e siga `servicestudio-mcp-oml` antes de escrever. Esta skill só acrescenta o passe de layout.

## Escopo

Cobre, com a **mesma** lambda (muda só a linha `var act = ...` no topo):

| Action | Como apontar |
|---|---|
| Server action global | `var act = eSpace.ServerActions.Named("MinhaServerAction");` |
| Client action global | `var act = eSpace.ClientActions.Named("MinhaClientAction");` |
| Screen action Reactive/Mobile (tela) | `var act = eSpace.MobileFlows.SelectMany(f => f.Nodes).OfType<OutSystems.Model.UI.Mobile.IMobileScreen>().First(s => s.Name == "MinhaTela").ScreenActions.Named("MinhaAction");` |
| Screen action Reactive/Mobile (bloco) | `var act = eSpace.MobileFlows.SelectMany(f => f.Nodes).OfType<OutSystems.Model.UI.Mobile.IMobileBlock>().First(b => b.Name == "MeuBloco").ScreenActions.Named("MinhaAction");` |
| Screen action Traditional Web (tela) | `var act = eSpace.WebFlows.SelectMany(f => f.Nodes).OfType<OutSystems.Model.UI.Web.IWebScreen>().First(s => s.Name == "MinhaTela").ScreenActions.Named("MinhaAction");` |
| Screen action Traditional Web (bloco) | `var act = eSpace.WebFlows.SelectMany(f => f.GetAllDescendantsOfType<OutSystems.Model.UI.Web.IWebBlock>()).First(b => b.Name == "MeuBloco").ScreenActions.Named("MinhaAction");` |

Todas as quatro famílias retornadas têm `.Nodes` (`IEnumerable<IActionNode>`) e `.Name`; por isso o resto da lambda é idêntico. Detalhes que importam:

- Em módulo Reactive (inclusive Reactive Web), a tela/bloco são `OutSystems.Model.UI.Mobile.IMobileScreen` / `IMobileBlock` (nomes da Model API, mesmo sem ser mobile).
- **Nunca** use `screen.ClientActions` em Reactive/Mobile (a getter derruba o runner); use `screen.ScreenActions`.
- A screen action Traditional é `OutSystems.Model.UI.Web.IScreenAction`, que **não** herda `Logic.IAction`; por isso a lambda não recebe a action por parâmetro tipado — o topo extrai `.Nodes` e `.Name` e o algoritmo trabalha só com os nós.
- **Uma action por chamada** de `applyModelApiCode`. Para várias, rode uma chamada por action (o exemplo reposiciona uma).
- **Fora do escopo:** data actions de bloco (`IMobileBlock.DataActions`), `Preparation` de tela Traditional e fluxos que não são action flows (BPT, UI flows). Não passe esses objetos para esta lambda.

## Quando usar o passe completo

Rode o passe em [examples/LayoutActionFlow.cs](examples/LayoutActionFlow.cs) quando:

- o usuário pediu o layout, a organização ou o alinhamento do fluxo;
- a action foi criada nesta tarefa e os nós ainda não têm posição.

O pedido explícito de layout substitui a regra de preservar o desenho do desenvolvedor.

## Quando não usar o passe completo

Se você só encaixou um nó num fluxo já desenhado e o usuário não pediu para reorganizar, desça uma linha e ocupe o espaço. Não rode o passe completo. Não chame `ArrangeAllNodes()` no lugar do passe: ele não posiciona nó ligado à mão.

## Grid

Célula **2160 × 2300**, origem **(3200, 800)**. Os valores ficam nas constantes `CW`, `CH`, `X0`, `Y0` no topo da lambda. A largura de cada coluna pode crescer por causa de comentários (ver abaixo); a altura não.

O passo vertical é **um só para o fluxo inteiro** e nunca é ajustado nó a nó. `CH = 2300` é o mínimo para o rótulo do conector ("False", "True") aparecer inteiro mesmo quando o nó de baixo tem rótulo de 2 linhas. Abaixo disso o Service Studio abrevia para "Fal…". Valores que já falharam: 1371, 1543, 1620 e 2000. Não volte para eles.

- **Coluna principal (spine):** o fluxo desce reto na coluna 0. Em cada If, Switch ou nó com várias saídas, desce o filho em que os outros ramos se reúnem; se não houver, desce o filho com o caminho mais longo. Os demais vão para as colunas +1, +2… na linha de baixo. O ramo que desce não depende de ser True ou False.
- **For Each:** `CycleTarget` uma coluna à direita, na mesma linha. `Target` (saída) desce.
- **Linha:** caminho mais longo a partir do Start. O nó de junção fica abaixo do ramo mais fundo, na coluna do predecessor da coluna principal.
- Aresta de volta (DFS: destino ainda na pilha) não entra na profundidade. Sem isso o loop empurra o fluxo para fora do canvas.
- Célula ocupada: empurre uma coluna à direita.
- Cada exception handler começa duas colunas à direita do que já foi colocado.
- **Comentário ligado a um nó:** fica na **linha do nó a que está ligado**. Nunca à esquerda, nunca abaixo do último nó do fluxo.
- Os comentários **não alargam as colunas do fluxo**. A largura da coluna é sempre `CW`; os comentários vivem numa faixa própria à direita da última coluna.
- Comentário solto e nó fora do alcance: coluna de margem à direita de tudo. Nunca `(0, 0)`.

Antes de gravar, exija célula única por nó e nenhuma aresta para frente apontando para cima. Se falhar, lance `LAYOUT-CHECK` e não grave.

### Comentários

`(HorizontalPosition, VerticalPosition)` do comentário é a borda **esquerda** e o centro **vertical** da caixa, que cresce para a direita. A Model API não expõe largura nem altura; a lambda estima a **largura** pela maior linha do texto (`maior linha × 24 + 320`, presa entre 1600 e 6600) e a **altura** pelo número de linhas (`linhas × 700`).

**Comentário largo é requebrado em linhas de 75 caracteres no máximo** (`WRAP = 75`), quebrando nos espaços. A maior linha e o número de linhas usados acima saem sempre do texto **já requebrado** — um comentário de 168 caracteres numa linha deixa de virar uma caixa de 4352 px e passa a ~3 linhas de ~56 caracteres (~1664 px). Uma palavra isolada maior que 75 caracteres não é cortada.

São duas regras, e nesta ordem:

1. **Linha do nó ligado.** A `VerticalPosition` do comentário é exatamente a do nó a que ele está conectado — sem deslocamento, sem empilhamento. O comentário **nunca** desce além do último nó do fluxo. Empilhar comentários abaixo da linha ligada (ou "empurrar" o próximo para não sobrepor) é o defeito a evitar: gera comentários a 27 e 49 linhas de distância do nó, no vazio.
2. **Coluna própria só com sobreposição em Y.** Todos os comentários começam na mesma coluna, `colX[maxC] + CW + RIGHT_LEG` (1400 depois da última coluna do fluxo). Uma coluna nova abre **somente** quando dois comentários realmente se sobrepõem na vertical — ou seja, quando a distância entre os centros é menor que `altura(j)/2 + CMGAP + altura(k)/2` com `CMGAP = 700`.

   Uma coluna por comentário, sempre, **não** é a regra: ela espalharia caixas que não colidem e afastaria o desenho. Comentários em linhas bem separadas ficam todos na mesma coluna, um abaixo do outro na linha do seu próprio nó.

Ordem de escrita: os comentários são ordenados pela `Y` do nó ligado antes de qualquer cálculo, para que a lista nunca fique fora de ordem.

## Procedimento

1. `startOmlEditSession` no módulo aberto.
2. Copie a lambda de [examples/LayoutActionFlow.cs](examples/LayoutActionFlow.cs). Troque **só** a linha `var act = ...` pela action pedida (tabela do Escopo) — o resto da lambda não muda entre server, client e screen action. Uma chamada por action.
3. `imports`: `OutSystems.Model`, `OutSystems.Model.Logic`, `OutSystems.Model.Logic.Nodes`. Sem `System.Linq`.
4. A lambda termina em `}` e nada depois. Sem `eSpace.Save`.
5. Se `errors` não for 0, não faça merge.
6. Probe (throw, não grava): use [examples/ProbeLayout.cs](examples/ProbeLayout.cs) com a mesma linha `var act = ...`. Ele conta nós e posições distintas (têm de ser iguais) e confirma que cada comentário tem a **mesma `VerticalPosition` do nó a que está ligado** (regra 1), X maior que o dele e nenhum comentário com Y maior que o último nó do fluxo.
7. `omlMerge` com o `mutatedOmlPath`. Confirme `merged: true`. Não publique.
8. Releia as posições. `endOmlEditSession` pode dizer `discardedChanges: true` com o merge já aplicado.
9. Diga para fechar e abrir a action se ela já estava no canvas.

Na primeira ferramenta de escrita da conversa, avise que é Beta Feature e passe https://www.outsystems.com/legal/beta-features-agreement.

## Compatibilidade com o sandbox (MCP contract 6)

O exemplo segue o sandbox restrito de `servicestudio-mcp-oml` § 1.1: só `foreach`, sem `for`/`while`/`do`, sem funções locais, sem lambdas em variável, sem recursão, sem arrays dimensionados nem tipos anônimos. Ao adaptar o topo (`var act = ...`) ou o probe, **não introduza** esses construtos; linhas estáticas (`Math.*`, `string.Format`, `Enumerable.Range`) também são rejeitadas — use operadores/ternário, interpolação e LINQ. Se o sidecar rejeitar, o `restrictionErrors` aponta linha e coluna. (Em MCP anterior ao contrato 6, sem essa segunda checagem, o mesmo código funciona.)

## O que já quebrou

- Passo vertical pequeno corta o rótulo do conector ("Fal…"). Aumentar 5% ou 10% não resolve. Use o `CH` do exemplo para todas as linhas.
- Comentário na mesma X do nó cobre o nó: a posição é a borda esquerda da caixa.
- Alargar a coluna inteira pelo maior comentário afasta todos os ramos (a coluna 1 foi para X≈17700 num fluxo real de 41 nós). Comentário não altera a largura da coluna: ele usa a faixa à direita.
- O canvas pode ficar vazio na captura logo após o `omlMerge`. Feche e abra a action antes de avaliar.
- `IActionNode` não tem `Name`. Use `GetType().Name`.
- Não apague nós dentro de `foreach` em `action.Nodes`.
- Não recomece outra edit session se a resposta for "already started".
- `screen.ClientActions` (Reactive/Mobile) derruba o runner: use `screen.ScreenActions`.
- Screen action Traditional é `OutSystems.Model.UI.Web.IScreenAction` e **não** é `Logic.IAction`; não tente passar essa action para um helper tipado em `IAction`/`IServerAction`.
- A linha `var act = ...` precisa bater com o tipo de módulo: Reactive/Mobile usa `eSpace.MobileFlows` + `IMobileScreen`/`IMobileBlock`; Traditional usa `eSpace.WebFlows` + `IWebScreen`/`IWebBlock`. Ação de tela não sai de `eSpace.ClientActions`/`eSpace.ServerActions`.
- Não inclua duas actions na mesma lambda: uma chamada por action.
