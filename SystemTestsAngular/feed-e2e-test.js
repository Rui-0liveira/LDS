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
    let xpath = `//nav//a[.//span[contains(@class, 'label') and contains(text(), '${nomeMenu}')]]`;
    let menuLink = await driver.wait(until.elementLocated(By.xpath(xpath)), 10000);
    
    await driver.executeScript("arguments[0].click();", menuLink);
    await driver.sleep(1500);
}

async function criarPost(driver) {
    console.log("Criar Post...");
    await navegarViaSidebar(driver, "Publicações");
    
    await driver.wait(until.urlContains('stand-posts'), 10000);
    await driver.sleep(2000);

    let btnFab = await driver.wait(until.elementLocated(By.css('.fab')), 10000);
    await driver.executeScript("arguments[0].click();", btnFab);

    let textArea = await driver.wait(until.elementLocated(By.css('textarea')), 5000);
    
    await textArea.sendKeys('Este é um post automático criado pelo Selenium!');

    let btnPublicar = await driver.findElement(By.xpath("//button[contains(text(), 'Publicar')]"));
    await driver.wait(until.elementIsEnabled(btnPublicar), 5000);
    await btnPublicar.click();

    try {
        let modal = await driver.findElement(By.css('.modal-backdrop'));
        await driver.wait(until.stalenessOf(modal), 5000);
    } catch(e) {}

    console.log("Post criado.");
    await driver.sleep(2000);
}

async function editarPost(driver) {
    console.log("Editar Post...");
    
    await driver.wait(until.elementLocated(By.css('.post')), 10000);

    let btnEditar = await driver.wait(
        until.elementLocated(By.css('.post:first-child .post-actions button.link')), 
        10000
    );
    
    await driver.executeScript("arguments[0].click();", btnEditar);

    await driver.wait(until.elementLocated(By.xpath("//h3[contains(text(), 'Editar publicação')]")), 5000);

    let textArea = await driver.findElement(By.css('textarea'));
    await textArea.clear();
    await textArea.sendKeys('Este post foi EDITADO com sucesso pelo robot.');

    let btnGuardar = await driver.findElement(By.xpath("//button[contains(text(), 'Guardar')]"));
    await driver.wait(until.elementIsEnabled(btnGuardar), 5000);
    await btnGuardar.click();

    try {
        let modal = await driver.findElement(By.css('.modal-backdrop'));
        await driver.wait(until.stalenessOf(modal), 5000);
    } catch(e) {}

    console.log("Post editado.");
}

(async function fluxoCompletoPosts() {
    let driver = await new Builder().forBrowser('chrome').build();

    try {
        await fazerLogin(driver);
        await criarPost(driver);
        await editarPost(driver);
        console.log("Fluxo de Posts finalizado com sucesso.");

    } catch (erro) {
        console.error("Erro no teste:", erro);
        console.log("URL no erro:", await driver.getCurrentUrl());
    } finally {
        await driver.sleep(3000);
        await driver.quit();
    }
})();