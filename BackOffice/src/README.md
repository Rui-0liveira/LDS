# Documentação técnica de `src/`

Este guia descreve cada ficheiro existente em `BackOffice/src`, seguindo o padrão de documentação usado pelo Angular CLI (ênfase em módulos, componentes, serviços e ativos de suporte). Use-o como mapa de referência rápida para entender responsabilidades e dependências de cada artefacto.

## Raiz de `src`

| Caminho | Tipo Angular | Descrição |
| --- | --- | --- |
| `src/index.html` | Document shell | Define o host element `<app-root>` e metadados globais (`lang="pt"`, viewport) usados durante o bootstrap produzido pelo Angular CLI. |
| `src/main.ts` | Bootstrap | Invoca `platformBrowserDynamic` para carregar `AppModule`, regista erros de arranque no `console`. |
| `src/polyfills.ts` | Polyfills | Importa `zone.js`, requisito para detetar alterações segundo as práticas oficiais. |
| `src/polyfills.ngtypecheck.ts` | Type-check polyfill | Ficheiro reservado pelo Angular CLI para cenários de análise estática; permanece vazio porque não há polyfills adicionais para o modo de type checking. |
| `src/styles.css` | Global styles | Define normalização global (`box-sizing`, tipografia base, esquema de cores) aplicada a toda a aplicação, alinhado ao guia de estilos Angular. |

## Módulo principal (`src/app`)

| Caminho | Papel | Descrição |
| --- | --- | --- |
| `app/app.module.ts` | `NgModule` raiz | Declara todos os componentes, importa `BrowserModule`, `FormsModule`, `HttpClientModule` e `AppRoutingModule`, e regista `AuthInterceptor` como `HTTP_INTERCEPTORS`. |
| `app/app-routing.module.ts` | Roteamento | Define rotas protegidas por `RoleGuard`, redirecionamentos (`'' -> login`, `** -> login`) e integra todas as páginas do painel. |
| `app/app.component.ts` | Root component | Controla a visibilidade do `<app-sidebar>` com base na rota (oculta no login) e garante que o utilizador atual é carregado ao iniciar. |
| `app/app.component.html` | Template raiz | Renderiza condicionalmente o `app-sidebar` e hospeda o `router-outlet` numa `div` que se ajusta quando a barra lateral está presente. |
| `app/app.component.css` | Estilos do root | Aplica deslocamento lateral suave (`margin-left`) quando a sidebar está ativa. |

## Autenticação e Guards

| Caminho | Papel | Descrição |
| --- | --- | --- |
| `app/auth/auth.interceptor.ts` | HTTP interceptor | Anexa o header `Authorization: Bearer <token>` em todas as requisições (exceto login/register), conforme recomendado pelo Angular para JWT interceptors. |
| `app/guards/auth.guard.ts` | `CanActivate` | Valida se existe token, força `AuthService` a carregar o utilizador e aguarda `currentUser$` antes de permitir o acesso. |
| `app/guards/auth.guard.ts` (`RoleGuard`) | `CanActivate` | Extensão que confirma se o `userType` do utilizador corresponde às `data.roles` configuradas na rota; devolve `UrlTree` para `/login` caso contrário. |

## Serviços (`src/app/services`)

| Caminho | Responsabilidade | Descrição |
| --- | --- | --- |
| `services/auth.service.ts` | Sessão | Executa `login`, guarda tokens em `localStorage`, mantém `currentUser$` via `BehaviorSubject` e expõe helper `loadCurrentUserIfTokenPresent`. |
| `services/stand-orders.service.ts` | Pedidos | Cliente HTTP para `/stands/{id}/active_orders` e `change_status`, tipando `StandOrderDto`/`StandActiveOrdersDto`. |
| `services/stand-product.service.ts` | Menu | Gere menu do stand (listar, ativar/desativar, criar, obter detalhes, atualizar) reutilizando DTOs definidos em `models/stand-product.model.ts`. |
| `services/stand-feed.service.ts` | Feed | Fornece `getFeed`, `createPost`, `editPost`, `deletePost` para a timeline dos stands. |
| `services/stand-profile.service.ts` | Perfil | Envia `edit_info` e `open_close` para atualizar dados do stand ou alternar o estado operacional. |

## Modelos (`src/app/models`)

| Caminho | Conteúdo | Descrição |
| --- | --- | --- |
| `models/user.model.ts` | DTOs de utilizador | Define `UserType`, `BaseUser` e especializações (`AdminUser`, `EventUser`, `StandUser`, `ClientUser`) agregadas em `CurrentUser`. |
| `models/stand-product.model.ts` | DTOs produtos | Estruturas para itens de menu (`StandProductDto`, `ProductDetailsDto`, `ProductUpdateDto`). |
| `models/stand-feed.model.ts` | DTOs feed | Tipos `StandFeedPost` e `CreateFeedPostDto` usados nas interações do feed. |

## Componentes principais (`src/app/components`)

Cada componente segue a convenção Angular (`.ts` para lógica, `.html` para template, `.css` para estilos encapsulados). Abaixo, descrevemos cada trio.

### `admin-page`

| Ficheiro | Descrição |
| --- | --- |
| `admin-page.component.ts` | Componente placeholder para área administrativa; atualmente sem lógica adicional. |
| `admin-page.component.html` | Estrutura básica com cabeçalho "Área do Admin" e subtítulo. |
| `admin-page.component.css` | Mantém o host em `display: block` e espaça o cabeçalho. |

### `event-page`

| Ficheiro | Descrição |
| --- | --- |
| `event-page.component.ts` | Placeholder para funcionalidades dedicadas a organizadores de evento. |
| `event-page.component.html` | Layout semelhante ao admin, sinalizando que é uma página em construção. |
| `event-page.component.css` | Estilização mínima do cabeçalho. |

### `login`

| Ficheiro | Descrição |
| --- | --- |
| `login.component.ts` | Exibe o formulário de autenticação, chama `AuthService.login`, trata erros e redireciona conforme `userType`. |
| `login.component.html` | Template com campos de email/password e feedback visual baseado no estado `loading`/`error`. |
| `login.component.css` | Formata o cartão de login, inputs e botões segundo recomendações de UI simples do Angular CLI. |

### `sidebar`

| Ficheiro | Descrição |
| --- | --- |
| `sidebar.component.ts` | Gera dinamicamente os itens de navegação (menu, pedidos, publicações, relatórios, perfil) e injeta ícones SVG sanitizados. |
| `sidebar.component.html` | Lista navegacional vertical com `routerLink`/`routerLinkActive`. |
| `sidebar.component.css` | Define barra fixa à esquerda, estilo responsivo e destaque do item ativo. |

### `stand-orders-page`

| Ficheiro | Descrição |
| --- | --- |
| `stand-orders-page.component.ts` | Obtém o `StandUser` autenticado e injeta o `standId` no `StandOrdersComponent`. |
| `stand-orders-page.component.html` | Envolve o `app-stand-orders` em `app-shell`. |
| `stand-orders-page.component.css` | Layout responsivo do "shell" (margens, tipografia) usado antes do conteúdo principal. |

### `stand-orders`

| Ficheiro | Descrição |
| --- | --- |
| `stand-orders.component.ts` | Core das operações de pedidos: carrega listas via `StandOrdersService`, atualiza estados (`ONGOING`, `DONE`, `DELIVERED`), controla modal de entrega, integra ZXing para leitura de QR codes e sincroniza tempos decorrido. |
| `stand-orders.component.html` | Template com painel do scanner, colunas para pedidos em preparação/concluídos, botões para ações e ligação ao modal de pickup. |
| `stand-orders.component.css` | Estilos ricos (grid de colunas, cartões, badges, scanner preview) que suportam a UI "kanban" de pedidos. |

### `pickup-code-modal`

| Ficheiro | Descrição |
| --- | --- |
| `pickup-code-modal.component.ts` | Modal reutilizável para validar códigos de levantamento antes de marcar entregas; expõe eventos `confirmed` e `closed`. |
| `pickup-code-modal.component.html` | Estrutura com inputs e botões acessíveis para introduzir códigos e confirmar a ação. |
| `pickup-code-modal.component.css` | Estiliza backdrop, cartão, botões e mensagens de erro do modal. |

### `stand-menu-page`

| Ficheiro | Descrição |
| --- | --- |
| `stand-menu-page.component.ts` | Carrega produtos do stand autenticado, aplica filtros por `productType`, alterna estado `isActive`, abre modal de criação e navega para detalhes. |
| `stand-menu-page.component.html` | Agrupa barra de filtros, lista de produtos com toggle e botão flutuante para abrir `stand-add-product-modal`. |
| `stand-menu-page.component.css` | Define toolbar fixa, lista de cartões escuros, botão flutuante e switch customizado. |

### `stand-add-product-modal`

| Ficheiro | Descrição |
| --- | --- |
| `stand-add-product-modal.component.ts` | Modal de criação de produto que emite eventos `created`/`closed`, valida inputs e chama `StandProductService.createProduct`. |
| `stand-add-product-modal.component.html` | Formulário com campos de nome, descrição, preço e tipo, incluindo estados de submissão/erro. |
| `stand-add-product-modal.component.css` | Estiliza backdrop, cartão, formulário e botões, seguindo padrões de diálogos do Angular. |

### `product-details-page`

| Ficheiro | Descrição |
| --- | --- |
| `product-details-page.component.ts` | Resolve `productId` da rota, carrega detalhes via `StandProductService`, alterna modo de edição e envia atualizações. |
| `product-details-page.component.html` | Card centralizado com formulário de edição, botões contextuais (editar, cancelar, guardar) e mensagens de estado. |
| `product-details-page.component.css` | Layout responsivo do cartão, inputs, grid e footer das ações. |

### `stand-profile-edit`

| Ficheiro | Descrição |
| --- | --- |
| `stand-profile-edit.component.ts` | Permite editar dados base do stand, alterar password, abrir/fechar stand e terminar sessão; consome `StandProfileService`. |
| `stand-profile-edit.component.html` | Formulário completo com indicador de estado do stand, ações de toggle e mensagens de sucesso/erro. |
| `stand-profile-edit.component.css` | Estilos do cartão centralizado, botões, badges de status e mensagens de feedback. |

### `stand-posts-page`

| Ficheiro | Descrição |
| --- | --- |
| `stand-posts-page.component.ts` | Gera o feed a partir de `StandFeedService`, suporta criação/edição de posts dentro de um modal simples. |
| `stand-posts-page.component.html` | Lista de publicações com datas, botão flutuante para nova publicação e modal para composer. |
| `stand-posts-page.component.css` | Estilos do feed, cartões de posts, modal e botão flutuante. |

## Como usar este guia

- Localize rapidamente qualquer ficheiro procurando pelo caminho ou componente listado nas tabelas acima.
- Siga os nomes e responsabilidades descritos aqui ao criar novos artefactos para manter consistência com o guia oficial do Angular.
- Sempre que novos ficheiros forem adicionados em `src/`, inclua-os nesta documentação para preservar a rastreabilidade do projeto.

## Diretório `environments`

| Caminho | Descrição |
| --- | --- |
| `environments/environment.ts` | Fonte única para `environment` (com `production: false` e `apiBaseUrl` local). Expanda com ficheiros adicionais (`environment.prod.ts`, `environment.staging.ts`, etc.) conforme o padrão CLI quando surgirem novos targets. |