import { Builder, By, until } from 'selenium-webdriver';

const URL_BASE = 'http://localhost:4200';

async function fazerLogin(driver) {
    await driver.get(`${URL_BASE}/login`);

    let inputEmail = await driver.wait(until.elementLocated(By.id('email')), 15000);
    await inputEmail.sendKeys('estgcafe@example.com'); 

    await driver.findElement(By.id('password')).sendKeys('estg');

    let btnLogin = await driver.findElement(By.css('button[type="submit"]'));
    await btnLogin.click();

    await driver.wait(until.elementLocated(By.css('nav.sidebar')), 15000);
}

async function navegarViaSidebar(driver, nomeMenu) {
    // XPath procura o link <a> que contem o span com o texto desejado
    let xpath = `//nav//a[.//span[contains(@class, 'label') and contains(text(), '${nomeMenu}')]]`;
    
    // 1. Encontrar o elemento
    let menuLink = await driver.wait(until.elementLocated(By.xpath(xpath)), 10000);
    
    // 2. CORREÇÃO PRINCIPAL: Forçar o clique via JS para evitar falhas de interceção
    await driver.executeScript("arguments[0].click();", menuLink);
    
    // 3. Pequena pausa para garantir a troca de rota
    await driver.sleep(1500);
}

async function criarProduto(driver) {
    await navegarViaSidebar(driver, "Menu");
    
    // Garantir que estamos na URL certa antes de prosseguir
    await driver.wait(until.urlContains('stand-menu'), 10000);
    await driver.sleep(2000);

    let btnFab = await driver.wait(until.elementLocated(By.css('.btn-add-product-fab')), 10000);
    // Clique forçado
    await driver.executeScript("arguments[0].click();", btnFab);

    await driver.wait(until.elementLocated(By.id('addProductTitle')), 10000);

    await driver.findElement(By.name('name')).sendKeys('AAAAAAAAAAAAAAAAAAAAAAAAAA');
    await driver.findElement(By.name('description')).sendKeys('Criado automaticamente.');
    await driver.findElement(By.name('price')).sendKeys('50.00');
    
    await driver.findElement(By.name('productType')).click();
    await driver.wait(until.elementLocated(By.css('select[name="productType"] option:nth-child(2)')), 2000).click();

    let btnCriar = await driver.findElement(By.css('button[type="submit"]'));
    await driver.wait(until.elementIsEnabled(btnCriar), 5000);
    await btnCriar.click();

    try {
        let modal = await driver.findElement(By.className('modal-card'));
        await driver.wait(until.stalenessOf(modal), 5000);
    } catch(e) {}

    // Pausa para a lista atualizar com o novo produto
    await driver.sleep(2000);
}

async function editarProduto(driver) {
    // Garantir que ainda estamos na página de menu
    await driver.wait(until.urlContains('stand-menu'), 5000);

    // Selecionar o primeiro produto da lista
    let primeiroProduto = await driver.wait(until.elementLocated(By.css('.product-item .product-info')), 10000);
    // Clique forçado
    await driver.executeScript("arguments[0].click();", primeiroProduto);

    // Esperar navegação para detalhes
    await driver.wait(until.elementLocated(By.xpath("//h2[contains(text(), 'Detalhes do Produto')]")), 10000);

    // Verificar se existe loading e esperar que desapareça
    try {
        let loadingMsg = await driver.findElement(By.css('.loading-message'));
        await driver.wait(until.stalenessOf(loadingMsg), 5000);
    } catch(e) {
        // Ignorar se não houver loading
    }

    // Esperar pelo formulário
    await driver.wait(until.elementLocated(By.css('.product-form')), 10000);
    await driver.sleep(1000);

    // Botão Editar (Primary)
    let btnEditarMode = await driver.wait(
        until.elementLocated(By.css('.form-footer .btn-primary')), 
        10000
    );
    await driver.executeScript("arguments[0].click();", btnEditarMode);

    // Editar Nome
    let inputNome = await driver.wait(until.elementLocated(By.name('name')), 5000);
    await inputNome.clear(); 
    await inputNome.sendKeys('BBBBBBBBBBBBBBBBBBBBBBBBBBB');

    // Editar Preço
    let inputPreco = await driver.findElement(By.name('price'));
    await inputPreco.clear();
    await inputPreco.sendKeys('999.99');

    // Botão Guardar
    let btnGuardar = await driver.findElement(By.css('button[type="submit"]'));
    await driver.wait(until.elementIsEnabled(btnGuardar), 5000);
    await btnGuardar.click();

    // Validar visualmente que guardou (botão Editar volta a aparecer)
    await driver.sleep(1000);
    await driver.wait(
        until.elementLocated(By.css('.form-footer .btn-primary')), 
        10000
    );
}

(async function fluxoCompleto() {
    let driver = await new Builder().forBrowser('chrome').build();

    try {
        await fazerLogin(driver);
        await criarProduto(driver);
        await editarProduto(driver);
        console.log("Fluxo completo finalizado com sucesso.");

    } catch (erro) {
        console.error("Erro no teste:", erro);
        console.log("URL no erro:", await driver.getCurrentUrl());
    } finally {
        await driver.sleep(3000);
        await driver.quit();
    }
})();