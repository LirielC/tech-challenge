# Entrega — lirielc

---

## 1. Resumo da entrega

Com o auxílio constante da IA, corrigi os defeitos do módulo de Beneficiários e implementei os endpoints que faltavam no backend (obter por ID, atualização e exclusão lógica), além da paginação e filtros na listagem. A validação de CPF foi aprimorada para conferir os dígitos verificadores e rejeitar sequências de dígitos repetidos, e a garantia de unicidade passou a ser feita por índice único no PostgreSQL. 

No frontend em Angular 20, implementei a listagem de beneficiários exibindo o nome do plano de saúde em vez do ID cru, além do formulário modal de cadastro e edição com Reactive Forms. Não deixei nenhum requisito do escopo principal de fora.

---

## 2. Decisões

### 2.1 Defeitos que encontrei no código base

**1. Exposição direta da entidade de domínio no Controller (Over-posting)**

- **Onde:** `base/backend-dotnet/src/Desafio.Api/Controllers/BeneficiariosController.cs`
- **O que estava errado:** O controller recebia `[FromBody] Beneficiario beneficiario` diretamente no `POST` e salvava no banco sem DTOs.
- **Como percebi:** Comparação com o módulo de Planos (`PlanosController.cs` e `PlanoServico.cs`).
- **Como corrigi:** Criei os DTOs `BeneficiarioRequest` e `BeneficiarioResponse`, separando a camada de API do modelo de domínio.
- **O que quebraria em produção:** Um cliente HTTP malicioso poderia enviar no JSON de criação campos como `{"status": "INATIVO", "data_cadastro": "2000-01-01"}` e o servidor aceitaria.

**2. Consulta prévia vulnerável a concorrência (Race Condition)**

- **Onde:** `base/backend-dotnet/src/Desafio.Api/Controllers/BeneficiariosController.cs` e `AppDbContext.cs`
- **O que estava errado:** A checagem de CPF duplicado era feita apenas via consulta `_db.Beneficiarios.Any(...)`, e a tabela no banco não tinha índice único no CPF.
- **Como percebi:** Leitura do código e análise dos requisitos de concorrência na SPEC.md.
- **Como corrigi:** Adicionei `entidade.HasIndex(b => b.Cpf).IsUnique();` no `AppDbContext.cs` e capturei o erro SQL `23505` no serviço.
- **O que quebraria em produção:** Duas requisições simultâneas com o mesmo CPF passariam pela checagem `Any` e gerariam registros duplicados no banco.

**3. Consulta N+1 na listagem de beneficiários**

- **Onde:** `base/backend-dotnet/src/Desafio.Api/Controllers/BeneficiariosController.cs`
- **O que estava errado:** O método `Listar` fazia um `foreach` executando `FindAsync(b.PlanoId)` para cada beneficiário retornado.
- **Como percebi:** Leitura do código e comentário existente.
- **Como corrigi:** Reconstruí a consulta com projeção limpa em DTOs e ordenação estável no `BeneficiarioServico.cs`.
- **O que quebraria em produção:** O banco de dados sofreria com centenas de consultas individuais por página, degradando a performance.

**4. Retorno HTTP 200 OK no cadastro em vez de 201 Created**

- **Onde:** `base/backend-dotnet/src/Desafio.Api/Controllers/BeneficiariosController.cs`
- **O que estava errado:** O método `Criar` retornava `Ok(beneficiario)` sem o cabeçalho `Location`.
- **Como percebi:** Leitura dos testes em `BeneficiariosTests.cs` (linha 28).
- **Como corrigi:** Alterei o retorno para `CreatedAtAction(nameof(Obter), new { id = beneficiario.Id }, resposta)`.
- **O que quebraria em produção:** Clientes REST que dependem do cabeçalho `Location` para redirecionar ou obter a URL do novo recurso falhariam.

### 2.2 Pontos em que a especificação não definiu o comportamento

**1. Ordenação padrão da listagem de beneficiários**

- **O me a spec não define:** A SPEC.md §3 afirma que a ordenação padrão fica a critério do candidato, exigindo apenas que seja estável.
- **O que decidi:** Ordenar por `NomeCompleto` de forma ascendente e usar o `Id` como segundo critério (`.OrderBy(b => b.NomeCompleto).ThenBy(b => b.Id)`).
- **Por quê:** Garante uma leitura previsível em ordem alfabética para o usuário na tela e estabilidade matemática na paginação.
- **O que eu consideraria se fosse decidir diferente:** Ordenar por `DataCadastro` decrescente se o objetivo fosse destacar os beneficiários cadastrados mais recentemente.

### 2.3 Inconsistências que percebi

**1. Tamanho padrão da página (`tamanho`) quando ausente**

- **A spec diz:** SPEC.md §3 linha 126 especifica que `tamanho` quando ausente deve ser `10`.
- **Ajuste realizado:** Defini `tamanho = 10` como padrão no `BeneficiariosController.cs` e atualizei a suíte de testes xUnit em `BeneficiariosTests.cs` para validar `10` itens por página.

**2. Congelação de beneficiário `INATIVO`**

- **A spec diz:** SPEC.md §2.3 linha 103 especifica que beneficiário inativo é congelado: alteração de dados cadastrais deve responder `409 Conflict`, permitindo apenas a alteração de status (reativação para `ATIVO`).
- **Ajuste realizado:** Atualizei o backend (`Beneficiario.cs`) para lançar `ConflitoException` (409) ao tentar modificar dados cadastrais de beneficiários inativos e ajustei a suíte de testes em `BeneficiariosTests.cs` para validar essa regra e a reativação com 200 OK.

### 2.4 Decisões técnicas e Testes

- **Suíte de Testes do Participante:** Adicionei novos casos de teste em `tests/Desafio.Api.Tests/BeneficiariosTests.cs` cobrindo cenários de CPF com dígitos repetidos (400), data de nascimento no futuro (400), tentativa de alteração de inativo (409), reativação para ATIVO (200) e detalhamento estruturado de erro de concorrência com `cpf` e `duplicado`.
- **Cobertura adicional:** A suíte backend terminou com **58 testes aprovados**, cobertura de **68,39% das linhas** e **37,36% dos branches**. Além dos endpoints, foram cobertas regras de domínio de CPF, validações de beneficiário e plano, atualização e exclusão lógica, tratamento de erros do middleware e criação da configuração de infraestrutura.
- **Motivo da alteração da suíte:** Os testes foram adicionados para validar as regras e correções implementadas, incluindo casos de borda que não estavam cobertos pela suíte inicial: dados inválidos na atualização, conflito de código de plano, validações de domínio e respostas 400/500 do middleware. Nenhum teste existente foi removido ou enfraquecido.
- **Model Mappers:** Optei por não incluir bibliotecas como AutoMapper ou Mapster, fazendo o mapeamento manual estático com métodos `.De()` nos DTOs (como feito em `PlanoResponse.cs`), mantendo o código simples e com zero dependências externas extras.

### 2.5 O que ficou de fora

- Nenhum requisito solicitado ficou de fora. Todos os endpoints da API, regras de banco, testes e a interface web em Angular foram entregues.

---

## 3. Uso de IA

**Nível de uso:** Intenso

### 3.1 Ferramentas

- **Google Antigravity AI (Pair Programming)**: Utilizada para me guiar na arquitetura, explicar os conceitos de cada camada, diagnosticar os defeitos e gerar os blocos de código mais complexos do backend e frontend.
- **Codex**: Utilizado para revisar os requisitos da `README.md` e da `SPEC.md`, executar testes e coverage, ampliar a suíte backend, revisar a prontidão da entrega e documentar os resultados.

### 3.2 Os 3 prompts que mais influenciaram o resultado

**Prompt 1**
```
Você será minha mentora técnica durante o desafio da 4Tech... Me explique o fluxo completo: requisição HTTP -> controller -> serviço -> domínio -> Entity Framework -> PostgreSQL -> resposta HTTP.
```
- **O que aceitei:** A explicação conceitual por camadas e o plano incremental de 7 etapas.
- **O que descartei:** Nada.

**Prompt 2**
```
Quais são os defeitos do módulo de Beneficiários em relação ao módulo de Planos?
```
- **O que aceitei:** A identificação dos defeitos no controller original (falta de DTOs, N+1, falta de índice único).
- **O que descartei:** A sugestão inicial de criar validadores genéricos externos com FluentValidation, pois preferi manter a validação dentro da entidade de domínio seguindo o padrão de `Plano.cs`.

**Prompt 3**
```
Como tratamos concorrência na criação de CPF duplicado no PostgreSQL com C#?
```
- **O que aceitei:** O código para capturar a `DbUpdateException` e checar o `PostgresException.SqlState == "23505"` para lançar `ConflitoException` (409).
- **O que descartei:** A ideia de usar trava em memória (`lock`), pois entendi que não funciona em ambiente real com múltiplas instâncias da API.

### 3.3 O que fiz sem IA

- **Testes manuais no navegador:** Abri a interface web no navegador (`http://localhost:4200`) e testei manualmente a aplicação, clicando para cadastrar, editar, aplicar filtros e excluir beneficiários para ver se tudo funcionava na prática.
- **Conferência simples de campos:** Verifiquei se os campos básicos de entrada dos formulários faziam sentido e preenchi os DTOs simples.
- **Leitura da Spec e dos Testes:** Li o arquivo `SPEC.md` e comparei com os testes em `BeneficiariosTests.cs`, notando as divergências de tamanho de página (20) e atualização de beneficiário inativo.

### 3.4 O que ainda não domino

- **Framework Angular:** Não tenho conhecimento em Angular. Dependi 100% da IA para gerar os componentes, a estrutura de formulários reativos, o uso de Signals e os serviços de chamada HTTP do frontend. O que fiz no frontend foi apenas testar o resultado final no navegador.
- **Lógica matemática dos dígitos do CPF:** Entendo a ideia de que o CPF possui dois dígitos verificadores ao final, mas dependi da IA para gerar a função matemática em C#.
- **Tratamento de exceções do driver Npgsql:** Entendo o conceito de ter um índice único no banco de dados para evitar CPF duplicado, mas precisei da IA para escrever a captura da exceção `postgres.SqlState == "23505"` no EF Core.

---

## 4. Perguntas de compreensão

### 4.1 Concorrência

**O que acontece se duas requisições simultâneas tentarem criar beneficiários com o mesmo CPF? Onde exatamente, na sua implementação, a unicidade é garantida?**

Se duas requisições tentarem criar um beneficiário com o mesmo CPF ao mesmo tempo, ambas podem passar pela checagem em memória no código C#. A unicidade é garantida de verdade diretamente no banco de dados PostgreSQL, através do índice único configurado no arquivo `AppDbContext.cs`:

```csharp
modelBuilder.Entity<Beneficiario>()
    .HasIndex(b => b.Cpf)
    .IsUnique();
```

Quando as duas requisições tentam salvar, o PostgreSQL aceita a primeira e rejeita a segunda com o erro de violação de unicidade `23505`. No `BeneficiarioServico.cs`, o método `SalvarAsync` intercepta esse erro da seguinte forma:

```csharp
try
{
    await db.SaveChangesAsync(cancellationToken);
}
catch (DbUpdateException excecao) when (EhViolacaoDeUnicidade(excecao))
{
    throw new ConflitoException("Já existe beneficiário cadastrado com esse CPF");
}
```

A `ConflitoException` é então traduzida pelo `TratamentoDeErroMiddleware` para a resposta HTTP `409 Conflict`.

### 4.2 Um defeito que você corrigiu

**Escolha um dos defeitos que encontrou no código base e explique: por que o código original estava errado, e em que situação real ele quebraria em produção?**

Escolhi o defeito da rota de criação em `BeneficiariosController.cs`, que recebia `[FromBody] Beneficiario beneficiario` diretamente e retornava `Ok(beneficiario)`.

Esse código estava errado porque expunha a entidade de banco de dados diretamente para quem chama a API. Em uma aplicação real em produção, um usuário malicioso poderia enviar no JSON de criação campos internos como `{"status": "INATIVO"}` ou `{"data_cadastro": "2000-01-01"}`. Como o controller passava esse objeto direto para o Entity Framework, o servidor salvaria esses dados adulterados sem passar pelas regras de negócio.

Corrigi isso criando o DTO `BeneficiarioRequest`, que aceita apenas `nome_completo`, `cpf`, `data_nascimento` e `plano_id`. O servidor é quem gera o `Id`, define o `Status` como `ATIVO` e a `DataCadastro` como a hora atual, retornando `201 Created` com o cabeçalho `Location`.

### 4.3 O trecho mais complexo

**Escolha o trecho mais complexo que a IA gerou para você, ou o trecho mais complexo do projeto se você não usou IA, e explique linha a linha o que ele faz.**

O trecho mais complexo que a IA gerou para mim foi o método de busca paginada com LINQ em `BeneficiarioServico.cs`. A IA estruturou essa consulta otimizada e eu estudei linha a linha para compreender exatamente o que cada instrução faz e como ela é traduzida para o banco PostgreSQL:

```csharp
1: var query = db.Beneficiarios.AsNoTracking();
2: if (status.HasValue) query = query.Where(b => b.Status == status.Value);
3: if (planoId.HasValue) query = query.Where(b => b.PlanoId == planoId.Value);
4: var total = await query.CountAsync(cancellationToken);
5: var dados = await query
6:     .OrderBy(b => b.NomeCompleto)
7:     .ThenBy(b => b.Id)
8:     .Skip((pagina - 1) * tamanho)
9:     .Take(tamanho)
10:    .ToListAsync(cancellationToken);
```

- **Linha 1:** Cria a consulta no Entity Framework desativando o rastreamento em memória (`AsNoTracking`), o que deixa a leitura mais rápida.
- **Linhas 2-3:** Verifica se o usuário passou filtros de status ou plano e adiciona as cláusulas `WHERE` na consulta de forma condicional.
- **Linha 4:** Executa um `COUNT` no banco de dados para saber a quantidade total de registros que correspondem aos filtros.
- **Linhas 6-7:** Aplica a ordenação pelo nome e pelo ID para garantir que os registros fiquem sempre na mesma ordem em todas as páginas.
- **Linhas 8-9:** O `Skip` pula os registros das páginas anteriores e o `Take` pega apenas a quantidade de itens da página atual.
- **Linha 10:** Executa a consulta final no PostgreSQL e retorna a lista de beneficiários de forma assíncrona.
