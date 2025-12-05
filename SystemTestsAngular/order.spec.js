const { Builder, By, until } = require('selenium-webdriver');
const chrome = require('selenium-webdriver/chrome'); // <--- Importante
const assert = require('assert');

const URL_BASE = 'http://localhost:4200';
const API_BASE = 'http://localhost:5000/api';

// --- FUNÇÃO AUXILIAR: API ---
async function obterPedidoParaEntrega() {
    // Nota: Requer Node.js v18+ para usar 'fetch' nativo.
    const loginResponse = await fetch(`${API_BASE}/auth/login`, {
        method: 'POST',
        headers: { 'Content-Type': 'application/json' },
        body: JSON.stringify({ email: 'estgcafe@example.com', password: 'estg' })
    });

    if (!loginResponse.ok) throw new Error(`Falha no login da API (${loginResponse.status}).`);

    const { access } = await loginResponse.json();
    const authHeaders = { Authorization: `Bearer ${access}` };

    const meResponse = await fetch(`${API_BASE}/auth/me`, { headers: authHeaders });
    if (!meResponse.ok) throw new Error('Não foi possível obter o ID do stand.');
    
    const currentUser = await meResponse.json();
    const standId = currentUser.id;

    const ordersResponse = await fetch(`${API_BASE}/stands/${standId}/active_orders`, { headers: authHeaders });
    if (!ordersResponse.ok) throw new Error('Não foi possível consultar os pedidos ativos.');

    const activeOrders = await ordersResponse.json();
    const ongoing = activeOrders.ongoing ?? [];
    const done = activeOrders.done ?? [];

    if (!ongoing.length && !done.length) {
        throw new Error('ABORTAR TESTE: Não existem pedidos para entregar na API.');
    }

    const alvo = ongoing[0] ?? done[0];

    return {
        standId,
        pickupCode: alvo.pickupCode,
        precisaPromover: ongoing.length > 0
    };
}

// --- ESTRUTURA MOCHA ---

describe('Sistema Angular - Entrega de Pedidos', function() {
    this.timeout(60000); 
    
    let driver;
    let contextoPedido;

    // --- CONFIGURAÇÃO BLINDADA DO CHROME ---
    before(async function() {
        console.log("   > [Order] A configurar driver...");
        
        let options = new chrome.Options();
        options.addArguments('--no-sandbox');
        options.addArguments('--disable-dev-shm-usage');
        options.addArguments('--disable-gpu'); 
        options.addArguments('--remote-debugging-port=9222');
        options.addArguments('--window-size=1920,1080');

        try {
            driver = await new Builder()
                .forBrowser('chrome')
                .setChromeOptions(options)
                .build();
            console.log("   > [Order] Browser aberto com sucesso.");
        } catch (e) {
            console.error("   !!! ERRO AO ABRIR BROWSER !!!", e);
            throw e;
        }
    });

    after(async function() {
        if (driver) await driver.quit();
    });

    // --- PASSO 1: PREPARAÇÃO DE DADOS ---
    it('Pré-Requisito: Obter dados de um pedido via API', async function() {
        try {
            contextoPedido = await obterPedidoParaEntrega();
        } catch (error) {
            // Se falhar aqui (ex: API desligada), falha o teste mas gera relatório
            assert.fail(error.message);
        }
        
        assert.ok(contextoPedido.pickupCode, 'O código de levantamento não foi obtido.');
        console.log(`      > Pedido encontrado. Código: ${contextoPedido.pickupCode}`);
    });

    // --- PASSO 2: LOGIN ---
    it('Deve efetuar login na aplicação', async function() {
        await driver.get(`${URL_BASE}/login`);

        const inputEmail = await driver.wait(until.elementLocated(By.id('email')), 15000);
        await inputEmail.sendKeys('estgcafe@example.com');
        await driver.findElement(By.id('password')).sendKeys('estg');
        
        const btnLogin = await driver.findElement(By.css('button[type="submit"]'));
        await btnLogin.click();

        await driver.wait(until.elementLocated(By.css('nav.sidebar')), 15000);
    });

    // --- PASSO 3: FLUXO DE ENTREGA ---
    it('Deve processar e entregar o pedido usando o código', async function() {
        if (!contextoPedido) this.skip();

        await driver.get(`${URL_BASE}/stand-orders`);
        await driver.wait(until.elementLocated(By.css('.orders-panel')), 10000);

        // 1. Mover de "Em Preparação" para "Pronto" (se necessário)
        if (contextoPedido.precisaPromover) {
            console.log("      > A promover pedido para 'Pronto'...");
            const primeiroOngoing = await driver.wait(
                until.elementLocated(By.css('.orders-column:first-of-type .order-card')),
                10000
            );
            const botaoConcluir = await primeiroOngoing.findElement(By.css('button.primary'));
            
            await driver.executeScript('arguments[0].scrollIntoView(true);', botaoConcluir);
            await driver.sleep(800);
            await driver.executeScript('arguments[0].click();', botaoConcluir);
            
            await driver.wait(until.stalenessOf(primeiroOngoing), 10000);
        }

        // 2. Entregar
        console.log("      > A entregar pedido...");
        const primeiroConcluido = await driver.wait(
            until.elementLocated(By.css('.orders-column:nth-of-type(2) .order-card')),
            10000
        );
        const botaoEntregar = await primeiroConcluido.findElement(By.css('button.deliver'));
        
        await driver.executeScript('arguments[0].scrollIntoView(true);', botaoEntregar);
        await driver.sleep(800);
        await driver.executeScript('arguments[0].click();', botaoEntregar);

        // 3. Código
        const inputCodigo = await driver.wait(until.elementLocated(By.css('.modal-input')), 5000);
        await inputCodigo.clear();
        await inputCodigo.sendKeys(contextoPedido.pickupCode);

        const botaoConfirmar = await driver.findElement(By.css('.modal-footer .btn-primary'));
        await driver.executeScript('arguments[0].click();', botaoConfirmar);

        // 4. Validação
        try {
            await driver.wait(until.stalenessOf(primeiroConcluido), 10000);
        } catch (e) {
            assert.fail('O pedido não desapareceu da lista após a entrega.');
        }
    });
});