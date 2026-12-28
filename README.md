# ViaHub

O ViaHub é uma aplicação web em desenvolvimento para organizadores de excursões. O objetivo é reunir viagens, itinerários, reservas de poltronas, listas de passageiros e confirmação manual de pagamentos em um só painel.

O projeto também é um exercício prático de desenvolvimento back-end com C#, ASP.NET Core e SQL Server.

## Onde encontrar cada parte

| Para | Abra |
| --- | --- |
| Configurar o banco e iniciar a API | [Como rodar localmente](#como-rodar-localmente) |
| Consultar o esquema do SQL Server | [BD/Tabelas.sql](BD/Tabelas.sql) |
| Encontrar as rotas, os dados de entrada e os modelos | [Projeto da API](C%23/ViaHub/WebApplication1ViaHub.Api/) |
| Editar as telas, os estilos e os scripts | [wwwroot](C%23/ViaHub/WebApplication1ViaHub.Api/wwwroot/) |
| Consultar os endpoints de autenticação | [Rotas de cadastro e sessão](#rotas-de-cadastro-e-sessão) |
| Consultar requisitos e regras de negócio | [Documento de requisitos](Requisitos_ExcursaoPro.md) |

## Estado do projeto

- **Cadastro e acesso:** telas de cadastro e login integradas à API, validação de dados, hash de senha e autenticação por cookie. O painel consulta a sessão ao abrir e oferece a opção de sair.
- **Painel de viagens:** cadastro, listagem, edição e cancelamento de viagens, itinerários, mapa de poltronas, reservas e confirmação manual de pagamentos integrados à API. Os dados são persistidos no SQL Server, vinculados ao organizador autenticado. O armazenamento legado em `localStorage` foi removido.
- **Em desenvolvimento:** refatoração do back-end com separação de responsabilidades e aplicação dos princípios SOLID, incluindo a extração do acesso ao banco de dados para repositórios.

## Tecnologias

| Tecnologia | Uso no projeto |
| --- | --- |
| C# e .NET 10 | Linguagem e plataforma do back-end |
| ASP.NET Core Web API | Rotas HTTP, controllers, validação e autenticação por cookie |
| ADO.NET com `Microsoft.Data.SqlClient` | Conexão e execução de comandos SQL parametrizados |
| SQL Server | Banco relacional |
| HTML, CSS e JavaScript | Telas servidas pela própria API e chamadas com `fetch` |
| Git e GitHub | Controle de versão e sincronização entre computadores |

## Como rodar localmente

Você precisa do **SDK do .NET 10**, de uma instância do **SQL Server** e de uma ferramenta para executar o script SQL, como o SQL Server Management Studio.

1. Clone o repositório e entre na pasta do projeto:

   ```powershell
   git clone https://github.com/lucaslh33/ViaHub.git
   cd ViaHub
   ```

2. Para uma instalação nova, execute [BD/Tabelas.sql](BD/Tabelas.sql) no SQL Server. O script cria o banco `viahub_db`, as tabelas e o índice de reservas ativas. A API vem configurada para usar a instância local com autenticação do Windows. Se a instância tiver outro nome, ajuste `ConnectionStrings:ViaHub` na sua configuração local.

3. Na raiz do repositório, inicie a API:

   ```powershell
   dotnet run --project '.\C#\ViaHub\WebApplication1ViaHub.Api' --launch-profile http
   ```

4. Abra a [tela de login](http://localhost:5296/HTML/login.html). Você pode criar uma conta pelo link **Cadastre-se**. Para verificar o acesso ao SQL Server em desenvolvimento, abra [`/teste-banco`](http://localhost:5296/teste-banco).

## Rotas de cadastro e sessão

| Método | Rota | O que faz |
| --- | --- | --- |
| `POST` | `/api/organizadores` | Cria uma conta com a senha armazenada como hash |
| `POST` | `/api/organizadores/login` | Verifica as credenciais e emite o cookie |
| `GET` | `/api/organizadores/me` | Retorna o ID do organizador autenticado |
| `POST` | `/api/organizadores/logout` | Encerra a sessão |

`/me` e `/logout` exigem autenticação.

## Licença

[MIT](LICENSE)

