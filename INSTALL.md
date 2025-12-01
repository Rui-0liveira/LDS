# Manual de Instalação e Configuração

Este documento serve de guia para a instalação, configuração e execução do projeto em ambiente local. O sistema utiliza **Docker** para garantir a consistência entre ambientes e facilitar o processo de deploy e avaliação.

## 1. Visão Geral da Arquitetura

O sistema é composto por quatro serviços principais orquestrados via Docker Compose:

* **lds_db:** Base de dados PostgreSQL.
* **lds_api:** Backend (.NET Core) que serve a lógica de negócio e comunica com a base de dados.
* **lds_backoffice:** Aplicação Web de Gestão (Angular).
* **lds_frontoffice:** Aplicação Cliente (Flutter Web).

## 2. Pré-requisitos

Para executar o projeto, a máquina anfitriã deve ter instalado:

1.  **Git:** Para clonar o repositório.
2.  **Docker Desktop:** (Com Docker Compose V2 ativado).
3.  **Make:** (Opcional, mas recomendado para automatização. *Caso utilize Windows sem Make, consulte a secção 6 deste manual*).

> **Nota:** Não é necessário ter .NET, Node.js, Flutter ou PostgreSQL instalados nativamente na máquina, pois todas as dependências correm dentro dos contentores Docker.

---

## 3. Instalação e Execução (Via Make)

Recomendamos a utilização do utilitário `Make` para uma configuração rápida e automática.

### Passo 1: Iniciar os Serviços
Na raiz do projeto (onde se encontra o `Makefile`), execute o comando para construir as imagens e iniciar os contentores:

```bash
make up
```
*Este processo pode demorar alguns minutos na primeira execução, pois irá descarregar as imagens necessárias.*

### Passo 2: Configurar a Base de Dados
Após os serviços estarem ativos, é necessário criar a estrutura da base de dados (tabelas) aplicando as migrações do Entity Framework:

```bash
make migrate
```
*Deverá ver logs indicando que as migrações foram aplicadas com sucesso.*

---

## 4. Acesso à Aplicação

Uma vez que os serviços estejam a correr (verifique com `docker ps`), o sistema estará acessível nos seguintes endereços:

| Serviço | URL de Acesso | Descrição |
| :--- | :--- | :--- |
| **FrontOffice (Cliente)** | http://localhost:8080 | Aplicação Flutter Web |
| **BackOffice (Gestão)** | http://localhost:4200 | Aplicação Angular |
| **Documentação da API** | http://localhost:5000/swagger | Swagger UI |
| **API Endpoint** | http://localhost:5000 | Backend Base URL |

### Credenciais de Acesso (Exemplo)
*(Caso a base de dados seja populada via Seed)*
* **Email:** `admin@teste.com`
* **Password:** `123456`

---

## 5. Testes e Qualidade de Código

O projeto inclui testes unitários e de integração automatizados. Para executar a suite de testes e gerar o relatório de cobertura de código, execute:

```bash
make test
```

Os resultados estarão disponíveis em:
* **Relatório HTML:** `coverage-report/combined/index.html`
* **Sumário de Texto:** Terminal e `coverage-report/combined/Summary.txt`

---

## 6. Instalação Manual (Windows / Sem Make)

Caso não tenha o utilitário `make` instalado (comum em Windows sem WSL), utilize os comandos nativos do Docker Compose equivalentes:

**1. Construir e Iniciar:**
```bash
docker compose up -d --build --remove-orphans
```

**2. Aplicar Migrações (Base de Dados):**
```bash
docker compose exec api bash -lc "cd /src/API && dotnet ef database update"
```

**3. Ver Logs (Opcional):**
```bash
docker compose logs -f api
```

**4. Parar a Aplicação:**
```bash
docker compose down
```

---

## 7. Resolução de Problemas Comuns

* **Portas Ocupadas:** Se receber um erro a dizer que a porta `5432`, `5000`, `4200` ou `8080` já está em uso, certifique-se de que não tem outros serviços (como um Postgres local, IIS ou outro projeto Web) a correr na máquina.
* **Erro de Migração:** Se o comando de migração falhar, certifique-se de que o container `lds_api` está no estado "Running" e saudável antes de tentar aplicar a migração. Pode verificar isto com `docker ps`.
* **Hot Reload:** O Backend está configurado com `dotnet watch`? Se não, alterações no código C# exigem que corra `make re` para serem refletidas.