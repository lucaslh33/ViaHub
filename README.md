# ViaHub

O ViaHub é uma aplicação web em desenvolvimento para organizadores de excursões. O objetivo é reunir viagens, itinerários, reservas de poltronas, listas de passageiros e confirmação manual de pagamentos em um só painel.

O projeto também é um exercício prático de desenvolvimento back-end com C#, ASP.NET Core e SQL Server.

## Estado do projeto

- **Cadastro e acesso:** telas de cadastro e login integradas à API, validação de dados, hash de senha e autenticação por cookie. O painel consulta a sessão ao abrir e oferece a opção de sair.
- **Painel de viagens:** protótipo com cadastro e edição de viagens, mapa de poltronas, reservas e acompanhamento de pagamentos. Os dados desse painel ainda são salvos no `localStorage` do navegador.
- **Em desenvolvimento:** criação e listagem de viagens no SQL Server, vinculadas ao organizador autenticado. O model e o DTO de criação já estão no repositório.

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

## Estrutura

```text
BD/                                             Script do SQL Server
C#/ViaHub/WebApplication1ViaHub.Api/
├── Controllers/                                Rotas e respostas da API
├── DTOs/                                       Dados de entrada e validações
├── Models/                                     Entidades da aplicação
├── Data/                                       Criação das conexões com o banco
└── wwwroot/                                    Telas, estilos e scripts
```

Os próximos passos estão no [documento de requisitos](Requisitos_ExcursaoPro.md).

## Licença

[MIT](LICENSE)
