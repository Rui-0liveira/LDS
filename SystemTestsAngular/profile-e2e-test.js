import { Builder, By, until } from 'selenium-webdriver';

const URL_BASE = 'http://localhost:4200';

async function fazerLogin(driver) {
    await driver.get(`${URL_BASE}/login`);

    const inputEmail = await driver.wait(until.elementLocated(By.id('email')), 15000);
    await inputEmail.sendKeys('stand1@example.com');

    await driver.findElement(By.id('password')).sendKeys('123456');

    const btnLogin = await driver.findElement(By.css('button[type="submit"]'));
    await btnLogin.click();

    await driver.wait(until.elementLocated(By.css('nav.sidebar')), 15000);
}

async function navegarViaSidebar(driver, nomeMenu) {
    const xpath = `//nav//a[.//span[contains(@class, 'label') and contains(text(), '${nomeMenu}')]]`;
    const menuLink = await driver.wait(until.elementLocated(By.xpath(xpath)), 10000);
    await driver.executeScript('arguments[0].click();', menuLink);
    await driver.sleep(1500);
}

async function editarPerfil(driver) {
    console.log('Editar Perfil...');
    await navegarViaSidebar(driver, 'Perfil');

    await driver.wait(until.urlContains('stand-profile'), 10000);
    const nomeInput = await driver.wait(until.elementLocated(By.name('name')), 10000);
    await driver.sleep(1000);

    const nomeOriginal = await nomeInput.getAttribute('value');
    const nomeAtualizado = gerarNovoNome(nomeOriginal);

    await atualizarNome(driver, nomeAtualizado);
    console.log(`Nome alterado para: ${nomeAtualizado}`);
    await guardarAlteracoes(driver);

    if (nomeOriginal && nomeOriginal.trim().length > 1 && nomeOriginal !== nomeAtualizado) {
        await atualizarNome(driver, nomeOriginal);
        console.log('Nome revertido para o original.');
        await guardarAlteracoes(driver);
    }
}

function gerarNovoNome(nomeOriginal) {
    const sufixo = new Date().toISOString().slice(11, 19).replace(/:/g, '');
    if (!nomeOriginal || !nomeOriginal.trim()) {
        return `Stand QA ${sufixo}`;
    }

    if (nomeOriginal.includes('[QA')) {
        return `${nomeOriginal.replace(/\s*\[QA.*?\]/, '')} [QA${sufixo}]`;
    }

    return `${nomeOriginal.trim()} [QA${sufixo}]`;
}

async function atualizarNome(driver, novoNome) {
    const input = await driver.findElement(By.name('name'));
    await input.clear();
    await input.sendKeys(novoNome);
}

async function guardarAlteracoes(driver) {
    const btnGuardar = await driver.findElement(By.css('button[type="submit"]'));
    await driver.wait(until.elementIsEnabled(btnGuardar), 5000);
    await btnGuardar.click();

    const successBanner = await driver.wait(until.elementLocated(By.css('.success-message')), 10000);
    await driver.sleep(500);
    try {
        await driver.wait(until.stalenessOf(successBanner), 4000);
    } catch (_) {}
}

(async function fluxoEditarPerfil() {
    const driver = await new Builder().forBrowser('chrome').build();

    try {
        await fazerLogin(driver);
        await editarPerfil(driver);
        console.log('Teste de edição de perfil concluído com sucesso.');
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
