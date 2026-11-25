# ASoftware — Sistema de Gestão para Fisioterapeutas

Projeto final da Pós-Graduação em Desenvolvimento Web Full Stack.

O **ASoftware** é um sistema web para fisioterapeutas gerenciarem seus **pacientes** e **consultas** (agendamento, reagendamento e controle de pagamento). Cada profissional tem sua própria conta e acessa apenas os dados que cadastrou.

**Autor:** Austregíselo Junior

---

## Sumário

- [Arquitetura](#arquitetura)
- [Tecnologias](#tecnologias)
- [Estrutura do repositório](#estrutura-do-repositório)
- [Funcionalidades](#funcionalidades)
- [Banco de dados](#banco-de-dados)
- [API](#api)
- [Front-end](#front-end)
- [Como executar](#como-executar)
- [Segurança](#segurança)
- [Licença](#licença)

---

## Arquitetura

```text
┌──────────────────────┐   HTTP + JWT   ┌──────────────────────┐   Stored procedures   ┌──────────────────────┐
│  Front-end Angular   │ ─────────────▶ │  API ASP.NET Core 8  │ ────────────────────▶ │ MySQL (ConsultaMais) │
│  localhost:4200      │ ◀───────────── │  localhost:5228      │ ◀──────────────────── │                      │
└──────────────────────┘      JSON      └──────────────────────┘        Dapper         └──────────────────────┘
```

- O **front-end** consome a API e guarda o token JWT da sessão.
- A **API** não escreve SQL de negócio: ela apenas chama as *stored procedures* do banco por meio do Dapper.
- O **banco** concentra as regras que dependem dos dados gravados (conflito de horários, posse dos registros, código de recuperação, sessões e log de auditoria).
- A **API** valida a entrada (DTOs: senha, data da consulta, valores e desconto) e gera/confere o hash das senhas.

## Tecnologias

| Camada | Tecnologias |
| --- | --- |
| Banco de dados | MySQL 8 (procedures, triggers, constraints `CHECK`) |
| API | C# / .NET 8, ASP.NET Core Web API, Dapper, MySqlConnector, JWT Bearer, Swagger (Swashbuckle) |
| Front-end | Angular 21 (componentes standalone, signals), Bootstrap 5.3, Bootstrap Icons, RxJS, Vitest |

## Estrutura do repositório

```text
.
├── API/                         Back-end em .NET 8
│   └── ASoftwareAPI/
│       ├── ASoftwareVersaoFisioterapiaAPI.sln
│       └── ASoftwareAPI/
│           ├── Controllers/         Auth, Usuario, Paciente, Consulta
│           ├── Data/                Fábrica de conexões MySQL
│           ├── DTOs/                Objetos de requisição e resposta
│           ├── HandlerExceptions/   Converte erros das procedures em respostas HTTP
│           ├── Model/               Usuario, Paciente, Consulta
│           ├── Repositories/        Acesso ao banco (chamada das procedures)
│           ├── Services/            Token JWT, e-mail, validação de CPF, filtro anti-SQL Injection
│           └── Program.cs
├── DB/
│   └── ScriptConsultaMais.sql   Criação do banco ConsultaMais, tabelas, procedures e triggers
└── Front/                       Front-end em Angular
    └── src/app/
        ├── components/          navbar, footer, modal, formulário de paciente
        ├── guards/              Proteção de rotas autenticadas
        ├── interceptors/        Envio automático do token JWT
        ├── models/              Interfaces de Paciente e Usuario
        ├── pages/               login, cadastro, recuperar-senha, atualizar-senha, paciente
        ├── services/            auth, paciente, consulta
        └── api.config.ts        URL da API
```

## Funcionalidades

### Conta e acesso

- Cadastro de usuário (fisioterapeuta) com validação de CPF.
- Login com CPF e senha, gerando um token JWT com validade configurável.
- Logout com revogação imediata do token.
- Recuperação de senha em duas etapas: código de 6 dígitos enviado por e-mail, com expiração e limite de 5 tentativas.
- Ao trocar a senha, todas as sessões abertas são encerradas.

### Pacientes

- Cadastro, listagem, edição, consulta por id e exclusão.
- Cada usuário vê e altera apenas os próprios pacientes.
- Ao excluir um paciente, suas consultas são removidas automaticamente.

### Consultas

- Agendamento, reagendamento, listagem e exclusão.
- Bloqueio de agendamento em data passada.
- Detecção de conflito de horário com base na duração da consulta.
- Controle financeiro: categoria (com/sem desconto), situação do paciente (`Regular` / `Inadimplente`), valor da consulta, valor do desconto, valor pago e dia do vencimento (1 a 30).
- Lista de próximas consultas e contagem de consultas por paciente.

## Banco de dados

O script [DB/ScriptConsultaMais.sql](DB/ScriptConsultaMais.sql) cria o banco **`ConsultaMais`** do zero (as tabelas existentes são apagadas e recriadas).

### Tabelas

| Tabela | Descrição |
| --- | --- |
| `usuario` | Profissionais do sistema. Senha armazenada como hash PBKDF2 com salt, gerado pela API; guarda também o código de recuperação de senha, sua validade e as tentativas. |
| `paciente` | Pacientes, vinculados a um usuário (`fk_idUsuario`). CPF único. |
| `consulta` | Consultas com data, duração, dados de pagamento e vínculo com usuário e paciente. |
| `sessao` | Uma linha por token JWT emitido (`jti`), com expiração e indicador de revogação. |
| `logger` | Log de auditoria (logins, falhas de login, exclusões, trocas de senha etc.). |

### Procedures

| Grupo | Procedures |
| --- | --- |
| Usuário | `InsertUser`, `UpdateUser`, `GetUserById`, `DeleteUser`, `GetPatientCountByUser` |
| Paciente | `InsertPatient`, `UpdatePatient`, `GetAllPatientByUser`, `GetPatientById`, `DeletePatient`, `GetConsultationsByPatient`, `GetAllConsultationsTable` |
| Consulta | `InsertConsultation`, `UpdateConsultationById`, `GetAllConsultationDetail`, `DeleteConsultation` |
| Autenticação | `GetLoginByCpf`, `RegisterLoginFailure`, `Login`, `ValidateSession`, `Logout`, `RecoverPassword`, `CheckRecoveryCode`, `UpdatePassword` |

As validações de negócio disparam `SIGNAL SQLSTATE '45000'` com uma mensagem e um `MYSQL_ERRNO`, que a API converte em resposta HTTP: `50400` → 400, `50404` → 404, `50409` → 409 (conflito de horário).

### Triggers

| Trigger | Efeito |
| --- | --- |
| `trg_before_delete_usuario` | Remove consultas, pacientes e sessões do usuário antes de excluí-lo e registra no log. |
| `trg_before_delete_paciente` | Remove as consultas do paciente antes de excluí-lo e registra no log. |
| `trg_after_update_usuario_senha` | Ao trocar a senha, revoga as sessões abertas e registra no log. |

## API

API REST em .NET 8. Em ambiente de desenvolvimento, a documentação Swagger fica em <http://localhost:5228/swagger>. Para testar as rotas protegidas, faça login em `POST /Auth/login` e cole o token no botão **Authorize**.

### Endpoints

| Método | Rota | Autenticação | Descrição |
| --- | --- | :---: | --- |
| POST | `/Auth/login` | — | Login com CPF e senha; retorna o token JWT |
| POST | `/Auth/logout` | ✔ | Revoga o token atual |
| POST | `/Auth/recuperar-senha` | — | Envia o código de recuperação por e-mail |
| PUT | `/Auth/atualizar-senha` | — | Define nova senha usando o código recebido |
| POST | `/Usuario` | — | Cadastra um usuário |
| GET | `/Usuario/{id}` | ✔ | Obtém um usuário |
| PUT | `/Usuario/{id}` | ✔ | Atualiza telefone e e-mail |
| DELETE | `/Usuario/{id}` | ✔ | Exclui o usuário e seus dados |
| GET | `/Usuario/{id}/QtdPacientes` | ✔ | Quantidade de pacientes do usuário |
| GET | `/Paciente` | ✔ | Lista os pacientes do usuário logado |
| GET | `/Paciente/TabelaSimples` | ✔ | Pacientes com suas consultas (tabela da tela principal) |
| GET | `/Paciente/{id}` | ✔ | Obtém um paciente |
| GET | `/Paciente/{id}/QtdConsultas` | ✔ | Quantidade de consultas do paciente |
| POST | `/Paciente` | ✔ | Cadastra um paciente |
| PUT | `/Paciente/{id}` | ✔ | Atualiza nome e telefone |
| DELETE | `/Paciente/{id}` | ✔ | Exclui o paciente e suas consultas |
| GET | `/Consulta` | ✔ | Lista as consultas do usuário logado |
| POST | `/Consulta` | ✔ | Agenda uma consulta |
| PUT | `/Consulta/{id}` | ✔ | Reagenda / atualiza uma consulta |
| DELETE | `/Consulta/{id}` | ✔ | Exclui uma consulta |

### Configuração (`appsettings.json`)

| Seção | Chaves | Uso |
| --- | --- | --- |
| `ConnectionStrings` | `DefaultConnection` | Conexão com o MySQL (`ConsultaMais`) |
| `Jwt` | `Issuer`, `Audience`, `Key`, `ExpiraEmMinutos` | Emissão e validação do token |
| `Smtp` | `Host`, `Port`, `EnableSsl`, `User`, `Password`, `From`, `FromName` | Envio do e-mail de recuperação de senha |
| `RecuperacaoSenha` | `CodigoExpiraEmMinutos` | Validade do código de recuperação |

O CORS está liberado para `http://localhost:4200` (Angular) e `http://localhost:3000`.

## Front-end

Aplicação Angular com as telas:

| Rota | Tela | Acesso |
| --- | --- | --- |
| `/login` | Login com CPF e senha | Público |
| `/cadastro` | Cadastro de novo usuário | Público |
| `/recuperar-senha` | Solicita o código de recuperação por e-mail | Público |
| `/atualizar-senha` | Informa o código e define a nova senha | Público |
| `/paciente` | Tabela de pacientes e consultas, com modais de cadastro, edição e detalhes | Autenticado |

O `authGuard` bloqueia as rotas protegidas sem sessão, e o `authInterceptor` adiciona o cabeçalho `Authorization: Bearer <token>` em todas as requisições. A URL da API fica em [Front/src/app/api.config.ts](Front/src/app/api.config.ts).

## Como executar

### Pré-requisitos

- [MySQL 8](https://dev.mysql.com/downloads/)
- [.NET 8 SDK](https://dotnet.microsoft.com/download/dotnet/8.0)
- [Node.js](https://nodejs.org/) (com npm 10) e Angular CLI 21

### 1. Banco de dados

Execute o script no MySQL (pelo Workbench ou pela linha de comando):

```bash
mysql -u root -p < DB/ScriptConsultaMais.sql
```

Depois, crie um usuário para a API com acesso ao `ConsultaMais`, ou ajuste a connection string para um usuário existente.

### 2. API

Configure a connection string, a chave JWT e o SMTP em `API/ASoftwareAPI/ASoftwareAPI/appsettings.json` (ou, de preferência, com `dotnet user-secrets`, veja [Segurança](#segurança)). Em seguida:

```bash
cd API/ASoftwareAPI/ASoftwareAPI
dotnet restore
dotnet run --launch-profile http
```

A API sobe em <http://localhost:5228> e o Swagger em <http://localhost:5228/swagger>.

### 3. Front-end

```bash
cd Front
npm install
npm start
```

Acesse <http://localhost:4200>.

> O arquivo `.npmrc` ativa `legacy-peer-deps`, que contorna um erro do npm 10 (`Cannot read properties of null (reading 'edgesOut')`) ao resolver as dependências.

Outros comandos do front-end: `npm run build` (gera a versão de produção em `dist/`) e `npm test` (testes com Vitest).

## Segurança

- **Senhas** são guardadas como hash PBKDF2 com salt (`PasswordHasher` do ASP.NET Core Identity), gerado na API; o banco nunca recebe a senha em texto puro.
- **Códigos de recuperação** são guardados como hash SHA-256, com validade e limite de 5 tentativas.
- **Sessões JWT** são registradas na tabela `sessao`; a cada requisição a API confere se o token não foi revogado (logout ou troca de senha) nem expirou.
- **Isolamento de dados:** todas as procedures de paciente e consulta filtram pelo usuário logado; registros de outro usuário são tratados como inexistentes.
- **SQL Injection:** além do uso de procedures parametrizadas, um filtro global valida, nas requisições `POST` e `PUT`, os campos de CPF, e-mail, senha e confirmação de senha (marcados com `[ValidarSqlInjection]`).
- **Auditoria:** logins, falhas de login, recuperações de senha e exclusões ficam registrados na tabela `logger`.

> ⚠️ Não publique credenciais reais no repositório. Mantenha a senha do banco, a chave JWT e a senha do SMTP fora do `appsettings.json` versionado, usando por exemplo `dotnet user-secrets`:
>
> ```bash
> cd API/ASoftwareAPI/ASoftwareAPI
> dotnet user-secrets init
> dotnet user-secrets set "ConnectionStrings:DefaultConnection" "Server=127.0.0.1;Database=ConsultaMais;User Id=<usuario>;Password=<senha>;"
> dotnet user-secrets set "Jwt:Key" "<chave-com-pelo-menos-32-caracteres>"
> dotnet user-secrets set "Smtp:Password" "<senha-de-app-do-smtp>"
> ```

## Licença

Distribuído sob a licença MIT, que vale para todo o repositório (API, DB e Front). Veja o arquivo [LICENSE](LICENSE).
