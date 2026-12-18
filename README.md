# outsystems-flow-organize

Skill de agente para reorganizar o layout de actions do OutSystems 11 no Service Studio: **server actions globais, client actions globais e screen actions** (telas e blocos Reactive/Mobile e Traditional Web). Move os nós no canvas. Não altera lógica, conectores nem expressões, e não publica o módulo.

O caminho principal desce reto (o ramo que continua o fluxo, seja True ou False); os outros ramos e o corpo do For Each vão para a direita. Passo vertical único (2300) para os rótulos dos conectores nunca serem cortados. Comentários ficam na mesma linha do nó a que estão ligados — nunca descem abaixo do último nó — e todos partem de uma única coluna à direita do fluxo, sem cobrir nós nem conectores; uma coluna nova só abre quando dois comentários se sobrepõem de fato na vertical. Exception handlers ficam em colunas separadas. Nenhum nó compartilha célula.

A mesma lambda serve para as quatro famílias de action; muda só a linha `var act = ...` no topo (server action, client action, tela/bloco Reactive/Mobile ou tela/bloco Traditional Web). Data actions de bloco e `Preparation` de tela Traditional ficam fora do escopo. Uma action por chamada.

O exemplo é compatível com o sandbox restrito do MCP contract 6 (`servicestudio-mcp-oml` § 1.1): só `foreach`, sem funções locais, `for`/`while`, lambdas em variável, recursão ou arrays dimensionados.

Depende da skill `servicestudio-mcp-oml` e de um módulo aberto no Service Studio. O contrato de uso está em [SKILL.md](SKILL.md). A lambda verificada está em [examples/LayoutActionFlow.cs](examples/LayoutActionFlow.cs); o probe de verificação em [examples/ProbeLayout.cs](examples/ProbeLayout.cs).

Para instalar no Cursor, copie esta pasta para `~/.cursor/skills/outsystems-flow-organize/`.
