# Saúde Fácil

**Uma experiência educacional para aproximar clientes e farmácias de bairro.**

[![CI](https://github.com/JTBCode86/saude-facil/actions/workflows/ci.yml/badge.svg?branch=main)](https://github.com/JTBCode86/saude-facil/actions/workflows/ci.yml)
[![Cobertura no Codecov](https://codecov.io/github/JTBCode86/saude-facil/graph/badge.svg?branch=main)](https://app.codecov.io/github/JTBCode86/saude-facil)
![Licença não declarada](https://img.shields.io/badge/licen%C3%A7a-n%C3%A3o%20declarada-lightgrey)
![.NET 10](https://img.shields.io/badge/.NET-10-512BD4?logo=dotnet)
![SQL Server 2022](https://img.shields.io/badge/SQL%20Server-2022-CC2927)
![Docker Compose](https://img.shields.io/badge/Docker-Compose-2496ED?logo=docker)

> **Projeto educacional:** pedidos, pagamentos e receitas são simulações.
> Não use dados pessoais ou receitas reais.

## Sumário

- [Visão geral do domínio](#visão-geral-do-domínio)
- [Arquitetura](#arquitetura)
- [Fluxo de informação](#fluxo-de-informação)
- [Demonstrações por perfil](#demonstrações-por-perfil)
- [Como executar](#como-executar)
- [Estrutura do repositório](#estrutura-do-repositório)
- [Testes e cobertura](#testes-e-cobertura)
- [Trade-offs de arquitetura](#trade-offs-de-arquitetura)
- [Utilização de IA](#utilização-de-ia)
- [Licença e autoria](#licença-e-autoria)

## Visão geral do domínio

O Saúde Fácil explora um catálogo compartilhado para ajudar clientes a localizar
produtos e comparar preços cadastrados por farmácias de bairro.

- **Visitante:** pesquisa por nome ou descrição, filtra por categoria, consulta
  farmácias próximas e compara produtos escolhidos manualmente.
- **Cliente:** cadastra-se, monta um carrinho, simula um pedido e consulta seu
  histórico. O valor original do pedido é preservado após cancelamentos.
- **Farmácia:** importa planilhas, consulta, edita ou desativa seus produtos e
  acompanha apenas sua parte dos pedidos. Pode concluí-la ou cancelá-la; o
  cancelamento devolve ao estoque somente os itens daquela farmácia.

Um pedido pode envolver várias farmácias, cada uma com status independente. O
status geral permanece pendente enquanto alguma parte estiver pendente e pode
ser parcialmente concluído. A comparação não determina equivalência entre
medicamentos; confira nome, dosagem, apresentação e quantidade.

**Fora do escopo:** cobrança e entrega reais; envio, armazenamento ou validação
de receitas; orientação clínica; notificações automáticas; auditoria dedicada;
e recuperação de senha por e-mail. O assistente responde com regras locais
sobre o uso do site: não é uma IA conversacional nem fornece orientação médica.

## Arquitetura

```mermaid
flowchart LR
    U["Cliente / farmácia"] --> WEB["WebUI: ASP.NET Core MVC + Razor"]
    WEB --> APP["Application: serviços e DTOs"]
    APP --> DOM["Domain: entidades e regras"]
    APP --> INF["Infrastructure: EF Core e repositórios"]
    INF --> DOM
    INF --> DB[("SQL Server 2022")]
    WEB --> DB
    WEB --> KEYS[("Volume local: chaves de autenticação")]
    CI["GitHub Actions"] --> CODECOV["Codecov: relatório Cobertura"]
```

O diagrama mostra as principais dependências, não todas as chamadas: alguns
controllers da WebUI consultam diretamente o contexto EF Core. O banco contém
catálogo, contas, pedidos e sessões/carrinhos; o volume `data_keys` preserva
as chaves usadas pelos cookies no Compose local. O navegador obtém Bootstrap e
ícones por CDN; o assistente funciona no próprio navegador. O Codecov recebe
relatórios de cobertura do CI, não mensagens do assistente.

| Componente | Responsabilidade |
| --- | --- |
| `SaudeFacil.WebUI` | Controllers, autenticação por cookie e claims, Razor e interface. |
| `SaudeFacil.Application` | Serviços, validação de casos de uso e DTOs. |
| `SaudeFacil.Domain` | Entidades, estoque e regras de pedidos por farmácia. |
| `SaudeFacil.Infrastructure` | EF Core, migrações, repositórios e SQL Server. |
| `tests` | Testes .NET/SQL Server, testes JavaScript e Playwright. |

O repositório contém `Dockerfile` e `compose.yaml` na raiz; projetos e testes
ficam em `src/SaudeFacil`.

## Fluxo de informação

![Animação: farmácia importa estoque, cliente seleciona itens, aplicação valida, SQL Server salva e perfis consultam o resultado](docs/media/fluxo-pedido.gif)

1. A farmácia importa produtos e estoque; a prévia é validada antes da gravação.
2. O cliente adiciona produtos ao carrinho, armazenado na sessão SQL.
3. Na confirmação, o servidor consulta os produtos atuais, valida disponibilidade
   e recalcula o valor. Pedido, itens e alteração de estoque são persistidos juntos;
   conflitos de concorrência impedem a conclusão.
4. O cliente vê a confirmação e o histórico; cada farmácia consulta sua parte.
   Conclusão ou cancelamento é definitivo. O cancelamento atualiza o status e
   devolve os itens correspondentes ao estoque.

Não há trilha de auditoria dedicada nem envio automático de notificações.

## Demonstrações por perfil

Gravações curtas da aplicação real em ambiente isolado, com contas e dados
fictícios. Os GIFs não representam pagamentos ou receitas reais.

### Cliente

Produto no catálogo → carrinho → confirmação simulada → histórico.

![Demonstração do cliente adicionando um produto e confirmando um pedido simulado](docs/media/demo-cliente.gif)

### Farmácia

Edição de estoque → produto atualizado → consulta de pedido pendente.

![Demonstração da farmácia editando estoque e consultando pedidos](docs/media/demo-farmacia.gif)

### Comparação de preços

Pesquisa → seleção manual → gráfico com preços cadastrados. A comparação é
pública e não determina equivalência entre medicamentos.

![Demonstração da pesquisa e comparação de preços em duas farmácias](docs/media/demo-comparacao.gif)

## Como executar

### Pré-requisitos

- Docker com containers Linux e Docker Compose v2 para o ambiente local.
- A imagem SQL Server 2022 Developer exige ambiente Linux x86-64 compatível e
  licença apropriada para desenvolvimento/testes.
- Para execução sem Docker ou testes .NET: SDK .NET 10.
- Para testes JavaScript e de navegador: Node.js 18 ou superior; o CI usa Node 22.

### Docker Compose

Clone o repositório, entre na pasta e copie o exemplo de configuração:

```powershell
git clone https://github.com/JTBCode86/saude-facil.git
Set-Location .\saude-facil
Copy-Item .env.example .env
# Edite .env e preencha MSSQL_SA_PASSWORD.
docker compose up --build -d
docker compose logs -f web
```

`MSSQL_SA_PASSWORD` deve ter pelo menos oito caracteres, com maiúsculas,
minúsculas, números e símbolos. Para evitar problemas no `.env` e na connection
string, use letras, números e símbolos como `!`, `@`, `#`, `%` ou `-`, sem
espaços. Não compartilhe nem versione o `.env`.

Acesse <http://localhost:8080>; `WEB_PORT` no `.env` altera a porta local.
O SQL Server não é publicado no host. O serviço `preparar` aplica migrações e
insere exemplos apenas quando as tabelas da aplicação estão vazias. As contas
de farmácias de exemplo vêm desativadas: cadastre uma conta fictícia ou use o
comando de redefinição abaixo.

Para parar e remover os containers, preservando volumes e dados:

```powershell
docker compose down
```

**`docker compose down -v` apaga os volumes, inclusive o banco.** A senha do
SQL Server é definida na primeira inicialização do volume; alterar o `.env`
depois não altera a senha já armazenada.

O Compose usa HTTP local, `Development`, SQL Server Developer, conta `sa` e
certificado do banco sem validação. Não exponha essa configuração na rede nem
a utilize em produção. O GitHub Pages hospeda conteúdo estático e não executa
esta aplicação ASP.NET Core ou o SQL Server.

### Execução sem Docker

Configure um SQL Server de desenvolvimento e a connection string
`ConnectionStrings__DefaultConnection` no ambiente. Na raiz:

```powershell
dotnet restore .\src\SaudeFacil\SaudeFacil.sln
$env:ASPNETCORE_ENVIRONMENT = 'Development'
dotnet run --project .\src\SaudeFacil\src\SaudeFacil.WebUI -- --preparar-demo
dotnet run --project .\src\SaudeFacil\src\SaudeFacil.WebUI
```

Use o endereço informado no terminal. Para aplicar apenas migrações, sem seed,
execute `dotnet run --project .\src\SaudeFacil\src\SaudeFacil.WebUI -- --migrar`.
Faça backup antes de atualizar bancos existentes; não execute versões antigas
e novas simultaneamente.

Clientes antigos mantêm a senha legada até o primeiro login bem-sucedido,
quando ela é migrada para hash. Farmácias com senha legada e contas de exemplo
ficam desativadas até a redefinição interativa. Com o banco do Compose ativo:

```powershell
docker compose run --rm --no-deps web --redefinir-senha-farmacia
```

### Importação de estoque

O arquivo `.xlsx` aceita até 5 MB, 5.000 linhas de produtos e 50 MB
descompactados. A prévia identifica linhas inválidas e só os produtos válidos
são importados após confirmação; ela expira após 30 minutos. Categorias e
produtos são gravados em uma transação.

| Nome | Categoria | Descricao | Preco | Estoque | ExigeReceita |
| --- | --- | --- | --- | --- | --- |
| Produto Exemplo | Categoria Exemplo | Apresentação fictícia | 18.20 | 50 | false |

`ExigeReceita` aceita `sim`, `não`, `true`, `false`, `1` ou `0`. Preços em
texto aceitam ponto ou vírgula decimal, sem separador de milhar; células
numéricas do Excel também são aceitas.

## Estrutura do repositório

```text
.
├── .github/workflows/ci.yml             # Integração contínua e cobertura
├── .env.example                         # Exemplo de configuração local
├── compose.yaml                         # Serviços de desenvolvimento
├── Dockerfile                           # Imagem da aplicação
├── docs/media/                          # Demonstrações e fluxo animado
├── README.md
└── src/SaudeFacil/
    ├── SaudeFacil.sln
    ├── src/
    │   ├── SaudeFacil.Domain/           # Entidades, contratos e regras
    │   ├── SaudeFacil.Application/      # Serviços e DTOs
    │   ├── SaudeFacil.Infrastructure/   # Persistência e migrações
    │   └── SaudeFacil.WebUI/            # Controllers, views e arquivos web
    └── tests/
        ├── SaudeFacil.UnitTests/        # Testes .NET e integração SQL
        ├── browser/                     # Testes Playwright
        ├── chatbot.test.cjs             # Testes do assistente
        └── login-rate-limit.test.cjs    # Teste do limite de login
```

Arquivos gerados e configurações privadas locais foram omitidos da árvore.

## Testes e cobertura

Na raiz, execute os testes .NET sem os de integração:

```powershell
dotnet test .\src\SaudeFacil\tests\SaudeFacil.UnitTests\SaudeFacil.UnitTests.csproj --filter 'FullyQualifiedName!~SqlServerIntegrationTests'
node .\src\SaudeFacil\tests\chatbot.test.cjs
```

Os testes de integração precisam de um SQL Server **exclusivo para testes**,
acessível pelo host, com permissão para criar e apagar bancos temporários.
O Compose padrão não publica a porta SQL no host. Configure a connection string
na sessão e execute:

```powershell
$env:SAUDEFACIL_TEST_SQLSERVER = Read-Host 'Connection string do SQL Server exclusivo para testes'
dotnet test .\src\SaudeFacil\tests\SaudeFacil.UnitTests\SaudeFacil.UnitTests.csproj --filter 'FullyQualifiedName~SqlServerIntegrationTests'
Remove-Item Env:\SAUDEFACIL_TEST_SQLSERVER
```

Nunca use banco de produção. Sem a variável, os testes de integração são
ignorados; o CI usa um SQL Server isolado. O comando de cobertura abaixo inclui
integração quando a variável estiver configurada:

```powershell
dotnet test .\src\SaudeFacil\tests\SaudeFacil.UnitTests\SaudeFacil.UnitTests.csproj --collect "XPlat Code Coverage" --settings .\src\SaudeFacil\tests\SaudeFacil.UnitTests\coverlet.runsettings --results-directory .\TestResults
```

O Coverlet cria `coverage.cobertura.xml` em uma subpasta de `TestResults`.
Para testes de navegador, prepare uma base **exclusiva de testes** com
permissão para criar e alterar tabelas. Em um terminal na raiz:

```powershell
$env:ConnectionStrings__DefaultConnection = Read-Host 'Connection string do banco exclusivo para navegador'
$env:ASPNETCORE_ENVIRONMENT = 'Development'
$env:ASPNETCORE_URLS = 'http://127.0.0.1:18770'
dotnet run --no-launch-profile --project .\src\SaudeFacil\src\SaudeFacil.WebUI -- --preparar-demo
dotnet run --no-build --no-launch-profile --project .\src\SaudeFacil\src\SaudeFacil.WebUI
```

Em outro terminal, execute os testes. Para usar outro endereço local, configure
`SAUDEFACIL_BROWSER_URL` nesse terminal:

```powershell
Set-Location .\src\SaudeFacil\tests\browser
npm ci
npx playwright install chromium
npm test
```

O teste de limite de login inicia sua própria instância em porta local livre:
`node .\src\SaudeFacil\tests\login-rate-limit.test.cjs`, a partir da raiz.

**Selos:** CI mostra o último resultado do workflow na `main`; Codecov mostra
a cobertura processada para essa branch, que pode mudar a cada execução. O
relatório mede os assemblies carregados pelos testes .NET e exclui
`*.Designer.cs` e `*ModelSnapshot.cs` gerados em `Migrations`; as migrações
permanecem incluídas. O Codecov contabiliza separadamente linhas parcialmente
cobertas, de modo que seu percentual pode diferir do total de linhas cobertas
do Coverlet. Não mede a interface nem os testes de navegador. O envio
ao Codecov acontece em job separado: suas falhas não alteram o job de testes;
as regras de proteção da branch definem o que bloqueia o merge.

## Trade-offs de arquitetura

| Escolha | Benefício e custo | Em produção ou escala |
| --- | --- | --- |
| MVC e camadas em um único processo | Simples de executar e estudar; a WebUI também acessa o contexto EF diretamente. | Avaliar fronteiras, modularidade e testes adicionais conforme a necessidade. |
| SQL Server e EF Core | Persistência transacional e controle de concorrência para pedidos; dependência de um banco SQL Server. | Planejar backups, migrações, disponibilidade e monitoramento. |
| Sessões no SQL e chaves em volume local | Carrinho e cookies sobrevivem à recriação dos containers locais; as chaves não estão protegidas por um cofre. | Usar armazenamento compartilhado e proteção adequada de chaves. |
| Limite de login em memória | Fácil de demonstrar; limite por IP é local à instância e reinicia com ela. | Configurar proxies confiáveis e limitador compartilhado. |
| Comparação manual e chat por regras | Evita presumir equivalência ou fornecer orientação clínica; a cobertura das respostas é limitada. | Definir requisitos, avaliação e supervisão apropriados antes de ampliar o escopo. |
| Pagamentos e receitas simulados | Permite estudar o fluxo sem processar cobranças ou documentos reais. | Integrações reais exigiriam segurança, privacidade e conformidade específicas. |

O Compose e os dados de exemplo são apenas para desenvolvimento. Publicação
externa exige infraestrutura própria, banco persistente, preparação controlada
de migrações, gestão de segredos e revisão de segurança; não há deploy público
configurado por este README.

## Utilização de IA

O projeto foi desenvolvido em contexto educacional de aulas de IA. Assistentes
de IA foram usados como apoio à análise, edição de código e documentação e
elaboração de testes. Suas sugestões podem conter erros e não substituem o
julgamento de quem mantém o projeto.

Alterações devem receber revisão humana de requisitos, código e resultados,
especialmente em regras de saúde, segurança e dados pessoais. Os testes .NET,
SQL Server, JavaScript e Playwright descritos acima dão evidência verificável,
mas não provam ausência de falhas. A pessoa mantenedora decide o que aceitar,
executar e publicar e é responsável pelo uso e pela manutenção do sistema.

## Licença e autoria

Não há licença do projeto declarada na raiz do repositório; o selo não atribui
uma licença. Dependências podem ter suas próprias licenças.

Desenvolvido por **Gabrielle dos Santos Rodrigues**, supervisionado por
**Jean Barbosa**. Projeto educacional, versão V.0.1, documentação de 2026.
