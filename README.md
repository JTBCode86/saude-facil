# 🏥 Saúde Fácil — Marketplace & Comparador de Medicamentos Local

![ASP.NET Core](https://img.shields.io/badge/ASP.NET%20Core-10.0-512BD4?style=for-the-badge&logo=dotnet)
![Bootstrap](https://img.shields.io/badge/Bootstrap-5.3-7952B3?style=for-the-badge&logo=bootstrap)
![Entity Framework Core](https://img.shields.io/badge/Entity%20Framework-Core-512BD4?style=for-the-badge&logo=dotnet)
![Status](https://img.shields.io/badge/Status-Conclu%C3%ADdo-brightgreen?style=for-the-badge)

O **Saúde Fácil** é uma plataforma e marketplace web inteligente projetado para aproximar os consumidores de farmácias e drogarias de bairro. A solução permite que usuários pesquisem, comparem preços em tempo real, verifiquem a proximidade geográfica de estabelecimentos físicos e efetuem compras com diferentes opções de entrega e pagamento, ao mesmo tempo em que oferece às farmácias um ecossistema simplificado para gestão e importação em lote de inventário.

---

## 📌 Sumário
- [Visão Geral e Proposta de Valor](#-visão-geral-e-proposta-de-valor)
- [Principais Funcionalidades](#-principais-funcionalidades)
- [Arquitetura e Tecnologias](#-arquitetura-e-tecnologias)
- [Estrutura do Projeto](#-estrutura-do-projeto)
- [Como Executar o Projeto](#-como-executar-o-projeto)
  - [Pré-requisitos](#pré-requisitos)
  - [Passo a Passo (VS Code / CLI / Visual Studio)](#passo-a-passo-vs-code--cli--visual-studio)
  - [Configuração e Migração do Banco de Dados](#configuração-e-migração-do-banco-de-dados)
- [Importação de Estoque em Lote (Farmácias)](#-importação-de-estoque-em-lote-farmácias)
- [Autor](#-autor)

---

## 🎯 Visão Geral e Proposta de Valor

O comércio farmacêutico de bairro muitas vezes enfrenta desafios de visibilidade digital frente às grandes redes. O **Saúde Fácil** resolve essa assimetria centralizando o catálogo e estoque de drogarias locais em um único portal interativo.

A página **Sobre** apresenta a motivação e o contexto educacional do projeto,
bem como os limites das simulações.

### Objetivos do Sistema:
- **Para o Consumidor:** Encontrar medicamentos pelo menor preço, identificar drogarias mais próximas através de geolocalização por GPS/raio, gerenciar carrinho de compras e realizar checkout de forma simples.
- **Para a Farmácia Parceira:** Painel exclusivo protegido por autenticação com funcionalidade de carregamento massivo de produtos (Excel/`.xlsx`), integrando seu estoque físico diretamente com a vitrine digital.

---

## ⚙️ Principais Funcionalidades

1. **Vitrine & Catálogo Dinâmico:**
   - Exibição de medicamentos mais procurados, preços promocionais e detalhes do produto.
   - Filtragem por categorias como *Analgésicos e Térmicos*, *Anti-inflamatórios*, *Vitaminas e Suplementos*.

2. **Busca Avançada de Medicamentos:**
   - Pesquisa por nome comercial ou princípio ativo com contagem e filtragem de resultados em tempo real.
   - Comparação gráfica pública de produtos selecionados manualmente, com preços
     cadastrados e disponibilidade. Não há identificação automática de equivalência:
     confira apresentação, dosagem e quantidade. O preço não inclui frete.

3. **Geolocalização de Farmácias ("Mais Próximas"):**
   - Mapeamento dinâmico e cálculo de distância (em km) a partir do local atual do usuário, listando endereço completo e botão de acesso direto ao catálogo da loja.

4. **Autenticação & Perfis Segregados:**
   - Login unificado para clientes e estabelecimentos.
   - Cadastro segregado para **Clientes** (dados pessoais e endereço de entrega) e **Farmácias** (dados corporativos e CNPJ).
   - Limite de 10 envios de login por IP a cada janela de 10 minutos, incluindo
     tentativas bem-sucedidas e inválidas. O limite é local à instância e reinicia
     com a aplicação; usuários da mesma rede podem compartilhar o limite.
     Atrás de proxy, o endereço visto pode ser o do proxy: para produção, configure
     proxies confiáveis e um limitador compartilhado antes de depender dessa proteção.

5. **Carrinho & Checkout Completo:**
   - Gestão de itens na sacola de compras persistida em sessão.
   - Histórico de pedidos disponível apenas ao cliente autenticado, com nome
     e preço dos itens preservados no momento da compra. Em pedidos anteriores
     à migração, o nome é preenchido com o nome cadastrado na data da migração.
   - Cálculo automático de frete/taxas conforme modalidade (*Entrega Rápida Delivery*).
   - Seleção da forma de pagamento e exibição de um número de pedido gerado
     pelo banco de dados. Pedidos antigos recebem números na migração, sem
     garantia de ordem cronológica; a sequência pode conter lacunas. A
     integração com um provedor de pagamentos ainda não está implementada.
   - Alterações concorrentes de estoque, preço, disponibilidade ou exigência
     de receita durante a finalização impedem o pedido; atualize e tente novamente.
   - Simulação educativa para medicamentos que exigem receita: nenhuma receita
     é enviada, armazenada ou validada.

6. **Módulo do Parceiro — Importação de Estoque em Lote:**
   - Upload de planilhas Excel (`.xlsx`) com validação de colunas (*Nome, Categoria, Descricao, Preco, Estoque, ExigeReceita*).
   - Consulta, edição e desativação dos produtos da própria farmácia.
   - Acompanhamento dos próprios pedidos por farmácia, com conclusão ou
     cancelamento definitivo; o cancelamento devolve somente os seus itens ao estoque.
     Em pedidos com várias farmácias, cada uma gerencia sua parte. O status geral
     permanece pendente até todas as partes terminarem e pode ser parcialmente concluído.
     Pedidos antigos herdam o status anterior por farmácia, sem alterar o estoque.
     O histórico mostra o valor original, sem recalcular cancelamentos.
   - Associação e bloqueio automático do ID do estabelecimento por meio de *Claims* de segurança.

7. **Assistente Virtual Local:**
   - Aceita perguntas digitadas sobre o site e adapta respostas para visitantes,
     clientes e farmácias. Usa regras locais, não uma IA conversacional.
   - Não envia mensagens a serviços externos nem fornece orientação médica.

---

## 🛠 Arquitetura e Tecnologias

A aplicação segue o padrão arquitetural **MVC (Model-View-Controller)** sobre a plataforma .NET.

* **Backend / Framework:** C# com .NET 10 SDK (ASP.NET Core MVC)
* **Persistência / ORM:** Entity Framework Core
* **Frontend:** Razor Views, HTML5, CSS3 e Bootstrap 5
* **Algoritmos Especiais:** Cálculo de distâncias geográficas via fórmula de Haversine (`GeoUtils.cs`)
* **Processamento de Arquivos:** Biblioteca de manipulação de planilhas `.xlsx` em C#
* **Autenticação:** ASP.NET Core Identity / Claims-Based Authentication

---

## 📁 Estrutura do Projeto

```
SaudeFacil/
├── Dockerfile
├── compose.yaml
└── src/SaudeFacil/
    ├── SaudeFacil.sln
    ├── src/
    │   ├── SaudeFacil.Domain/
    │   ├── SaudeFacil.Application/
    │   ├── SaudeFacil.Infrastructure/
    │   └── SaudeFacil.WebUI/
    └── tests/SaudeFacil.UnitTests/
```

---

## 🚀 Como Executar o Projeto

### Docker Compose (desenvolvimento local)

É necessário ter Docker Desktop com containers Linux e Docker Compose. O SQL Server
Developer exige licença apropriada para desenvolvimento/testes e um ambiente
compatível com sua imagem Linux x86-64.

Na raiz do repositório, copie `.env.example` para `.env` e preencha
`MSSQL_SA_PASSWORD` com uma senha privada: pelo menos oito caracteres, com
maiúsculas, minúsculas, números e símbolos. Para evitar problemas de
interpretação na connection string e no arquivo `.env`, use letras, números e
símbolos como `!`, `@`, `#`, `%` ou `-`, sem espaços. Não compartilhe nem
versione `.env`.

No PowerShell:

```powershell
Copy-Item .env.example .env
# Edite .env e defina MSSQL_SA_PASSWORD antes de continuar.
docker compose up --build -d
docker compose logs -f web
```

Acesse <http://localhost:8080>. Para mudar a porta local, altere `WEB_PORT` no
`.env` antes de subir os serviços. O SQL Server não é publicado no host.
Para parar os serviços, execute `docker compose down`; o volume `sql_data`
é preservado. **`docker compose down -v` apaga o banco e todos os seus dados.**
O SQL Server usa a senha configurada na primeira inicialização do volume;
alterar `.env` depois não altera a senha já armazenada no banco.

O Compose é destinado apenas ao desenvolvimento local: usa HTTP, o ambiente
`Development`, SQL Server Developer, a conta `sa` e um certificado do banco
sem validação. Não o exponha na rede nem use esta configuração em produção.
O serviço `preparar` aplica as migrações e insere dados de exemplo somente se
todas as tabelas da aplicação estiverem vazias; a aplicação web não executa
essas operações na inicialização. O pagamento e o fluxo de receitas são
simulados. Não envie dados pessoais ou receitas reais.

Carrinhos e sessões ficam no SQL Server; as chaves que protegem os cookies usam
o volume `data_keys`. Ambos sobrevivem à recriação dos containers, respeitado
o prazo de expiração da sessão. As chaves locais não são protegidas por um
cofre e essa configuração não é apropriada para produção.

### Publicação

O Compose acima não publica a aplicação na internet. A Vercel oferece execução
de aplicações .NET em containers, conforme seu
[guia de ASP.NET Core](https://vercel.com/kb/guide/dot-net-asp-net-on-vercel-with-docker),
mas a publicação deste projeto precisa de configuração própria: endereço e porta
da aplicação, SQL Server acessível e persistente, preparação controlada do banco
e armazenamento durável das chaves de autenticação. O filesystem de uma função
da Vercel não substitui os volumes locais do Compose. O limitador de login atual
também é local à instância.

Um deploy ou preview bem-sucedido não garante que o domínio de produção aponte
para ele. Em caso de 404, confira na Vercel o projeto, o domínio associado, o
deployment de produção e seus logs. Não configure o Compose de desenvolvimento
como ambiente público nem coloque credenciais no repositório.

### Execução sem Docker

### Pré-requisitos
* [.NET 10.0 SDK](https://dotnet.microsoft.com/download/dotnet/10.0) instalado na máquina.
* IDE de sua preferência: [Visual Studio 2022](https://visualstudio.microsoft.com/) ou [VS Code](https://code.visualstudio.com/) (com a extensão C# Dev Kit).
* SQL Server ou SQL Server LocalDB configurado na connection string.

### Passo a Passo (VS Code / CLI / Visual Studio)

1. **Clonar o Repositório:**
   ```bash
   git clone https://github.com/JTBCode86/saude-facil.git
   cd saude-facil
   cd src/SaudeFacil
   ```

2. **Restaurar Dependências:**
   ```bash
   dotnet restore
   ```

3. **Compilar a Aplicação:**
   ```bash
   dotnet build
   ```

4. **Preparar o banco de demonstração e executar:**
   ```bash
   dotnet run --project src/SaudeFacil.WebUI -- --preparar-demo
   dotnet run --project src/SaudeFacil.WebUI
   ```
   Acesse a aplicação no navegador através do endereço informado no terminal (ex: `https://localhost:7xxx` ou `http://localhost:5xxx`).

---

### Configuração e Migração do Banco de Dados

A preparação de demonstração exige o ambiente `Development`; ela aplica as
migrações e cria dados de exemplo apenas em um banco vazio. Para aplicar
somente as migrações, sem criar dados de exemplo, a partir de `src/SaudeFacil`:

```bash
dotnet run --project src/SaudeFacil.WebUI -- --migrar
```

Clientes cadastrados antes da migração ainda terão sua senha antiga no banco até
o primeiro login bem-sucedido, quando ela será substituída por um hash. Novos
cadastros já usam hash. Faça backup antes de atualizar e não execute versões
antigas e novas simultaneamente; a versão anterior não autentica senhas migradas.
Farmácias com hash válido continuam acessíveis. Senhas legadas em texto puro e
contas de exemplo ficam desativadas até uma pessoa administradora redefini-las
em um terminal interativo, sem colocar a senha na linha de comando:

```powershell
docker compose run --rm --no-deps web --redefinir-senha-farmacia
```

O banco deve estar em execução. Sem Docker, use
`dotnet run --project src/SaudeFacil.WebUI -- --redefinir-senha-farmacia`
a partir de `src/SaudeFacil`.

### Testes

Na raiz do repositório, execute:

```powershell
dotnet test .\src\SaudeFacil\tests\SaudeFacil.UnitTests\SaudeFacil.UnitTests.csproj
node .\src\SaudeFacil\tests\chatbot.test.cjs
dotnet build .\src\SaudeFacil\src\SaudeFacil.WebUI\SaudeFacil.WebUI.csproj
node .\src\SaudeFacil\tests\login-rate-limit.test.cjs
```

O teste de limite de login inicia uma instância temporária em uma porta local livre.
Os testes de integração são ignorados se `SAUDEFACIL_TEST_SQLSERVER` não estiver
definida. Para executá-los, configure essa variável com uma connection string
de um SQL Server **exclusivo para testes**, cujo usuário possa criar e apagar
bancos. Cada teste cria e remove um banco com nome aleatório; nunca aponte para
produção. O Compose padrão não publica a porta do SQL Server no host.
O workflow de CI executa os testes com um SQL Server isolado e constrói a imagem.
Ele gera um relatório Cobertura com Coverlet e o envia ao Codecov em um job
separado; falhas no envio aparecem nesse job, sem alterar o resultado do job
principal de testes. As regras de proteção da branch determinam quais jobs
impedem o merge. O relatório mede os assemblies carregados pelos testes .NET,
excluindo os arquivos `*.Designer.cs` e `*ModelSnapshot.cs` gerados pelo EF
Core em `Migrations`; as migrações propriamente ditas continuam incluídas.
Ele não mede a interface nem os testes de navegador.
O envio sem token depende da configuração da organização e da ativação do
repositório no Codecov; nenhuma credencial deve ser adicionada ao código.
Para gerar o relatório localmente, use:

```powershell
dotnet test .\src\SaudeFacil\tests\SaudeFacil.UnitTests\SaudeFacil.UnitTests.csproj --collect "XPlat Code Coverage" --settings .\src\SaudeFacil\tests\SaudeFacil.UnitTests\coverlet.runsettings --results-directory .\TestResults
```

O arquivo `coverage.cobertura.xml` é criado em uma subpasta de `TestResults`.
Também executa testes de navegação com Playwright e Node.js 18 ou superior:

```powershell
Set-Location .\src\SaudeFacil\tests\browser
npm ci
npx playwright install chromium
npm test
```

Para esses testes, prepare uma base **exclusiva de testes** com `--preparar-demo`
e mantenha a aplicação disponível em `http://127.0.0.1:18770`. É possível
informar outra URL local com `SAUDEFACIL_BROWSER_URL`.

---

## 📊 Importação de Estoque em Lote (Farmácias)

Para que uma farmácia parceira consiga importar seus medicamentos via planilha Excel, a estrutura das colunas na folha de cálculo deve seguir exatamente o padrão abaixo:

São aceitos arquivos `.xlsx` de até 5 MB, 5.000 linhas de produtos e 50 MB
descompactados. A prévia apresenta as linhas inválidas e os produtos válidos;
somente após confirmação os válidos são importados. A prévia fica na sessão por
até 30 minutos, e categorias e produtos são salvos em uma única transação.
`ExigeReceita` aceita `sim`, `não`, `true`, `false`, `1` ou `0`.
Preços em texto aceitam ponto ou vírgula como separador decimal, sem separador
de milhar; células numéricas do Excel também são aceitas.

| Nome | Categoria | Descricao | Preco | Estoque | ExigeReceita |
| :--- | :--- | :--- | :--- | :--- | :--- |
| Ibuprofeno 600mg | Anti-inflamatórios | Indicado para dores leves a moderadas. | 18.20 | 50 | false |
| Vitamina D3 2.000 UI | Vitaminas e Suplementos | Auxilia no sistema imunológico. | 28.70 | 120 | false |

---

## 👩‍💻 Autores

Desenvolvido por **Gabrielle dos Santos Rodrigues**
Supervisionado por **Jean Barbosa**  
*Versão do Sistema: V.0.1*  
*Ano de Documentação: 2026*