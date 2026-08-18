# Diagramas do projeto 4Tech

Diagramas baseados na codebase atual.

## 1. Arquitetura geral

```mermaid
flowchart LR
    Browser["Angular 20<br/>localhost:4200"]
    API["ASP.NET Core API<br/>localhost:9999"]
    Controllers["Controllers"]
    Services["Serviços de aplicação"]
    Domain["Domínio"]
    EF["Entity Framework Core<br/>AppDbContext"]
    DB[("PostgreSQL 17")]
    Middleware["TratamentoDeErroMiddleware"]

    Browser -->|HTTP JSON snake_case| API
    API --> Middleware
    API --> Controllers
    Controllers --> Services
    Services --> Domain
    Services --> EF
    EF --> DB
    Middleware --> API
```

## 2. Diagrama de classes principal

```mermaid
classDiagram
    class Beneficiario {
        +Guid Id
        +string NomeCompleto
        +string Cpf
        +DateOnly DataNascimento
        +StatusBeneficiario Status
        +Guid PlanoId
        +DateTime DataCadastro
        +DateTime ExcluidoEm
        +DefinirDados()
        +Atualizar()
        +Excluir()
        +ValidarCpf()
    }

    class Plano {
        +Guid Id
        +string Nome
        +string CodigoRegistroAns
        +DateTime ExcluidoEm
        +DefinirDados()
        +Excluir()
    }

    class StatusBeneficiario {
        <<enumeration>>
        ATIVO
        INATIVO
    }

    class BeneficiarioServico {
        +ListarAsync()
        +ObterAsync()
        +CriarAsync()
        +AtualizarAsync()
        +ExcluirAsync()
        -ValidarPlanoExistenteAsync()
        -GarantirUnicidadeAsync()
        -SalvarAsync()
    }

    class PlanoServico {
        +ListarAsync()
        +ObterAsync()
        +CriarAsync()
        +AtualizarAsync()
        +ExcluirAsync()
    }

    class AppDbContext {
        +DbSet Planos
        +DbSet Beneficiarios
    }

    class BeneficiariosController {
        +Listar()
        +Obter()
        +Criar()
        +Atualizar()
        +Excluir()
    }

    class PlanosController {
        +Listar()
        +Obter()
        +Criar()
        +Atualizar()
        +Excluir()
    }

    Beneficiario --> Plano : pertence a
    Beneficiario --> StatusBeneficiario
    BeneficiarioServico --> Beneficiario
    BeneficiarioServico --> AppDbContext
    PlanoServico --> Plano
    PlanoServico --> AppDbContext
    BeneficiariosController --> BeneficiarioServico
    PlanosController --> PlanoServico
    AppDbContext --> Beneficiario
    AppDbContext --> Plano
```

## 3. Fluxo de criação de beneficiário

```mermaid
sequenceDiagram
    actor Usuario
    participant Angular
    participant Controller as BeneficiariosController
    participant Service as BeneficiarioServico
    participant Domain as Beneficiario
    participant EF as AppDbContext
    participant DB as PostgreSQL

    Usuario->>Angular: Preenche formulário
    Angular->>Angular: Valida nome, CPF, data e plano
    Angular->>Controller: POST /beneficiarios
    Controller->>Controller: Converte request em dados de criação
    Controller->>Service: CriarAsync(dados)
    Service->>DB: Verifica existência do plano
    DB-->>Service: Plano encontrado
    Service->>Domain: new Beneficiario(...)
    Domain->>Domain: Valida dados e CPF
    Domain-->>Service: Entidade válida
    Service->>DB: Consulta CPF existente
    Service->>EF: Add(beneficiario)
    EF->>DB: INSERT

    alt CPF livre
        DB-->>EF: Registro criado
        EF-->>Service: SaveChanges concluído
        Service-->>Controller: Beneficiário criado
        Controller-->>Angular: 201 Created + Location
        Angular-->>Usuario: Atualiza a lista
    else CPF duplicado em concorrência
        DB-->>EF: Erro 23505
        EF-->>Service: DbUpdateException
        Service-->>Controller: ConflitoException
        Controller-->>Angular: 409 + erro estruturado
        Angular-->>Usuario: Exibe CPF duplicado
    end
```

## 4. Estados do beneficiário

```mermaid
stateDiagram-v2
    [*] --> ATIVO: criação válida

    ATIVO --> ATIVO: altera dados cadastrais
    ATIVO --> INATIVO: PUT status=INATIVO
    INATIVO --> ATIVO: PUT status=ATIVO
    INATIVO --> INATIVO: altera somente status

    INATIVO --> INATIVO: tenta alterar dados cadastrais
    note right of INATIVO
        Alterar nome, data ou plano
        retorna 409.
    end note

    ATIVO --> EXCLUIDO: DELETE
    INATIVO --> EXCLUIDO: DELETE
    EXCLUIDO --> [*]

    note right of EXCLUIDO
        ExcluidoEm é preenchido.
        Registro permanece no banco.
        CPF continua ocupado.
    end note
```

## 5. Modelo de dados

```mermaid
erDiagram
    PLANO {
        uuid id PK
        string nome UK
        string codigo_registro_ans UK
        datetime excluido_em
    }

    BENEFICIARIO {
        uuid id PK
        string nome_completo
        string cpf UK
        date data_nascimento
        string status
        uuid plano_id FK
        datetime data_cadastro
        datetime excluido_em
    }

    PLANO ||--o{ BENEFICIARIO : possui
```

Regras importantes:

- O CPF possui índice único no PostgreSQL.
- A exclusão é lógica por meio de `excluido_em`.
- O relacionamento com `PLANO` usa `DeleteBehavior.Restrict`.
- Planos excluídos não podem ser usados em novos beneficiários.
- Beneficiários existentes continuam vinculados ao plano excluído.

## 6. Listagem, filtros e paginação

```mermaid
flowchart TD
    A["GET /beneficiarios"] --> B{"Parâmetros válidos?"}

    B -- Não --> C["400 ValidacaoInvalida"]
    B -- Sim --> D["Cria IQueryable"]

    D --> E{"Filtro status informado?"}
    E -- Sim --> F["Where Status"]
    E -- Não --> G["Continua"]

    F --> H{"Filtro plano_id informado?"}
    G --> H

    H -- Sim --> I["Where PlanoId"]
    H -- Não --> J["Continua"]

    I --> K["CountAsync"]
    J --> K
    K --> L["OrderBy NomeCompleto"]
    L --> M["ThenBy Id"]
    M --> N["Skip"]
    N --> O["Take"]
    O --> P["ToListAsync"]
    P --> Q["EnvelopePaginado"]
    Q --> R["200 OK"]
```

> O controller agora usa `tamanho = 10` quando o parâmetro é omitido, conforme definido pela SPEC.

## 7. Componentes Angular

```mermaid
flowchart TD
    App["App"]
    PlanosLista["PlanosLista"]
    BeneficiariosLista["BeneficiariosLista"]
    BeneficiarioForm["BeneficiarioForm"]
    PlanoServico["PlanoServico"]
    BeneficiarioServico["BeneficiarioServico"]
    API["API_BASE"]
    Backend["ASP.NET API"]

    App --> PlanosLista
    App --> BeneficiariosLista
    PlanosLista --> PlanoServico
    BeneficiariosLista --> PlanoServico
    BeneficiariosLista --> BeneficiarioServico
    BeneficiariosLista --> BeneficiarioForm
    BeneficiarioForm --> PlanoServico
    BeneficiarioForm --> BeneficiarioServico
    PlanoServico --> API
    BeneficiarioServico --> API
    API --> Backend
```

## 8. Fluxo de edição no Angular

```mermaid
sequenceDiagram
    actor Usuario
    participant Lista as BeneficiariosLista
    participant Form as BeneficiarioForm
    participant Service as BeneficiarioServico
    participant API as Backend

    Usuario->>Lista: Clica em Editar
    Lista->>Form: Passa beneficiarioParaEditar
    Form->>Form: Preenche formulário
    Form->>Form: Desabilita CPF
    Usuario->>Form: Altera dados
    Form->>Form: Executa validações locais
    Form->>Service: atualizar(id, payload)
    Service->>API: PUT /beneficiarios/{id}

    alt Dados válidos
        API-->>Service: 200 + beneficiário
        Service-->>Form: sucesso
        Form-->>Lista: evento salvo
        Lista->>Service: Recarrega listagem
    else Beneficiário INATIVO com dados alterados
        API-->>Service: 409
        Service-->>Form: HttpErrorResponse
        Form-->>Usuario: Exibe erro estruturado
    else Plano inexistente
        API-->>Service: 422
        Service-->>Form: HttpErrorResponse
        Form-->>Usuario: Exibe erro do plano
    end
```
