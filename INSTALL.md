# Manual de Instalação e Configuração

Este documento serve de guia para a instalação, configuração e execução do projeto em **ambiente de desenvolvimento** e **produção**. O sistema utiliza **Docker** para garantir a consistência entre ambientes e facilitar o processo de deploy.

---

# PARTE I: AMBIENTE DE DESENVOLVIMENTO

## 1. Visão Geral da Arquitetura

O sistema é composto por quatro serviços principais orquestrados via Docker Compose:

* **lds_db:** Base de dados PostgreSQL.
* **lds_api:** Backend (.NET Core) que serve a lógica de negócio e comunica com a base de dados.
* **lds_backoffice:** Aplicação Web de Gestão (Angular).
* **lds_frontoffice:** Aplicação Cliente (Flutter).

## 2. Pré-requisitos

Para executar o projeto, a máquina anfitriã deve ter instalado:

1.  **Git:** Para clonar o repositório.
2.  **Docker Desktop:** (Com Docker Compose V2 ativado).
3.  **Make:** (Opcional, mas recomendado para automatização. *Caso nao esteja instalado consulte a secção 6 deste manual*).

> **Nota:** Não é necessário ter .NET, Node.js, Flutter ou PostgreSQL instalados nativamente na máquina, pois todas as dependências correm dentro dos contentores Docker.

---

## 3. Instalação e Execução (Via Make)

### Passo 1: Iniciar os Serviços
Na raiz do projeto (onde se encontra o `Makefile`), execute o comando para construir as imagens e iniciar os contentores:

```bash
make up
```
*Este processo pode demorar alguns minutos na primeira execução, pois irá descarregar as imagens necessárias.*

### Passo 2: Configurar a Base de Dados
Primeiro para garantir que os serviços estão corretamente iniciados pode executar 
```bash
make logs
```

O output do comando deve ser algo semelhante a isto:
```bash
lds_api  | info: Microsoft.AspNetCore.Mvc.Infrastructure.ControllerActionInvoker[105]
lds_api  |       Executed action API.Controllers.ClientsController.GetOrdersInProgress (API) in 2.5384ms
lds_api  | info: Microsoft.AspNetCore.Routing.EndpointMiddleware[1]
lds_api  |       Executed endpoint 'API.Controllers.ClientsController.GetOrdersInProgress (API)'
lds_api  | info: Microsoft.AspNetCore.Hosting.Diagnostics[2]
```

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
| **FrontOffice (Cliente)** | http://localhost:8080 | Aplicação Flutter (Previsualização Web) |
| **BackOffice (Gestão)** | http://localhost:4200 | Aplicação Angular |
| **Documentação da API** | http://localhost:5000/docs | Swagger UI |
| **API Endpoint** | http://localhost:5000 | Backend Base URL |

### Credenciais de Acesso (Exemplo)
*(Caso a base de dados seja populada via Seed)*
* **Email:** `teste@example.com`
* **Password:** `teste`

---

## 5. Testes e Qualidade de Código

O projeto inclui testes unitários e de integração automatizados. Para executar os testes e gerar o relatório de cobertura de código, execute:

```bash
make test
```

Os resultados estarão disponíveis em:
* **Relatório HTML:** `coverage-report/combined/index.html`
* **Sumário de Texto:** Terminal e `coverage-report/combined/Summary.txt`

---

## 6. Instalação Manual (Windows / Sem Make)

Caso não tenha o utilitário `make` instalad, utilize os comandos nativos do Docker Compose equivalentes no diretório base do projeto:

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

---

---

# PARTE II: DEPLOY EM PRODUÇÃO

## 1. Pré-requisitos do Servidor

O servidor de produção deve ter instalado:

1. **Git** - Para clonar o repositório
2. **Docker & Docker Compose** - Para executar os serviços
3. **Make** - Para automatizar comandos (opcional mas recomendado)

---

## 2. Instalação no Servidor

### Passo 1: Clonar o Repositório
Necessita de ter permissões e a chave SSH configurada na maquina.
```bash
git clone git@gitlab.com:rrmg1/LDS-Grupo19.git
cd LDS-Grupo19
```

### Passo 2: Gerar o APK (Android)

Para gerar o ficheiro APK da aplicação móvel:

```bash
make release
```

Este comando irá:
- Criar um container temporário com Flutter
- Recriar a estrutura Android
- Compilar o APK em modo release
- Copiar o APK para `./frontoffice-app-release.apk`

**Nota:** O processo pode demorar 5-10 minutos.

### Passo 3: Iniciar os Serviços Web

Para colocar o BackOffice e FrontOffice (web) no ar:

```bash
make up
make migrate
```

Os serviços estarão disponíveis nas portas configuradas (por defeito 4200, 5000, 8080).

### Passo 4: Verificar Estado dos Serviços

```bash
docker ps
make logs
```

---

## 3. Publicação na Google Play Store

### 3.1. Preparação do APK

O ficheiro `frontoffice-app-release.apk` gerado pelo comando `make release` está pronto para distribuição, mas para publicação na Play Store é recomendado:

1. **Assinar o APK** com uma chave de produção (keystore)
2. **Gerar um App Bundle** (`.aab`) em vez de APK para otimização automática

### 3.2. Passos para Publicação

1. Aceda à [Google Play Console](https://play.google.com/console)
2. Crie uma nova aplicação ou selecione uma existente
3. Preencha os detalhes obrigatórios:
   - Título da aplicação
   - Descrição curta e completa
   - Screenshots e ícone
   - Categoria e classificação de conteúdo
4. Carregue o ficheiro APK/AAB na secção "Versões"
5. Complete a revisão de conteúdo e políticas
6. Submeta para revisão

**Tempo estimado de aprovação:** 1-7 dias

## 4. Manutenção e Atualizações

### Atualizar Código e Redeployar

```bash
git pull origin main
make down
make up
make migrate
```

### Gerar Nova Versão do APK

```bash
# Atualizar versão no pubspec.yaml primeiro
make release
```

---

## 5. Resolução de Problemas em Produção

* **Serviços não iniciam:** Verificar logs com `make logs` ou `docker compose logs`
* **Portas em uso:** Ajustar portas no `docker-compose.yml` se necessário
* **APK não é gerado:** Verificar se tem espaço em disco suficiente (mínimo 2GB livres)
* **Erro de permissões:** Executar comandos Docker com `sudo` se necessário
