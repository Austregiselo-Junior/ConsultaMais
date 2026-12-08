# Consulta+ — Gestão de Horário e Controle Financeiro para Profissionais Autônomos da Saúde

Projeto final da Graduação em Análise e Desenvolvimento de Sistemas.

O **Consulta+** é um software web de **gestão de horário** e **controle financeiro** para profissionais autônomos da área da saúde, de qualquer especialidade. Com ele, o profissional gerencia seus **pacientes** e **consultas** (agendamento, reagendamento, conflito de horários, controle de pagamentos e descontos e gráfico de receita), e os pacientes recebem um **lembrete por WhatsApp** no dia anterior à consulta. Cada profissional tem sua própria conta e acessa apenas os dados que cadastrou.

**Autor:** Austregíselo Junior

---

## Sumário

- [Início rápido (Docker)](#início-rápido-docker)
- [Arquitetura](#arquitetura)
- [Tecnologias](#tecnologias)
- [Estrutura do repositório](#estrutura-do-repositório)
- [Documentação de requisitos e testes](#documentação-de-requisitos-e-testes)
- [Funcionalidades](#funcionalidades)
- [Banco de dados](#banco-de-dados)
- [API](#api)
- [Front-end](#front-end)
- [Como executar](#como-executar)
- [Publicar na internet (AWS + DuckDNS)](#publicar-na-internet-aws--duckdns)
- [Segurança](#segurança)
- [Licença](#licença)

---

## Início rápido (Docker)

Só precisa do [Docker Desktop](https://www.docker.com/products/docker-desktop/) (aberto) e do Git. Não é preciso instalar .NET, Node nem MySQL.

```bash
git clone <url-do-repositório>
cd <pasta-do-repositório>
cp .env.example .env            # PowerShell: Copy-Item .env.example .env
# edite o .env: troque as senhas e a JWT_KEY (veja a tabela em "Como executar")
docker compose up -d --build
docker compose exec -it api dotnet ConsultaMaisAPI.dll criar-usuario
```

Acesse <https://localhost>, aceite o aviso de certificado local e entre com o CPF e a senha que você acabou de criar. Detalhes em [Opção A: Docker](#opção-a-docker-recomendado).

## Arquitetura

```text
                                        ┌──────────────────────────────┐                 ┌──────────────────────┐
┌──────────────────────┐  HTTP + JWT    │  API ASP.NET Core 8          │  Procedures     │ MySQL (ConsultaMais) │
│  Front-end Angular   │ ─────────────▶ │  + worker de lembretes       │ ──────────────▶ │                      │
│                      │ ◀───────────── │                              │ ◀────────────── │                      │
└──────────────────────┘     JSON       └──────────────────────────────┘     Dapper      └──────────────────────┘
                                           │          │          │
                                           ▼          ▼          ▼
                                        ViaCEP    Gemini (IA)  Evolution API ──▶ WhatsApp
                                        (CEP)     (texto do    (envio do
                                                   lembrete)    lembrete)
```

- O **front-end** consome a API e guarda o token JWT da sessão.
- A **API** não escreve SQL de negócio: ela apenas chama as *stored procedures* do banco por meio do Dapper.
- O **banco** concentra as regras que dependem dos dados gravados (conflito de horários, posse dos registros, código de recuperação, convites, sessões e log de auditoria).
- A **API** valida a entrada (DTOs: senha, data da consulta, valores e desconto) e gera/confere o hash das senhas.
- Um **worker** em segundo plano na API envia, a partir das 09:00, os lembretes das consultas do dia seguinte: o texto é gerado pelo Gemini (com um texto padrão de reserva) e enviado pela Evolution API, com um link para o paciente confirmar a consulta.
- Quando o paciente confirma, a API avisa a tela do profissional **em tempo real** pelo SignalR (hub `/hubs/consulta`).

Endereços em cada modo de execução:

| Componente | Desenvolvimento (`dotnet run` + `npm start`) | Docker (`docker compose`) | Servidor na nuvem (AWS) |
| --- | --- | --- | --- |
| Front-end | <http://localhost:4200> | <https://localhost> (Caddy) | `https://SEU-DOMINIO` (Caddy + Let's Encrypt) |
| API | <http://localhost:5228> (Swagger em `/swagger`) | `https://localhost/api` (o Caddy repassa para a API) | `https://SEU-DOMINIO/api` |
| MySQL | instalado na máquina | só na rede interna do Docker | só na rede interna do Docker |
| Evolution API | <http://localhost:8080> (via Docker) | `127.0.0.1:8080` | `127.0.0.1:8080` do servidor (acesso por túnel SSH) |

## Tecnologias

| Camada | Tecnologias |
| --- | --- |
| Banco de dados | MySQL 8 (procedures, triggers, constraints `CHECK`) |
| API | C# / .NET 8, ASP.NET Core Web API, Dapper, MySqlConnector, JWT Bearer, SignalR (tempo real), Swagger (Swashbuckle), Rate Limiting |
| Front-end | Angular 21 (componentes standalone, signals), Bootstrap 5.3, Bootstrap Icons, Chart.js, RxJS, cliente SignalR, Vitest |
| Integrações | ViaCEP (endereço), Google Gemini (texto dos lembretes), Evolution API (WhatsApp), SMTP/Gmail (e-mails) |
| Infraestrutura | Docker Compose, Caddy (HTTPS e proxy reverso), PostgreSQL (banco da Evolution API); na nuvem: AWS EC2 (Ubuntu), DuckDNS (domínio) e Let's Encrypt (certificado) |

## Estrutura do repositório

```text
.
├── API/                         Back-end em .NET 8
│   └── ConsultaMaisAPI/
│       ├── ConsultaMaisAPI.sln
│       └── ConsultaMaisAPI/
│           ├── Cli/                 Comandos de terminal: criar-usuario, convidar e criar-developer
│           ├── Controllers/         Auth, Usuario, Paciente, Consulta, Cep, Lembrete, Developer
│           ├── Data/                Fábrica de conexões MySQL
│           ├── DTOs/                Objetos de requisição e resposta
│           ├── HandlerExceptions/   Converte erros das procedures em respostas HTTP
│           ├── Hubs/                SignalR: aviso em tempo real da confirmação de consulta
│           ├── Repositories/        Acesso ao banco (chamada das procedures)
│           ├── Services/            Token JWT, senha, e-mail, CPF, anti-SQL Injection, ViaCEP,
│           │                        análise financeira, Gemini, WhatsApp e worker de lembretes
│           ├── Dockerfile
│           ├── Evolution.http       Modelo das chamadas para conectar o WhatsApp
│           └── Program.cs
├── DB/
│   ├── ScriptConsultaMais.sql   Criação do banco ConsultaMais, tabelas, procedures e triggers
│   ├── ConsultasLote.json       Exemplo de corpo para POST /Consulta/Lote
│   └── docker/02-permissoes.sh  Restringe o usuário da API a EXECUTE (só no Docker)
├── Documento de Requisitos e Testes/   Requisitos, testes manuais e ambiente de nuvem (.docx)
├── Front/                       Front-end em Angular
│   ├── src/app/
│   │   ├── components/          navbar, footer, modal, formulário de paciente, gráfico de receita
│   │   ├── guards/              Proteção de rotas autenticadas
│   │   ├── interceptors/        Envio automático do token JWT
│   │   ├── models/              Interfaces de Paciente e Usuario
│   │   ├── pages/               login, cadastro, recuperar-senha, atualizar-senha, confirmar, paciente
│   │   ├── services/            auth, paciente, consulta, cep, consulta-tempo-real (SignalR)
│   │   └── api.config.ts        URL da API
│   ├── Caddyfile                Servidor web/HTTPS da imagem Docker
│   └── Dockerfile
├── docker-compose.yml           Sobe front, API, MySQL e Evolution API
└── .env.example                 Modelo das variáveis do Docker (copie para .env)
```

## Documentação de requisitos e testes

A pasta [Documento de Requisitos e Testes](Documento%20de%20Requisitos%20e%20Testes/) traz:

| Documento | Conteúdo |
| --- | --- |
| [Documento de Requisitos.docx](Documento%20de%20Requisitos%20e%20Testes/Documento%20de%20Requisitos.docx) | Requisitos funcionais e não funcionais do sistema |
| [Documento Testes Manuais.docx](Documento%20de%20Requisitos%20e%20Testes/Documento%20Testes%20Manuais.docx) | Casos de teste manuais e registro da execução |
| [Ambiente_de_Nuvem_ConsultaMais.docx](Documento%20de%20Requisitos%20e%20Testes/Ambiente_de_Nuvem_ConsultaMais.docx) | Descritivo do ambiente de nuvem (servidor, Docker, HTTPS) |

## Funcionalidades

### Conta e acesso

- **Cadastro somente por convite:** não há cadastro público. Quem tem acesso ao servidor cria a conta pelo terminal (`criar-usuario`) ou envia um convite por e-mail (`convidar`); o link `/cadastro?convite=TOKEN` vale por 48 h e uma única vez. Veja [Criar o primeiro usuário](#3-criar-o-primeiro-usuário).
- Validação de CPF no cadastro.
- Login com CPF e senha, gerando um token JWT com validade configurável.
- Logout com revogação imediata do token.
- Recuperação de senha em duas etapas: código de 6 dígitos enviado por e-mail, com expiração e limite de 5 tentativas.
- Ao trocar a senha, todas as sessões abertas são encerradas.
- Limite de tentativas por IP: 5 por minuto no login e na recuperação de senha; 10 por minuto no cadastro por convite e na confirmação de consulta (resposta 429).
- **Conta de desenvolvedor:** separada das contas dos profissionais (tabela `developer`), criada pelo terminal (`criar-developer`). O token de desenvolvedor só vale nas rotas de manutenção (gerar convite pela API e apagar as consultas de teste), que existem apenas em ambiente de desenvolvimento; nas rotas dos profissionais ele é recusado (403).

### Pacientes

- Cadastrado junto com a primeira consulta, numa única requisição (`POST /Consulta`): se a consulta for recusada, o paciente também não é gravado.
- Edição, alteração da situação de pagamento e exclusão.
- Endereço pelo CEP: ao digitar o CEP, a API consulta o [ViaCEP](https://viacep.com.br/) e preenche logradouro e bairro (campos só leitura); o número é digitado pelo usuário. Os três são gravados no paciente.
- CPF único no sistema e imutável. Cada usuário vê e altera apenas os próprios pacientes.
- Ao excluir um paciente, suas consultas são removidas automaticamente.

### Consultas

- Agendamento (com o cadastro do paciente), reagendamento, listagem e exclusão.
- Agendamento em lote (`POST /Consulta/Lote`, até 100 consultas): cada item roda na própria transação e a resposta informa o resultado de cada um. Exemplo de corpo em [DB/ConsultasLote.json](DB/ConsultasLote.json).
- Bloqueio de reagendamento em data passada.
- Detecção de conflito de horário com base na duração da consulta.
- Controle financeiro: categoria (com/sem desconto), situação do paciente (`Adimplente` / `Inadimplente`, padrão `Adimplente`), alterável direto na tabela por um menu suspenso na coluna Pagamento, valor da consulta, desconto em porcentagem (0 a 100), custo por consulta, valor final da consulta e dia do vencimento (1 a 30).
- O valor final é calculado pelo banco: `valorConsulta * (1 - valorDesconto/100)` quando há desconto, ou `valorConsulta` quando não há.
- **Gráfico de receita** por período (Chart.js), com os dados calculados pela API (`POST /Consulta/FinancialAnalysis`).
- **Situação da confirmação** de cada consulta (`confirmacaoPendente` ou `confirmado`) na tela de pacientes, atualizada em tempo real. Ao remarcar a consulta, ela volta a `confirmacaoPendente` e o link antigo deixa de valer.

### Lembretes por WhatsApp

- Todos os dias, a partir das 09:00 (horário de Brasília), a API envia aos pacientes o lembrete das consultas do dia seguinte.
- O texto é gerado pelo Google Gemini; sem chave configurada ou se o Gemini falhar, é usado um texto padrão.
- O envio é feito pela Evolution API, conectada a um número de WhatsApp por QR code. Cada consulta recebe o lembrete uma única vez.
- A mensagem leva um link `/confirmar?token=...`. Ao abri-lo, o paciente confirma a consulta numa página pública, sem login, e a tela do profissional é avisada na hora (SignalR).
- `POST /Lembrete/executar-agora` dispara o envio na hora, para testar o fluxo.

## Banco de dados

O script [DB/ScriptConsultaMais.sql](DB/ScriptConsultaMais.sql) cria o banco **`ConsultaMais`** do zero.

> ⚠️ O script começa com `DROP DATABASE IF EXISTS ConsultaMais`: rodá-lo de novo **apaga todos os dados**.

### Tabelas

| Tabela | Descrição |
| --- | --- |
| `usuario` | Profissionais do sistema. Senha armazenada como hash PBKDF2 com salt, gerado pela API; guarda também o código de recuperação de senha, sua validade e as tentativas. |
| `paciente` | Pacientes, vinculados ao usuário que os cadastrou (`fk_idUsuario`). CPF único no sistema e imutável. Endereço opcional: `cep`, `logradouro`, `numero` e `bairro`. |
| `consulta` | Consultas com data, duração, dados financeiros (valor, desconto %, custo e valor final), indicador de lembrete enviado, situação da confirmação (`confirmacaoConsulta`) e hash SHA-256 do token do link de confirmação, além do vínculo com usuário e paciente. |
| `convite` | Convites de cadastro: e-mail, hash SHA-256 do token, validade e uso. |
| `sessao` | Uma linha por token JWT emitido (`jti`), com expiração e indicador de revogação. |
| `developer` | Contas de desenvolvedor (login e hash da senha), separadas dos profissionais. |
| `sessaoDeveloper` | Sessões (tokens JWT) das contas de desenvolvedor, com a mesma regra da tabela `sessao`. |
| `logger` | Log de auditoria (logins, falhas de login, exclusões, trocas de senha etc.). |

### Procedures

| Grupo | Procedures |
| --- | --- |
| Usuário | `InsertUser`, `UpdateUser`, `GetUserById`, `DeleteUser`, `GetPatientCountByUser` |
| Convite | `CreateInvite`, `GetInviteEmail`, `RegisterUserByInvite` |
| Paciente | `InsertPatient` (chamada por `InsertConsultation`), `UpdatePatient` (chamada por `UpdateConsultationById`), `SetPatientPaymentStatus`, `DeletePatient` |
| Consulta | `InsertConsultation`, `UpdateConsultationById`, `DeleteConsultation`, `DeleteAllConsultations`, `GetAllConsultationsTable`, `GetAllConsultationDetail`, `GetConsultationFinalValue`, `GetConsultationsByPeriod` |
| Lembrete e confirmação | `GetConsultationsForReminder`, `MarkReminderSent`, `SetConfirmationToken`, `ConfirmConsultation` |
| Autenticação | `GetLoginByCpf`, `RegisterLoginFailure`, `Login`, `ValidateSession`, `Logout`, `RecoverPassword`, `CheckRecoveryCode`, `UpdatePassword` |
| Desenvolvedor | `InsertDeveloper`, `GetDeveloperLogin`, `RegisterDeveloperLoginFailure`, `DeveloperLogin`, `DeveloperLogout` |

`InsertConsultation` recebe os dados do paciente e da consulta e, numa única transação, verifica conflito de horário, reaproveita o paciente se o CPF já for do usuário (recusa se for paciente de outro profissional) ou chama `InsertPatient`, insere a consulta e calcula o valor final (`GetConsultationFinalValue`). Se qualquer etapa falhar (CPF já cadastrado, conflito de horário etc.), a transação é desfeita e o erro original é repassado à API.

`UpdateConsultationById` segue o mesmo modelo na edição: valida data passada e conflito de horário, chama `UpdatePatient` para o paciente da consulta, atualiza a consulta e recalcula o valor final, tudo na mesma transação.

As validações de negócio disparam `SIGNAL SQLSTATE '45000'` com uma mensagem e um `MYSQL_ERRNO`, que a API converte em resposta HTTP: `50400` → 400, `50404` → 404, `50409` → 409 (conflito de horário).

### Triggers

| Trigger | Efeito |
| --- | --- |
| `trg_before_delete_usuario` | Remove consultas, pacientes e sessões do usuário antes de excluí-lo e registra no log. |
| `trg_before_update_paciente_cpf` | Impede a alteração do CPF do paciente (erro 400). |
| `trg_before_delete_paciente` | Remove as consultas do paciente antes de excluí-lo e registra no log. |
| `trg_after_update_usuario_senha` | Ao trocar a senha, revoga as sessões abertas e registra no log. |

## API

API REST em .NET 8. Em ambiente de desenvolvimento, a documentação Swagger fica em <http://localhost:5228/swagger>. Para testar as rotas protegidas, faça login em `POST /Auth/login` e cole o token no botão **Authorize**.

No Docker, as mesmas rotas ficam sob `https://localhost/api` (ex.: `https://localhost/api/Auth/login`) e o Swagger não é publicado.

### Endpoints

| Método | Rota | Autenticação | Descrição |
| --- | --- | :---: | --- |
| POST | `/Auth/login` | — | Login com CPF e senha; retorna o token JWT |
| POST | `/Auth/logout` | ✔ | Revoga o token atual |
| POST | `/Auth/recuperar-senha` | — | Envia o código de recuperação por e-mail |
| PUT | `/Auth/atualizar-senha` | — | Define nova senha usando o código recebido |
| POST | `/Usuario/convite/validar` | — | Confere o token do convite e devolve o e-mail convidado |
| POST | `/Usuario` | — | Cria a conta a partir de um convite válido (o convite é invalidado) |
| GET | `/Usuario/{id}` | ✔ | Obtém um usuário (apenas o próprio) |
| PUT | `/Usuario/{id}` | ✔ | Atualiza telefone e e-mail |
| DELETE | `/Usuario/{id}` | ✔ | Exclui o usuário e seus dados |
| GET | `/Usuario/{id}/QtdPacientes` | ✔ | Quantidade de pacientes do usuário |
| PATCH | `/Paciente/{id}/StatusPagamento` | ✔ | Corpo `{ "adimplente": true \| false }`: marca o paciente como `Adimplente` ou `Inadimplente` e devolve o valor gravado |
| DELETE | `/Paciente/{id}` | ✔ | Exclui o paciente e suas consultas |
| GET | `/Consulta` | ✔ | Dados completos das consultas e pacientes do usuário logado |
| GET | `/Consulta/GetTableData` | ✔ | Linhas da tabela da tela principal (paciente, telefone, data e pagamento) |
| GET | `/Consulta/{id}/Valor` | ✔ | Valor final de uma consulta |
| POST | `/Consulta` | ✔ | Cadastra o paciente e agenda a consulta numa única transação; retorna `idPaciente` e `idConsulta` |
| POST | `/Consulta/Lote` | ✔ | Agenda até 100 consultas; 201 se todas foram criadas, 207 se alguma falhou (com o resultado de cada item) |
| POST | `/Consulta/FinancialAnalysis` | ✔ | Corpo `{ "inicio", "fim" }`: dados do gráfico de receita do período |
| POST | `/Consulta/confirmar` | — | Corpo `{ "token" }` (do link do lembrete): confirma a consulta e avisa a tela do profissional; 404 se o link for inválido ou a consulta já tiver passado |
| PUT | `/Consulta/{id}` | ✔ | Atualiza a consulta e os dados do paciente (nome, telefone, CEP, logradouro, número, bairro e situação do pagamento) numa única transação |
| DELETE | `/Consulta/{id}` | ✔ | Exclui uma consulta |
| GET | `/Cep/{cep}` | ✔ | Consulta o CEP no ViaCEP e devolve `{ logradouro, bairro }`; 400 se não tiver 8 dígitos, 404 se não existir, 502 se o ViaCEP estiver indisponível |
| POST | `/Lembrete/executar-agora` | ✔ | Envia agora os lembretes das consultas de amanhã, sem esperar o horário |
| POST | `/Developer` | — | Cadastra um desenvolvedor (**só em Development**; em produção use `criar-developer`) |
| POST | `/Developer/login` | — | Login do desenvolvedor; retorna o token de desenvolvedor |
| POST | `/Developer/logout` | Dev | Revoga o token de desenvolvedor |
| POST | `/Usuario/convite` | Dev | Corpo `{ "email" }`: cria um convite e devolve o link de cadastro, sem enviar e-mail (**só em Development**) |
| DELETE | `/Consulta/DeleteALL` | Dev | Apaga **todas** as consultas, para limpar dados de teste (**só em Development**) |

Na coluna Autenticação, ✔ é o token de um profissional (`POST /Auth/login`) e **Dev** é o token de desenvolvedor (`POST /Developer/login`). Um não vale no lugar do outro (403). As rotas marcadas como "só em Development" respondem 404 em produção.

**Tempo real:** o hub SignalR fica em `/hubs/consulta` (no Docker, `/api/hubs/consulta`) e exige o token do profissional. Ele envia o evento `ConsultaConfirmada { idConsulta }` quando um paciente confirma uma consulta.

Não existem `POST /Paciente` nem `PUT /Paciente/{id}`: o paciente é sempre cadastrado e editado junto com a consulta, em `POST /Consulta` e `PUT /Consulta/{id}`.

O arquivo [ConsultaMaisAPI.http](API/ConsultaMaisAPI/ConsultaMaisAPI/ConsultaMaisAPI.http) traz exemplos de requisições para a extensão *REST Client* do VS Code.

### Configuração (`appsettings.json`)

Os segredos **não** ficam no `appsettings.json` versionado (os campos estão vazios). Localmente, use `dotnet user-secrets`; no Docker, as variáveis do `.env` (formato `Secao__Chave`).

| Seção | Chaves | Uso | Obrigatório? |
| --- | --- | --- | --- |
| `ConnectionStrings` | `DefaultConnection` | Conexão com o MySQL (`ConsultaMais`) | **Sim** |
| `Jwt` | `Issuer`, `Audience`, **`Key`** (32+ caracteres), `ExpiraEmMinutos` | Emissão e validação do token | **Sim** (`Key`) |
| `Smtp` | `Host`, `Port`, `EnableSsl`, `User`, **`Password`**, `From`, `FromName` | E-mails de recuperação de senha e de convite | Só para e-mails |
| `RecuperacaoSenha` | `CodigoExpiraEmMinutos` | Validade do código de recuperação | Não (padrão 15) |
| `Convite` | `UrlCadastro`, `ExpiraEmHoras` | Link enviado no e-mail de convite e sua validade | Não (padrão 48 h) |
| `Confirmacao` | `UrlConfirmacao` | Endereço da página de confirmação enviado no lembrete | Não (no Docker vem de `DOMINIO`) |
| `Gemini` | `Model`, **`ApiKey`** | Texto dos lembretes | Não (usa texto padrão) |
| `Evolution` | `BaseUrl`, `Instance`, **`ApiKey`** | Envio dos lembretes por WhatsApp | Só para lembretes |
| `Lembrete` | `Ativo`, `HoraEnvio`, `IntervaloMinutos`, `PausaEntreEnviosSegundos` | Worker de lembretes | Não |
| `Cors` | `Origens` | Origens liberadas no CORS | Não (padrão `http://localhost:4200` e `http://localhost:3000`) |

## Front-end

Aplicação Angular com as telas:

| Rota | Tela | Acesso |
| --- | --- | --- |
| `/login` | Login com CPF e senha | Público |
| `/cadastro?convite=TOKEN` | Cadastro de novo usuário (só com convite válido) | Público |
| `/recuperar-senha` | Solicita o código de recuperação por e-mail | Público |
| `/atualizar-senha` | Informa o código e define a nova senha | Público |
| `/confirmar?token=TOKEN` | Confirmação da consulta pelo paciente (link do lembrete de WhatsApp) | Público |
| `/paciente` | Tabela de pacientes e consultas (com a situação da confirmação, atualizada em tempo real), modais de cadastro, edição e detalhes e gráfico de receita | Autenticado |

O `authGuard` bloqueia as rotas protegidas sem sessão, e o `authInterceptor` adiciona o cabeçalho `Authorization: Bearer <token>` em todas as requisições. A URL da API fica em [Front/src/app/api.config.ts](Front/src/app/api.config.ts): `http://localhost:5228` em desenvolvimento e `/api` no build de produção (Docker).

## Como executar

Há duas formas:

- **[Opção A: Docker](#opção-a-docker-recomendado)** — sobe tudo com um comando; só precisa do Docker.
- **[Opção B: desenvolvimento local](#opção-b-desenvolvimento-local)** — MySQL, API e front rodando direto na máquina, com Swagger e recarga automática.

Para colocar o sistema na internet, veja [Publicar na internet (AWS + DuckDNS)](#publicar-na-internet-aws--duckdns).

### Opção A: Docker (recomendado)

**Pré-requisitos:** [Docker Desktop](https://www.docker.com/products/docker-desktop/) instalado e aberto, e Git.

#### 1. Configurar o `.env` (só na primeira vez)

```bash
cp .env.example .env            # PowerShell: Copy-Item .env.example .env
```

Abra o `.env` e preencha:

| Variável | O que colocar | Obrigatório para rodar? |
| --- | --- | --- |
| `DOMINIO` | `localhost` no seu PC; no servidor, o domínio do site | Sim |
| `MYSQL_ROOT_PASSWORD`, `MYSQL_PASSWORD` | Senhas à sua escolha | Sim |
| `MYSQL_USER` | Usuário da API no MySQL (padrão `consultamais_api`) | Sim |
| `JWT_KEY` | Chave com 32 caracteres ou mais (ex.: `openssl rand -hex 32`) | Sim |
| `EVOLUTION_VERSAO`, `EVOLUTION_API_KEY`, `EVOLUTION_DB_PASSWORD` | Versão da imagem da Evolution API (padrão `v2.3.8`), chave e senha à sua escolha | Sim (o serviço sobe junto) |
| `SMTP_PASSWORD` | Senha de app do Gmail que envia os e-mails | Não: sem ela, recuperação de senha e convite por e-mail não funcionam |
| `GEMINI_API_KEY` | Chave do [Google AI Studio](https://aistudio.google.com/) | Não: sem ela, o lembrete usa um texto padrão |

> ⚠️ O `.env` contém senhas e é ignorado pelo Git. Não o compartilhe.

#### 2. Subir

```bash
docker compose up -d --build
docker compose ps
```

A primeira execução demora alguns minutos (baixa as imagens, compila o front e a API e cria o banco a partir de `DB/ScriptConsultaMais.sql`). Tudo certo quando os 5 serviços (`web`, `api`, `mysql`, `evolution-api`, `evolution-db`) aparecem como `Up` e o `mysql` como `(healthy)`.

#### 3. Criar o primeiro usuário

O banco começa vazio e não há cadastro público. Crie a conta pelo terminal:

```bash
docker compose exec -it api dotnet ConsultaMaisAPI.dll criar-usuario
```

Ou envie um convite por e-mail (precisa do SMTP configurado; se o e-mail falhar, o link é exibido no terminal):

```bash
docker compose exec api dotnet ConsultaMaisAPI.dll convidar email@exemplo.com
```

Para criar uma conta de desenvolvedor (usada só nas rotas de manutenção do modo de desenvolvimento):

```bash
docker compose exec -it api dotnet ConsultaMaisAPI.dll criar-developer
```

#### 4. Acessar

Abra <https://localhost>. Na primeira vez o navegador avisa sobre o certificado (em `localhost` o Caddy usa um certificado local): clique em **Avançado → Continuar**.

> `localhost:4200` **não** existe no Docker; ele só funciona no modo de desenvolvimento.

#### 5. Conectar o WhatsApp (opcional)

Necessário só para os lembretes. Faça uma vez; a conexão fica salva no volume do Docker.

1. Copie [Evolution.http](API/ConsultaMaisAPI/ConsultaMaisAPI/Evolution.http) para `Evolution.local.http` (ignorado pelo Git) e preencha o `apikey` com o `EVOLUTION_API_KEY` do `.env`.
2. Com a extensão *REST Client* do VS Code, execute a chamada **1** (cria a instância `consultamais`) e a **2** (gera o QR code; cole o campo `base64` na barra de endereços do navegador).
3. No celular: **WhatsApp → Dispositivos conectados → Conectar um dispositivo** e leia o QR code.
4. A chamada **3** deve responder `"state": "open"`.

#### Comandos do dia a dia

| Quero... | Comando |
| --- | --- |
| Rodar o projeto | `docker compose up -d` |
| Rodar depois de mudar o código | `docker compose up -d --build` |
| Ver se está rodando | `docker compose ps` |
| Ver os logs da API | `docker compose logs api --tail 50` (ou `-f` para acompanhar) |
| Pausar / retomar | `docker compose stop` / `docker compose start` |
| Desligar (mantém os dados) | `docker compose down` |
| Apagar **tudo** e começar do zero | `docker compose down -v` ⚠️ apaga o banco e a conexão do WhatsApp |

#### Problemas comuns

- *"error during connect" / "Docker daemon is not running":* abra o Docker Desktop e espere ele terminar de iniciar.
- *`api` como `Restarting` ou `Exited`:* veja o motivo com `docker compose logs api --tail 50` (geralmente `JWT_KEY` curta ou senha do MySQL errada).
- *Mudou a senha do MySQL no `.env` depois da primeira execução e a API não conecta:* o banco só é criado na primeira vez, com as senhas daquela época. Volte às senhas antigas ou recrie com `docker compose down -v` (apaga os dados).
- *Link do convite abre `localhost:4200`:* o convite foi gerado pela API de desenvolvimento. Gere de novo com `docker compose exec api ...`.
- *Lembrete falha e o log da API mostra `Evolution API respondeu 401`:* o `apikey` usado não é o `EVOLUTION_API_KEY` do `.env`.
- *Log mostra `404 ... instance does not exist`:* a instância `consultamais` ainda não foi criada (chamada **1** do `Evolution.http`).
- *Log mostra `400 ... bad-request`, com o WhatsApp conectado (`"state": "open"`):* a versão da Evolution API ficou incompatível com o WhatsApp, que muda o protocolo com frequência. Atualize `EVOLUTION_VERSAO` no `.env` para a versão mais recente ([tags no Docker Hub](https://hub.docker.com/r/evoapicloud/evolution-api/tags)) e rode `docker compose pull evolution-api && docker compose up -d evolution-api`. A conexão do WhatsApp continua salva.

### Opção B: desenvolvimento local

**Pré-requisitos:**

- [MySQL 8](https://dev.mysql.com/downloads/)
- [.NET 8 SDK](https://dotnet.microsoft.com/download/dotnet/8.0)
- [Node.js](https://nodejs.org/) 22 (com npm 10) — o Angular CLI é instalado pelo `npm install`

#### 1. Banco de dados

Crie o banco (⚠️ apaga um `ConsultaMais` existente):

```bash
mysql -u root -p < DB/ScriptConsultaMais.sql
```

Crie um usuário para a API com permissão apenas de executar as procedures:

```sql
CREATE USER 'consultamais_api'@'localhost' IDENTIFIED BY 'troque-esta-senha';
GRANT EXECUTE ON ConsultaMais.* TO 'consultamais_api'@'localhost';
```

#### 2. API

Configure os segredos com `dotnet user-secrets` (ficam no perfil do seu usuário, fora do repositório; o projeto já tem o `UserSecretsId`, então não é preciso rodar `init`):

```bash
cd API/ConsultaMaisAPI/ConsultaMaisAPI
dotnet user-secrets set "ConnectionStrings:DefaultConnection" "Server=127.0.0.1;Database=ConsultaMais;User Id=consultamais_api;Password=troque-esta-senha;"
dotnet user-secrets set "Jwt:Key" "<chave-com-pelo-menos-32-caracteres>"

# Opcionais
dotnet user-secrets set "Smtp:Password" "<senha-de-app-do-gmail>"     # e-mails de recuperação de senha e convite
dotnet user-secrets set "Gemini:ApiKey" "<chave-do-google-ai-studio>"  # texto dos lembretes
dotnet user-secrets set "Evolution:ApiKey" "<chave-da-evolution>"      # envio pelo WhatsApp
dotnet user-secrets set "Lembrete:Ativo" "false"                       # desliga o worker se não for usar WhatsApp
```

Crie o primeiro usuário e suba a API:

```bash
dotnet run -- criar-usuario
dotnet run --launch-profile http
```

Para usar as rotas de manutenção (`POST /Usuario/convite`, `DELETE /Consulta/DeleteALL`) pelo Swagger, crie uma conta de desenvolvedor com `dotnet run -- criar-developer`, faça login em `POST /Developer/login` e use esse token no **Authorize**.

A API sobe em <http://localhost:5228> e o Swagger em <http://localhost:5228/swagger>.

Para testar os lembretes localmente, suba só a Evolution API pelo Docker (com o `.env` configurado, veja a Opção A) e conecte o WhatsApp como no passo 5 da Opção A:

```bash
docker compose up -d evolution-api evolution-db
```

#### 3. Front-end

Em outro terminal:

```bash
cd Front
npm install
npm start
```

Acesse <http://localhost:4200> e entre com o CPF e a senha criados no passo 2.

> O arquivo `.npmrc` ativa `legacy-peer-deps`, que contorna um erro do npm 10 (`Cannot read properties of null (reading 'edgesOut')`) ao resolver as dependências.

Outros comandos do front-end: `npm run build` (gera a versão de produção em `dist/`) e `npm test` (testes com Vitest).

## Publicar na internet (AWS + DuckDNS)

Para testes e para a apresentação, o sistema roda numa VM na nuvem com o mesmo `docker-compose.yml` da Opção A. O descritivo do ambiente está em [Ambiente_de_Nuvem_ConsultaMais.docx](Documento%20de%20Requisitos%20e%20Testes/Ambiente_de_Nuvem_ConsultaMais.docx).

| Peça | Serviço |
| --- | --- |
| Servidor | AWS EC2 `c7i-flex.large` (2 vCPUs, 4 GB), Ubuntu Server 24.04, pago com os créditos do *Free plan* |
| IP fixo | IP elástico da AWS |
| Domínio | Subdomínio gratuito do [DuckDNS](https://www.duckdns.org) apontando para o IP elástico |
| HTTPS | Caddy, com certificado do Let's Encrypt obtido sozinho a partir do `DOMINIO` do `.env` |

**Resumo dos passos:**

1. Crie a VM no EC2 com um grupo de segurança que libera **80 e 443 para todos** e **22 (SSH) só para o seu IP**. Não abra 3306, 5432 nem 8080.
2. Associe um **IP elástico** à VM e aponte o subdomínio do DuckDNS para ele.
3. Entre na VM (`ssh -i chave.pem ubuntu@IP`), instale o Docker (`curl -fsSL https://get.docker.com | sudo sh`) e clone o repositório.
4. Crie o `.env` com `DOMINIO=seu-subdominio.duckdns.org` e senhas geradas com `openssl rand -hex 32`. Preencha **todas** as senhas antes do primeiro `up`: os bancos gravam as senhas na criação.
5. Suba com `docker compose up -d --build` e crie o primeiro usuário com `docker compose exec -it api dotnet ConsultaMaisAPI.dll criar-usuario`.
6. **WhatsApp:** a Evolution API só escuta em `127.0.0.1:8080` no servidor. Para ler o QR code, abra um túnel SSH a partir do seu PC e use o `Evolution.http` normalmente, com `http://localhost:8080` e o `EVOLUTION_API_KEY` **do `.env` do servidor**:

   ```bash
   ssh -i chave.pem -L 8080:localhost:8080 ubuntu@IP_DO_SERVIDOR
   ```

7. Para testar o lembrete, use `POST https://SEU-DOMINIO/api/Lembrete/executar-agora` com o token de um usuário.

**Para atualizar o servidor** depois de mudar o código: `git pull` e `docker compose up -d --build` na VM.

**Problemas comuns no servidor:**

- *`ssh` dá `Connection timed out`:* o IP da sua internet mudou e a regra da porta 22 ainda tem o IP antigo. No grupo de segurança, edite a regra SSH e escolha **Meu IP** de novo.
- *REST Client mostra "The connection was rejected" ao usar o `Evolution.http`:* o túnel SSH não está aberto. A janela do `ssh -L` precisa estar no prompt da VM (`ubuntu@...:~$`).
- *A Evolution responde `401` pelo túnel:* a chave usada é a do `.env` do seu PC, e não a do servidor.
- *O site parou de abrir depois de desligar e ligar a VM:* sem IP elástico, o IP público muda a cada inicialização.

> ⚠️ Desligue a VM (**Interromper**, nunca **Encerrar**) quando não estiver usando, para não gastar o crédito. Os dados ficam no disco e o sistema sobe sozinho ao ligar de novo.

## Segurança

- **Senhas** são guardadas como hash PBKDF2 com salt (`PasswordHasher` do ASP.NET Core Identity), gerado na API; o banco nunca recebe a senha em texto puro.
- **Códigos de recuperação e tokens de convite** são guardados como hash SHA-256, com validade; o código tem limite de 5 tentativas e o convite é de uso único.
- **Sessões JWT** são registradas na tabela `sessao`; a cada requisição a API confere se o token não foi revogado (logout ou troca de senha) nem expirou.
- **Dois tipos de token:** o token de desenvolvedor leva um claim próprio e só é aceito nas rotas de manutenção; nas rotas dos profissionais ele é recusado (403), e o token de profissional também não abre as rotas de desenvolvedor. As rotas de manutenção só existem em ambiente de desenvolvimento.
- **Link de confirmação:** o token enviado no WhatsApp é aleatório e guardado só como hash SHA-256. A página pública recebe apenas os dados que o paciente já viu na mensagem, e o link deixa de valer quando a consulta é remarcada ou já passou.
- **Isolamento de dados:** todas as procedures de paciente e consulta filtram pelo usuário logado; registros de outro usuário são tratados como inexistentes.
- **Menor privilégio no banco:** o usuário da API só tem permissão de `EXECUTE` nas procedures, sem acesso direto às tabelas.
- **Rate limiting** nas rotas públicas de login, recuperação de senha e cadastro por convite.
- **SQL Injection:** além do uso de procedures parametrizadas, um filtro global valida, nas requisições `POST` e `PUT`, os campos de CPF, e-mail, senha e confirmação de senha (marcados com `[ValidarSqlInjection]`).
- **Exposição no Docker:** só o Caddy (portas 80/443) é publicado; API, MySQL e PostgreSQL ficam apenas na rede interna, e a Evolution API só em `127.0.0.1`.
- **Servidor na nuvem:** o grupo de segurança da AWS libera 80/443 para todos e o SSH (22) só para o IP do administrador, com acesso por chave (`.pem`), sem senha. A Evolution API é acessada apenas por túnel SSH.
- **Auditoria:** logins, falhas de login, recuperações de senha e exclusões ficam registrados na tabela `logger`.

> ⚠️ Não publique credenciais reais no repositório: use `dotnet user-secrets` localmente e o `.env` no Docker. O `.gitignore` já exclui `.env`, `*.pem`, `*.key`, `*.local.http` e `secrets.json`.

<details>
<summary>Migração de um servidor com o nome antigo (ASoftware)</summary>

O projeto se chamava **ASoftware**. Em um servidor que já rodava com esse nome, faça o seguinte antes de subir a versão nova:

- **Volumes do Docker:** o projeto do compose agora se chama `consultamais`, então os volumes passam a ser `consultamais_*` em vez de `asoftware_*`. Se você subir sem migrar, o banco aparece vazio. Copie os dados de cada volume antigo para o novo (ou faça dump/restore do MySQL) antes de rodar `docker compose up`:

  ```bash
  docker compose -p asoftware down
  for v in mysql_data evolution_instances evolution_pg caddy_data caddy_config; do
    docker volume create consultamais_$v
    docker run --rm -v asoftware_$v:/de -v consultamais_$v:/para alpine sh -c "cp -a /de/. /para/"
  done
  ```

- **Usuário MySQL:** o `.env.example` agora sugere `consultamais_api`. Se você copiou o volume antigo, mantenha no `.env` o usuário que já existe nele (`asoftware_api`) ou crie o usuário novo no MySQL.
- **WhatsApp (Evolution):** a instância padrão agora é `consultamais`. Crie a instância e leia o QR code de novo (veja `Evolution.http`).
- **JWT:** o Issuer e a Audience mudaram (`ConsultaMaisAPI` / `ConsultaMaisFront`), então quem estava logado precisa entrar de novo.

</details>

## Licença

Distribuído sob a licença MIT, que vale para todo o repositório (API, DB e Front). Veja o arquivo [LICENSE](LICENSE).
