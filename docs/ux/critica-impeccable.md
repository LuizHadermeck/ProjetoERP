# Crítica de UX — Alas Comercial ERP (impeccable `critique`)

Method: design review only (detector not applicable, native platform — Windows Forms)

- **Alvo:** todas as telas de `AlasComercialERP/` (Login, Início/menu, Produtos, Clientes, Fornecedores, Estoque, Relatórios, Sistema)
- **Modo:** Operate (ferramenta interna de tarefa; familiaridade é virtude, estranheza sem propósito é defeito)
- **Evidência:** leitura de todo o código de UI + prints do README (`docs/images`) + renderização própria das 8 telas (Mono/WinForms em Xvfb, com dados de demonstração)
- **Data:** 2026-12-14 · estado avaliado: commit `b05a1f5`

## Design Health Score (antes das correções)

| # | Heurística | Nota | Problema principal (achados que dão o próximo ponto) |
|---|---|---|---|
| 1 | Visibilidade do status | 2 | Sucesso só por MessageBox modal; "Estoque atual" volta a 0 após movimentar (F21); módulo ativo marcado só por cor aleatória (F1, F21, F9 → 3) |
| 2 | Correspondência com o mundo real | 2 | Sem acentos ("Usuario", "Relatorios", "Preco"); grades mostram o **id** do fornecedor/cliente no lugar do nome; "HOME" em inglês (F11, F12 → 3) |
| 3 | Controle e liberdade | 2 | Sem como cancelar uma edição; Esc não fecha módulo; "X" de 23×24 px sem rótulo (F7, F14 → 3) |
| 4 | Consistência e padrões | 1 | Cor do sistema muda a cada clique; títulos de seção ora no topo, ora no rodapé; dois cabeçalhos por tela; "Relatórios" com e sem acento (F1, F2, F6, F11 → 2) |
| 5 | Prevenção de erros | 1 | **Salvar com um registro selecionado cria duplicata**; Excluir tem o mesmo peso visual de Salvar; nenhum campo validado além do nome (F3, F4, F15 → 2) |
| 6 | Reconhecer em vez de lembrar | 2 | Sem busca nas grades; campos obrigatórios não marcados; ids numéricos obrigam a lembrar quem é o fornecedor 2 (F10, F12 → 3) |
| 7 | Flexibilidade e eficiência | 1 | Nenhum atalho (Ctrl+S, Ctrl+N, F5, Esc); toda ação exige mouse (F10 → 2) |
| 8 | Estética e minimalismo | 2 | Cabeçalho duplicado; seleção ciano saturado; tela inicial com cards decorativos sem função (F2, F8, F13 → 3) |
| 9 | Recuperação de erros | 2 | Mensagens expõem `ex.Message` cru; validação em modal longe do campo (F5, F15 → 3) |
| 10 | Ajuda e documentação | 1 | Nenhuma dica contextual, tooltip ou lista de atalhos (F10, F25 → 2) |
| **Total** | | **16/40** | **Poor (40%)** |

## Design Specificity Verdict

- **Avaliação:** intercambiável com qualquer template de "admin em teal". A base (sidebar escura, cabeçalho colorido, formulário à esquerda + grade à direita) é um padrão conhecido, o que é bom no modo Operate. O problema não é a familiaridade, e sim a **estranheza sem propósito**: a cor primária é sorteada de uma lista de 10 tons a cada navegação, então a interface nunca parece a mesma duas vezes e metade dos tons sorteados deixa o texto branco ilegível.
- **Scan determinístico:** not applicable (native platform).
- **Overlay visual:** não disponível (WinForms); a verificação visual usou renderização própria via Mono + Xvfb.

## Impressão geral

A estrutura está certa e o código é organizado (tema central em `UiTema`, carregamento assíncrono, confirmação para excluir e para sair). O que quebra a experiência são três coisas: **a cor aleatória**, que destrói a consistência e o contraste; **o par Salvar/Alterar**, que permite criar duplicatas sem perceber; e **a falta de feedback não modal**, que obriga a fechar uma caixa de diálogo a cada operação. A maior oportunidade é transformar as telas de cadastro em telas de *trabalho rápido*: estado claro (novo × editando), busca, atalhos e validação no próprio campo.

## O que está funcionando

1. **Layout mestre-detalhe consistente** nas telas de cadastro (formulário à esquerda, grade à direita, ações no rodapé): depois de aprender uma tela, o usuário sabe usar as outras.
2. **Proteções importantes já existem:** confirmação antes de excluir e de fechar o sistema, bloqueio de saída maior que o saldo, e a mensagem de fornecedor em uso, que explica o problema *e* a saída.
3. **Tema centralizado em `UiTema`**, o que torna as correções globais baratas.

## Problemas prioritários

- **[F1 · P1] Cor primária sorteada a cada navegação** (`PrincipalForm.SelectThemeColor`, `CorTema.cores`).
  - *Por que importa:* a cor deixa de significar "ação/estado"; tons como `#D6CFC7`, `#E5B7B7`, `#A2C1B7` e `#99B898` com texto branco ficam entre 1,4:1 e 2,3:1 de contraste (mínimo 4,5:1). Títulos, subtítulos e botões ficam ilegíveis.
  - *Correção:* uma cor de marca fixa (teal 700 `#00796B`, 5,3:1 com branco) e um estado "ativo" fixo no menu.
  - *Comando sugerido:* `/impeccable colorize`
- **[F3 · P1] "Salvar" insere um registro novo mesmo com outro registro carregado para edição.**
  - *Por que importa:* o usuário seleciona um cliente, corrige o telefone, clica em Salvar (o botão mais natural) e cria um cliente duplicado.
  - *Correção:* estado explícito ("Novo produto" × "Editando produto #3"); Salvar só fica ativo no modo novo, Alterar/Excluir só no modo edição.
  - *Comando sugerido:* `/impeccable harden`
- **[F2 · P1] Dois cabeçalhos coloridos por tela** (barra do shell "Produtos" + cabeçalho do formulário "Cadastro de Produtos") e dois botões de fechar.
  - *Por que importa:* gasta ~160 px verticais, repete o título e divide a atenção.
  - *Correção:* quando o módulo abre dentro do shell, o cabeçalho do módulo é ocultado e o shell mostra título + subtítulo.
  - *Comando sugerido:* `/impeccable distill`
- **[F21 · P1] Após uma entrada ou saída, a tela de Estoque perde o produto selecionado e mostra "0".**
  - *Por que importa:* o usuário não vê o novo saldo e pode repetir a operação achando que falhou.
  - *Correção:* aguardar o recarregamento (`await`) antes de reselecionar; mostrar o saldo resultante no status.
  - *Comando sugerido:* `/impeccable harden`
- **[F4 · P1] Todos os botões têm o mesmo peso visual**, inclusive Excluir e Fechar.
  - *Por que importa:* não há ação principal e a ação destrutiva é indistinguível da segura.
  - *Correção:* hierarquia primário (preenchido) / secundário (contorno) / perigo (contorno vermelho).
  - *Comando sugerido:* `/impeccable polish`

## Persona red flags

- **Alex (usuário avançado):** cadastra 20 produtos seguidos e precisa de mouse para cada Novo/Salvar; não há Ctrl+S, Ctrl+N, F5 nem Esc. Para achar um cliente numa lista de 300, rola a grade: não existe busca. Cada sucesso abre um modal que precisa ser fechado.
- **Sam (acessibilidade/teclado):** texto branco sobre `#009688` em 9,5 pt fica em 3,3:1 (falha); com a cor sorteada cai para cerca de 1,5:1. A seleção ciano saturado com texto preto vibra. O "X" de fechar módulo não tem rótulo nem atalho.
- **Operador administrativo (projeto):** edita um cliente e clica em Salvar → duplicata (F3). Vê "Fornecedor: 2" na grade e precisa abrir outra tela para saber quem é (F12). Digita CPF com 10 dígitos e o sistema aceita (F15).
- **Responsável pelo estoque (projeto):** faz uma saída e a tela volta a "Selecione / 0" (F21); não vê quanto ficará no saldo antes de confirmar (F22); a grade de saldos mostra custo/venda/descrição, que não interessam a essa tarefa, e não destaca o estoque baixo (F23).

## Observações menores

- Logo "Alas Comercial / ERP" centralizado e quebrado em duas linhas, desalinhado do menu, que é alinhado à esquerda (F19).
- Ordem do menu mistura grupos: Estoque (operação) aparece depois de Relatórios (análise) (F20).
- Na tela Sistema, a descrição abre com todo o texto selecionado em azul, parecendo um bug (F28).
- "Copyright ©  2026" com espaço duplo; produto exibido como "AlasComercialERP" (F29).

## Perguntas para considerar

- O estoque deveria ser editável no cadastro de produto, se existe uma tela própria de movimentação? Editar ali apaga o rastro da movimentação.
- A tela inicial poderia responder "o que preciso fazer hoje?" (estoque baixo, vendas em aberto) em vez de descrever os módulos?
- Os relatórios precisam sair do sistema (exportar CSV/PDF) para cumprir seu papel?

## Todos os achados (29)

| ID | P | H | Onde | O quê | Correção |
|---|---|---|---|---|---|
| F1 | P1 | 4,8 | Shell / todas | Cor primária sorteada a cada navegação; contraste até 1,4:1 | Cor de marca fixa `#00796B`; estado ativo fixo no menu |
| F2 | P1 | 8,4 | Shell + módulos | Cabeçalho duplicado e dois "fechar" | Ocultar o cabeçalho do módulo quando embutido; shell mostra título e subtítulo |
| F3 | P1 | 5 | Produtos/Clientes/Fornecedores | Salvar com registro selecionado cria duplicata | Modo novo × edição; habilitar botões conforme o modo |
| F4 | P1 | 5,4 | Todas | Botões sem hierarquia; Excluir igual a Salvar | Estilos primário / secundário / perigo |
| F5 | P2 | 9,1 | Todas | Sucesso via MessageBox modal; erros com `ex.Message` cru | Barra de status não modal; mensagens de erro com orientação + detalhe técnico separado |
| F6 | P2 | 4 | Clientes/Fornecedores/Estoque | Título da seção ("Dados do Cliente") no rodapé do painel, sobrepondo o Endereço | Título no topo, campos deslocados |
| F7 | P2 | 3 | Cadastros | Não há como cancelar a edição de forma explícita | "Novo" limpa e sai do modo edição; Esc limpa a seleção; título indica o modo |
| F8 | P2 | 8 | Grades | Seleção ciano saturado com texto preto | Seleção em tint suave da cor de marca |
| F9 | P2 | 1,6 | Shell | Item ativo do menu muda de tamanho de fonte (salto de layout) | Mesmo tamanho; ativo indicado por fundo fixo |
| F10 | P2 | 7,6,10 | Todas | Sem atalhos e sem busca | Ctrl+N, Ctrl+S, F5, Ctrl+F, Esc, Ctrl+1..6; caixa de busca nas grades; tooltips com o atalho |
| F11 | P2 | 2,4 | Todas | Português sem acentos e inconsistente | Acentuação correta em todos os textos visíveis |
| F12 | P2 | 2,6 | Produtos/Estoque/Relatórios | Grade mostra id do fornecedor/cliente | Exibir o nome |
| F13 | P2 | 8 | Início | Cards decorativos não clicáveis; subtítulo acima do título | Cards viram atalhos com indicadores reais; hierarquia título → subtítulo |
| F14 | P2 | 3 | Shell | "X" de 23×24 px sem rótulo para fechar módulo | Botão maior com tooltip "Fechar módulo (Esc)" e Esc funcional |
| F15 | P2 | 5,9 | Clientes/Fornecedores/Produtos | Validação só do nome e em MessageBox | ErrorProvider no campo; CPF/CNPJ, e-mail e telefone validados e formatados |
| F16 | P2 | 6 | Cadastros | Campos obrigatórios não sinalizados | "Nome *" |
| F17 | P2 | 1 | Grades | Sem estado vazio nem contagem | Mensagem orientando o próximo passo; contagem no título |
| F18 | P2 | 8 | Grades | Colunas truncadas ("Noteboo…") com largura fixa; números alinhados à esquerda | Colunas em Fill com pesos; valores à direita |
| F19 | P3 | 4 | Shell | Logo centralizado e quebrado, desalinhado do menu | Alinhar à esquerda com o menu |
| F20 | P3 | 2 | Shell | Ordem do menu: Estoque depois de Relatórios | Produtos, Clientes, Fornecedores, Estoque, Relatórios, Sistema |
| F21 | P1 | 1,9 | Estoque | Seleção e saldo perdidos após movimentar (async sem await) | Aguardar recarga e reselecionar |
| F22 | P2 | 5 | Estoque | Sem prévia do saldo resultante; saída inválida só é barrada após o clique | Prévia "Após entrada/saída"; Saída desabilitada quando quantidade > saldo; quantidade mínima 1 |
| F23 | P2 | 8 | Estoque | Grade com colunas irrelevantes; estoque baixo não destacado | Mostrar código, produto, saldo; destacar ≤ 5 |
| F24 | P2 | 6,1 | Relatórios | Cards não interagem; limite "estoque baixo" não explicado; zero não diferenciado | Cards clicáveis abrem a consulta; rótulo "≤ 5 un."; cor de alerta quando > 0 |
| F25 | P2 | 10 | Sistema | "Módulos principais" repete o menu; sem informação útil para suporte | Mostrar usuário conectado, banco/servidor e lista de atalhos |
| F26 | P2 | 4 | Login | Cancelar com o mesmo peso de Entrar | Cancelar secundário |
| F27 | P3 | 9 | Login | Erro de conexão sem orientação; sem aviso de Caps Lock | Mensagem com o que verificar; aviso de Caps Lock |
| F28 | P3 | 8 | Sistema | Descrição abre toda selecionada | Sem foco/seleção na descrição |
| F29 | P3 | 2 | Sistema | "AlasComercialERP", "Copyright ©  2026" | Nome amigável e espaçamento normalizado |

## Decisões tomadas na correção

- **Identidade preservada (refinamento, não redesign):** sidebar escura + teal. Só o tom do teal escureceu (`#009688` → `#00796B`) para passar no contraste AA com texto branco.
- **Fluxo documentado preservado:** os botões Novo / Salvar / Alterar / Excluir continuam existindo (o PDF da disciplina os descreve). O que muda é o estado que habilita cada um. "Listar" virou "Atualizar".
- **Fora do escopo** (exigem decisão de produto): exportar relatórios, bloquear a edição de estoque no cadastro de produto, aviso de alterações não salvas ao trocar de linha.

---

## Status após as correções (branch `claude/stoic-brown-vl1qal`)

Reavaliação feita com o mesmo método (revisão de design + renderização das telas com dados de demonstração e interações simuladas: validação inválida, cadastro, saída de estoque, fechar módulo).

| # | Heurística | Antes | Depois | O que mudou |
|---|---|---|---|---|
| 1 | Visibilidade do status | 2 | 3 | Status não modal com resultado ("Saldo: 8 → 5 un."), modo novo/edição visível, item ativo fixo |
| 2 | Correspondência com o mundo real | 2 | 3 | Acentuação, nomes no lugar de ids, "Início" |
| 3 | Controle e liberdade | 2 | 3 | Esc cancela a edição e depois fecha o módulo; Fechar volta ao Início |
| 4 | Consistência e padrões | 1 | 3 | Cor fixa, hierarquia de botões única, títulos no topo, cabeçalho único |
| 5 | Prevenção de erros | 1 | 3 | Salvar/Alterar por modo (sem duplicatas), Saída bloqueada acima do saldo, quantidade mínima 1, validações |
| 6 | Reconhecer em vez de lembrar | 2 | 3 | Busca, campos obrigatórios marcados, nomes legíveis |
| 7 | Flexibilidade e eficiência | 1 | 3 | Ctrl+1..6, Ctrl+N, Ctrl+S, Ctrl+F, F5, Esc |
| 8 | Estética e minimalismo | 2 | 3 | Sem cabeçalho duplicado, seleção suave, Início com dados reais |
| 9 | Recuperação de erros | 2 | 3 | Erro no campo, mensagens com o que verificar e detalhe técnico separado |
| 10 | Ajuda e documentação | 1 | 2 | Tooltips com atalhos, lista de atalhos no Início e em Sistema |
| **Total** | | **16/40** | **29/40** | **Poor → Good (72%)** |

| Achado | Situação |
|---|---|
| F1–F6, F8–F14, F16–F29 | corrigido |
| F7 | parcialmente corrigido: Esc/Novo cancelam a edição; ainda não há aviso de alterações não salvas ao trocar de linha |
| F15 | corrigido para CPF/CNPJ (quantidade de dígitos), telefone e e-mail; dígitos verificadores do CPF/CNPJ não são conferidos |
| F30 (novo, P1) | corrigido: o "Fechar" dentro do módulo deixava o shell com o título do módulo e a área central vazia |

### Limitações da verificação

- As telas foram renderizadas com Mono/WinForms no Linux, não no Windows. Fontes, a largura de NumericUpDown e colunas ocultas em modo Fill aparecem diferente no Mono. Rode no Windows antes de entregar e gere novos prints para `docs/images/`.
- Banco de dados substituído por dados em memória: não foi testado contra o SQL Server real.
