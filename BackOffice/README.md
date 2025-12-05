# BackOffice

Aplicacao Angular 16 que oferece o painel administrativo do ecossistema LDS. Este documento segue a estrutura recomendada pela documentacao oficial do Angular CLI e descreve como instalar, executar, testar e evoluir o projeto.

## Visao geral

- Framework: Angular 16, RxJS 7, Zone.js 0.13.
- Objetivo: prover funcoes de administracao para perfis Stand, Admin e Event.
- Comunicacao: chamadas HTTP autenticadas contra a API .NET via proxy local.
- Deploy: container Docker dedicado ou `ng build` para artefatos estaticos.

## Pre-requisitos

| Ferramenta | Versao recomendada | Observacao |
| --- | --- | --- |
| Node.js | 18 LTS | Obrigatorio para CLI e scripts npm |
| npm | >= 9 | Instalado junto com Node.js |
| Angular CLI | ^16 | `npm install -g @angular/cli` |
| Docker / Docker Compose | Opcional | Necessario apenas para o fluxo conteinerizado |

## Instalacao

```bash
cd BackOffice
npm install
```

As dependencias sao baixadas para `node_modules/`. Execute novamente apos atualizar `package.json`.

## Servidor de desenvolvimento

```bash
npm start
# ou
ng serve --proxy-config proxy.conf.json --open
```

- A aplicacao fica disponivel em http://localhost:4200.
- O proxy encaminha chamadas `/api` para o servico `api:5000`, mantendo o CORS simples.
- Use a flag `--configuration development` se precisar sobrepor ajustes em `angular.json`.

## Integracao com a API

- O arquivo `proxy.conf.json` redireciona `http://localhost:4200/api/*` para `http://api:5000/api/*` dentro do ambiente docker.
- Para desenvolvimento fora do Docker, ajuste `target` para o host/porta em que a API estiver publicando.
- A URL base usada pelos servicos Angular vem de `src/environments/environment.ts` (`apiBaseUrl`). Crie outros arquivos de ambiente caso precise de configuracoes adicionais (por exemplo `environment.prod.ts`).

## Scripts npm

| Script | Comando | Descricao |
| --- | --- | --- |
| `npm start` | `ng serve` | Sobe o dev server com recarga automatica |
| `npm run build` | `ng build` | Gera artefatos em `dist/backoffice` |
| `npm test` | `ng test` | Roda os testes unitarios via Karma |
| `npm run lint` | `ng lint` | Verifica o codigo com as regras do Angular ESLint (se configurado) |
| `npm run e2e` | `ng e2e` | Executa o conjunto end-to-end configurado |

O comando `npm run ng -- <subcomando>` permite acessar qualquer funcionalidade extra da CLI.

## Estrutura do projeto

```
BackOffice/
├── angular.json
├── proxy.conf.json
├── src/
│   ├── app/
│   │   ├── components/      # Paginas e modais especificos (stand-orders, admin, etc.)
│   │   ├── services/        # Integracoes com API (auth, produtos, pedidos, feed)
│   │   ├── guards/          # AuthGuard e RoleGuard
│   │   └── auth/            # Interceptor JWT
│   ├── environments/        # Configuracoes por ambiente
│   └── styles.css           # Estilos globais
└── ...
```

## Principais modulos e componentes

- `AppModule`: agrega componentes, interceptores e roteamento.
- `AppRoutingModule`: define rotas protegidas por `RoleGuard` para os perfis `Stand`, `Admin` e `Event`.
- Componentes de destaque:
	- `LoginComponent`: autenticacao e aquisicao de tokens JWT.
	- `StandOrdersPageComponent` / `StandOrdersComponent`: monitoramento de pedidos.
	- `StandMenuPageComponent`, `StandAddProductModalComponent`, `ProductDetailsPageComponent`: gestao do cardapio.
	- `StandProfileEditComponent`, `StandPostsPageComponent`: configuracoes do stand e publicacoes.
	- `AdminPageComponent`, `EventPageComponent`: visoes especificas para administradores e organizadores.

## Servicos e fluxo de autenticacao

- `AuthService`: realiza login, armazena `access token` em `localStorage` e mantem `currentUser$` em `BehaviorSubject`.
- `AuthInterceptor`: injeta o token em todas as requisicoes HTTP.
- `AuthGuard`: garante que o usuario esta autenticado antes de carregar rotas.
- `RoleGuard`: valida o `userType` do usuario contra as `roles` declaradas na rota.
- Servicos de dominio (`stand-orders.service.ts`, `stand-product.service.ts`, `stand-profile.service.ts`, `stand-feed.service.ts`) consomem `environment.apiBaseUrl` e encapsulam chamadas HTTP ao backend.

## Geracao de codigo (Code scaffolding)

Use a CLI para criar componentes, diretivas ou servicos conforme a documentacao oficial:

```bash
ng generate component components/new-feature
ng generate service services/example
```

Consulte `ng generate --help` para a lista completa de schematics disponiveis.

## Build e deploy

```bash
ng build --configuration production
```

- Os arquivos otimizados sao gerados em `dist/backoffice`.
- Ajuste `outputPath` em `angular.json` caso precise publicar em outro local.
- Para servir os arquivos estaticos atras de um CDN ou reverse proxy, lembre-se de apontar `baseHref` corretamente (`ng build --base-href /backoffice/`).

## Testes e qualidade

### Testes unitarios

```bash
ng test
```

O Karma executa os testes definidos sob `src/app/**/*.spec.ts` e gera relatorios em `coverage/` quando configurado.

### Testes end-to-end

```bash
ng e2e
```

Configure o builder preferido (Cypress, Playwright, etc.) no `angular.json` antes de executar.

### Lint

```bash
ng lint
```

Adapte as regras conforme as convencoes do time seguindo o [Angular Style Guide](https://angular.io/guide/styleguide).

## Execucao via Docker Compose

O repositorio raiz fornece um `docker-compose.yml` que constroi e sobe API, banco, FrontOffice e este BackOffice:

```bash
docker compose up --build
```

- O servico `backoffice` expone http://localhost:4200.
- O contexto de build ja aponta para `./BackOffice` e usa `ng serve` no modo desenvolvimento.

## Boas praticas

- Respeite o Angular Style Guide (nomes em `kebab-case` para arquivos, modulos enxutos, servicos injetaveis).
- Prefira Observables frios e use `async` pipe nas templates para evitar `subscribe` manuais.
- Centralize modelos em `src/app/models` para compartilhar tipos entre componentes e servicos.
- Utilize `environment.*` para variaveis sensiveis em vez de valores fixos no codigo.

## Referencias

- [Documentacao do Angular](https://angular.io/docs)
- [Angular CLI Overview and Command Reference](https://angular.io/cli)
- [Guia oficial de estilo](https://angular.io/guide/styleguide)

Para ajuda adicional execute `ng help` ou consulte o CLI README padrao.
