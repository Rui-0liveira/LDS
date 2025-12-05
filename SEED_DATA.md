# Seed Data - Guia de Utilização

Este documento explica como executar o script de seed data e contém informações sobre os dados nela incluidos.

## Como Executar o Seed Data

### Pré-requisitos
- .NET SDK instalado
- PostgreSQL em execução
- Base de dados criada
- Aplicação em execução (API deve estar a correr)

### Método de Execução

```bash
dotnet script seed-data.csx
```

## Dados Inseridos

### 👥 Clientes (Clients)

| Nome | Email | Password | Idade |
|------|-------|----------|-------|
| Duarte | duarte@example.com | 123456 | 23 |
| Duartinho | duartinho@example.com | 123456 | 17 |
| Conta Testes | teste@example.com | teste | 21 |

### 🔐 Administradores (Admins)

| Nome | Email | Password | Role |
|------|-------|----------|------|
| Rodrigo Admin | rodrigo@example.com | rodrigo | APP |
| Guilherme Admin | gui@example.com | gui | APP |
| Rui Admin | rui@example.com | rui | APP |
| Manu Admin | manu@example.com | manu | APP |

### 🎉 Eventos (Events)

#### 1. ESTG
| Campo | Valor |
|-------|-------|
| **Nome** | ESTG |
| **Local** | Escola Superior de Tecnologia e Gestão |
| **Email** | EventoEstg@example.com |
| **Password** | estg |
| **Início** | 2025-12-01 09:00:00 UTC |
| **Fim** | 2026-12-20 23:00:00 UTC |
| **Latitude** | 41.36685585152296 |
| **Longitude** | -8.194967269107526 |
| **Raio** | 5000 metros |

**Stands:**

##### Café ESTG
- **Email:** estgcafe@example.com
- **Password:** estg
- **Tipo:** FOOD_TRUCK
- **Status:** OPEN
- **Localização:** 41.36672459117281, -8.194145300000023

**Produtos:**

| Produto | Descrição | Preço | Tipo |
|---------|-----------|-------|------|
| Tosta Mista | Tosta quente com queijo e fiambre | €4.50 | FOOD |
| Café | Expresso curto acabado de tirar | €1.20 | DRINK |
| Sumo de Laranja | Sumo natural 25cl | €2.50 | DRINK |

##### Bar ESTG
- **Email:** estgbar@example.com
- **Password:** estg
- **Tipo:** DRINKING_STAND
- **Status:** OPEN
- **Localização:** 41.36652459117281, -8.194545300000022

**Produtos:**

| Produto | Descrição | Preço | Tipo |
|---------|-----------|-------|------|
| Limonada Artesanal | Limonada fresca com hortelã | €3.00 | DRINK |
| Chocolate Quente | Bebida quente cremosa | €2.70 | DRINK |
| Cerveja Lata | Cerveja nacional 33cl | €2.00 | ALCOHOL |
| Vinho Tinto Copo | Copo de vinho tinto regional | €2.50 | ALCOHOL |

---

#### 2. Casa da Manu
| Campo | Valor |
|-------|-------|
| **Nome** | casaManu |
| **Local** | Casa da Manu |
| **Email** | casamanu@example.com |
| **Password** | manu |
| **Início** | 2025-12-01 10:00:00 UTC |
| **Fim** | 2025-12-31 23:00:00 UTC |
| **Latitude** | 41.151567038676106 |
| **Longitude** | -8.393055073872715 |
| **Raio** | 5000 metros |

**Stands:**

##### Manu Drinks
- **Email:** standmanu@example.com
- **Password:** manu
- **Tipo:** DRINKING_STAND
- **Status:** OPEN
- **Localização:** 41.151567038676106, -8.393055073872715

**Produtos:**

| Produto | Descrição | Preço | Tipo |
|---------|-----------|-------|------|
| Cha Gelado | Chá artesanal com hortelã | €2.00 | DRINK |
| Pastel de Nata | Pastel caseiro acabado de sair | €1.50 | FOOD |

---

#### 3. Casa do Rodrigo
| Campo | Valor |
|-------|-------|
| **Nome** | casaRodrigo |
| **Local** | Casa do Rodrigo |
| **Email** | casarodrigo@example.com |
| **Password** | rodrigo |
| **Início** | 2025-11-20 09:00:00 UTC |
| **Fim** | 2026-01-15 22:00:00 UTC |
| **Latitude** | 41.15991526177693 |
| **Longitude** | -8.105399350452675 |
| **Raio** | 5000 metros |

**Stands:**

##### Rodrigo Snacks
- **Email:** standrodrigo@example.com
- **Password:** rodrigo
- **Tipo:** FOOD_TRUCK
- **Status:** OPEN
- **Localização:** 41.15991526177693, -8.105399350452675

**Produtos:**

| Produto | Descrição | Preço | Tipo |
|---------|-----------|-------|------|
| Francesinha Mini | Versão petisco da francesinha | €6.00 | FOOD |
| Limonada | Limonada fresca | €2.00 | DRINK |

---

#### 4. Casa do Guilherme
| Campo | Valor |
|-------|-------|
| **Nome** | casaGuilherme |
| **Local** | Casa do Guilherme |
| **Email** | casaguilherme@example.com |
| **Password** | gui |
| **Início** | 2025-12-01 08:00:00 UTC |
| **Fim** | 2026-02-01 23:00:00 UTC |
| **Latitude** | 41.368623 |
| **Longitude** | -8.198105 |
| **Raio** | 5000 metros |

**Stands:**

##### Guilherme Gourmet
- **Email:** standgui@example.com
- **Password:** gui
- **Tipo:** DRINKING_STAND
- **Status:** OPEN
- **Localização:** 41.368623, -8.198105

**Produtos:**

| Produto | Descrição | Preço | Tipo |
|---------|-----------|-------|------|
| Agua | Água mineral 50cl | €1.00 | DRINK |
| Cerveja Artesanal | Cerveja local 33cl | €3.50 | ALCOHOL |
| Vinho Branco Copo | Copo de vinho branco regional | €3.00 | ALCOHOL |

---

#### 5. Casa do Rui
| Campo | Valor |
|-------|-------|
| **Nome** | casaRui |
| **Local** | Casa do Rui |
| **Email** | casarui@example.com |
| **Password** | rui |
| **Início** | 2025-10-01 09:00:00 UTC |
| **Fim** | 2026-03-01 21:00:00 UTC |
| **Latitude** | 41.37723807216441 |
| **Longitude** | -8.389179552946974 |
| **Raio** | 5000 metros |

**Stands:**

##### Rui Tapas
- **Email:** standrui@example.com
- **Password:** rui
- **Tipo:** OTHER
- **Status:** OPEN
- **Localização:** 41.37723807216441, -8.389179552946974

**Produtos:**

| Produto | Descrição | Preço | Tipo |
|---------|-----------|-------|------|
| Tábua de Queijos | Seleção de queijos regionais | €7.50 | FOOD |
| Porto Tónico | Cocktail leve | €4.00 | ALCOHOL |

---

## 🔄 Tabelas Afetadas

O script limpa e popula as seguintes tabelas:
- `admins`
- `clients`
- `events`
- `stands`
- `products`
- `orders`
- `order_items`
- `payments`
- `ratings`
- `feed_posts`
- `tickets`
- `refresh_tokens`
