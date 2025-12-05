const { Builder, By, until } = require('selenium-webdriver');
const chrome = require('selenium-webdriver/chrome'); // <--- Importante para as opções
const assert = require('assert');

const URL_BASE = 'http://localhost:4200';

// --- FUNÇÕES AUXILIARES ---

async function fazerLogin(driver) {
    console.log("      > A fazer login...");
    await driver.get(`${URL_BASE}/login`);
    let inputEmail = await driver.wait(until.elementLocated(By.id('email')), 15000);
    await inputEmail.sendKeys('estgcafe@example.com'); 
    await driver.findElement(By.id('password')).sendKeys('estg');
    let btnLogin = await driver.findElement(By.css('button[type="submit"]'));
    await btnLogin.click();
    await driver.wait(until.elementLocated(By.css('nav.sidebar')), 15000);
}

async function navegarViaSidebar(driver, nomeMenu) {
    console.log(`      > A navegar para: ${nomeMenu}`);
    let xpath = `//nav//a[.//span[contains(@class, 'label') and contains(text(), '${nomeMenu}')]]`;
    let menuLink = await driver.wait(until.elementLocated(By.xpath(xpath)), 10000);
    await driver.executeScript("arguments[0].click();", menuLink);
    await driver.sleep(1500);
}

// --- ESTRUTURA DE TESTE MOCHA ---

describe('Sistema Angular - Gestão de Produtos', function() {
    this.timeout(60000); // 60 segundos
    
    let driver;

    // --- CONFIGURAÇÃO VENCEDORA (IGUAL AO FEED) ---
    before(async function() {
        console.log("   > [Menu] A configurar driver...");
        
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
            console.log("   > [Menu] Browser aberto com sucesso.");
        } catch (e) {
            console.error("   !!! ERRO AO ABRIR BROWSER !!!", e);
            throw e;
        }
    });

    after(async function() {
        if (driver) {
            console.log("   > [Menu] A fechar browser...");
            await driver.quit();
        }
    });

    // --- TESTE 1: LOGIN ---
    it('Deve efetuar login com sucesso', async function() {
        await fazerLogin(driver);
        
        // Validação
        let sidebar = await driver.findElements(By.css('nav.sidebar'));
        assert.ok(sidebar.length > 0, 'O login falhou: Sidebar não encontrada.');
    });

    // --- TESTE 2: CRIAR PRODUTO ---
    it('Deve criar um novo produto no Menu', async function() {
        await navegarViaSidebar(driver, "Menu");
        
        await driver.wait(until.urlContains('stand-menu'), 10000);
        await driver.sleep(2000);

        console.log("      > A abrir modal de criação...");
        let btnFab = await driver.wait(until.elementLocated(By.css('.btn-add-product-fab')), 10000);
        await driver.executeScript("arguments[0].click();", btnFab);

        await driver.wait(until.elementLocated(By.id('addProductTitle')), 10000);

        // Preencher formulário
        const nomeProduto = 'AAAAAAAAAAAAAAAAAAAAAAAAAA';
        await driver.findElement(By.name('name')).sendKeys(nomeProduto);
        await driver.findElement(By.name('description')).sendKeys('Criado automaticamente.');
        await driver.findElement(By.name('price')).sendKeys('50.00');
        
        await driver.findElement(By.name('productType')).click();
        await driver.wait(until.elementLocated(By.css('select[name="productType"] option:nth-child(2)')), 2000).click();

        let btnCriar = await driver.findElement(By.css('button[type="submit"]'));
        await driver.wait(until.elementIsEnabled(btnCriar), 5000);
        await btnCriar.click();

        // Esperar modal fechar
        try {
            let modal = await driver.findElement(By.className('modal-card'));
            await driver.wait(until.stalenessOf(modal), 5000);
        } catch(e) {}

        await driver.sleep(2000);

        // Validação
        let corpoPagina = await driver.findElement(By.tagName('body')).getText();
        assert.ok(corpoPagina.includes(nomeProduto), 'O produto criado não apareceu na lista.');
    });

    // --- TESTE 3: EDITAR PRODUTO ---
    it('Deve editar o produto criado', async function() {
        console.log("      > A selecionar produto para editar...");
        // Selecionar o primeiro produto
        let primeiroProduto = await driver.wait(until.elementLocated(By.css('.product-item .product-info')), 10000);
        await driver.executeScript("arguments[0].click();", primeiroProduto);

        // Esperar detalhes
        await driver.wait(until.elementLocated(By.xpath("//h2[contains(text(), 'Detalhes do Produto')]")), 10000);

        // Lidar com loading
        try {
            let loadingMsg = await driver.findElement(By.css('.loading-message'));
            await driver.wait(until.stalenessOf(loadingMsg), 5000);
        } catch(e) {}

        await driver.wait(until.elementLocated(By.css('.product-form')), 10000);
        await driver.sleep(1000);

        // Entrar em modo de edição
        let btnEditarMode = await driver.wait(
            until.elementLocated(By.css('.form-footer .btn-primary')), 
            10000
        );
        await driver.executeScript("arguments[0].click();", btnEditarMode);

        // Alterar dados
        const novoNome = 'BBBBBBBBBBBBBBBBBBBBBBBBBBB';
        let inputNome = await driver.wait(until.elementLocated(By.name('name')), 5000);
        await inputNome.clear(); 
        await inputNome.sendKeys(novoNome);

        let inputPreco = await driver.findElement(By.name('price'));
        await inputPreco.clear();
        await inputPreco.sendKeys('999.99');

        // Guardar
        let btnGuardar = await driver.findElement(By.css('button[type="submit"]'));
        await driver.wait(until.elementIsEnabled(btnGuardar), 5000);
        await btnGuardar.click();

        // Validar visualmente que o botão "Editar" voltou
        await driver.sleep(1000);
        await driver.wait(
            until.elementLocated(By.css('.form-footer .btn-primary')), 
            10000
        );
        
        // Validação Final
        let valorInputNome = await inputNome.getAttribute('value');
        assert.strictEqual(valorInputNome, novoNome, 'O nome do produto não foi atualizado corretamente.');
    });
});