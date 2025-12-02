import { Builder, By, until } from 'selenium-webdriver';

const URL_BASE = 'http://localhost:4200';
const API_BASE = 'http://localhost:5000/api';

async function obterPedidoParaEntrega() {
    const loginResponse = await fetch(`${API_BASE}/auth/login`, {
        method: 'POST',
        headers: { 'Content-Type': 'application/json' },
        body: JSON.stringify({
            email: 'uni.stand@example.com',
            password: 'UniStand#2025'
        })
    });

    if (!loginResponse.ok) {
        throw new Error(`Falha no login da API (${loginResponse.status}).`);
    }

    const { access } = await loginResponse.json();
    const authHeaders = { Authorization: `Bearer ${access}` };

    const meResponse = await fetch(`${API_BASE}/auth/me`, { headers: authHeaders });
    if (!meResponse.ok) {
        throw new Error('Não foi possível obter o ID do stand.');
    }
    const currentUser = await meResponse.json();
    const standId = currentUser.id;

    const ordersResponse = await fetch(`${API_BASE}/stands/${standId}/active_orders`, { headers: authHeaders });
    if (!ordersResponse.ok) {
        throw new Error('Não foi possível consultar os pedidos ativos.');
    }

    const activeOrders = await ordersResponse.json();
    const ongoing = activeOrders.ongoing ?? [];
    const done = activeOrders.done ?? [];

    if (!ongoing.length && !done.length) {
        throw new Error('Não existem pedidos para entregar.');
    }

    const alvo = ongoing[0] ?? done[0];

    return {
        standId,
        pickupCode: alvo.pickupCode,
        precisaPromover: ongoing.length > 0
    };
}

async function fazerLogin(driver) {
    await driver.get(`${URL_BASE}/login`);

    const inputEmail = await driver.wait(until.elementLocated(By.id('email')), 15000);
    await inputEmail.sendKeys('uni.stand@example.com');

    await driver.findElement(By.id('password')).sendKeys('UniStand#2025');

    const btnLogin = await driver.findElement(By.css('button[type="submit"]'));
    await btnLogin.click();

    await driver.wait(until.elementLocated(By.css('nav.sidebar')), 15000);
}

async function entregarPedido(driver, contextoPedido) {
    console.log('Entregar Pedido...');
    await driver.get(`${URL_BASE}/stand-orders`);

    await driver.wait(until.elementLocated(By.css('.orders-panel')), 10000);

    if (contextoPedido.precisaPromover) {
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

    const primeiroConcluido = await driver.wait(
        until.elementLocated(By.css('.orders-column:nth-of-type(2) .order-card')),
        10000
    );
    const botaoEntregar = await primeiroConcluido.findElement(By.css('button.deliver'));
    await driver.executeScript('arguments[0].scrollIntoView(true);', botaoEntregar);
    await driver.sleep(800);
    await driver.executeScript('arguments[0].click();', botaoEntregar);

    const inputCodigo = await driver.wait(until.elementLocated(By.css('.modal-input')), 5000);
    await inputCodigo.clear();
    await inputCodigo.sendKeys(contextoPedido.pickupCode);

    const botaoConfirmar = await driver.findElement(By.css('.modal-footer .btn-primary'));
    await driver.executeScript('arguments[0].click();', botaoConfirmar);

    await driver.wait(until.stalenessOf(primeiroConcluido), 10000);
}






(async function fluxoOrder() {
    const driver = await new Builder().forBrowser('chrome').build();

    try {
        const contextoPedido = await obterPedidoParaEntrega();
        await fazerLogin(driver);
        await entregarPedido(driver, contextoPedido);

        console.log('Teste de entregar pedido');
    } catch (erro) {
        console.error('Erro no teste:', erro);
        try {
            console.log('URL no erro:', await driver.getCurrentUrl());
        } catch (_) {}
    } finally {
        await driver.sleep(3000);
        await driver.quit();
    }
})();
