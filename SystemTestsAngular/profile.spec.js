const { Builder, By, until } = require('selenium-webdriver');
const chrome = require('selenium-webdriver/chrome'); // <--- Importante
const assert = require('assert');

const URL_BASE = 'http://localhost:4200';

// --- FUNÇÕES AUXILIARES ---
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

async function fazerLogin(driver) {
    await driver.get(`${URL_BASE}/login`);
    const inputEmail = await driver.wait(until.elementLocated(By.id('email')), 15000);
    await inputEmail.sendKeys('estgcafe@example.com');
    await driver.findElement(By.id('password')).sendKeys('estg');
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

async function guardarAlteracoes(driver) {
    const btnGuardar = await driver.findElement(By.css('button[type="submit"]'));
    await driver.wait(until.elementIsEnabled(btnGuardar), 5000);
    await btnGuardar.click();

    const successBanner = await driver.wait(until.elementLocated(By.css('.success-message')), 10000);
    assert.ok(await successBanner.isDisplayed(), 'A mensagem de sucesso não apareceu.');

    await driver.sleep(500);
    try {
        await driver.wait(until.stalenessOf(successBanner), 4000);
    } catch (_) {}
}

// --- ESTRUTURA MOCHA ---

describe('Sistema Angular - Perfil de Utilizador', function() {
    this.timeout(60000);
    
    let driver;
    let nomeOriginal = ""; 

    // --- CONFIGURAÇÃO BLINDADA DO CHROME ---
    before(async function() {
        console.log("   > [Profile] A configurar driver...");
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
            console.log("   > [Profile] Browser aberto com sucesso.");
        } catch (e) {
            console.error("   !!! ERRO AO ABRIR BROWSER !!!", e);
            throw e;
        }
    });

    after(async function() {
        if (driver) await driver.quit();
    });

    // --- TESTE 1: LOGIN ---
    it('Deve efetuar login com sucesso', async function() {
        await fazerLogin(driver);
        let sidebar = await driver.findElements(By.css('nav.sidebar'));
        assert.ok(sidebar.length > 0, 'Sidebar não encontrada após login.');
    });

    // --- TESTE 2: ALTERAR NOME ---
    it('Deve alterar o nome do stand e guardar', async function() {
        await navegarViaSidebar(driver, 'Perfil');
        await driver.wait(until.urlContains('stand-profile'), 10000);

        const nomeInput = await driver.wait(until.elementLocated(By.name('name')), 10000);
        await driver.sleep(1000);

        nomeOriginal = await nomeInput.getAttribute('value');
        const nomeNovo = gerarNovoNome(nomeOriginal);

        await nomeInput.clear();
        await nomeInput.sendKeys(nomeNovo);

        console.log(`      > Alterando nome para: ${nomeNovo}`);
        await guardarAlteracoes(driver);

        const valorAtual = await driver.findElement(By.name('name')).getAttribute('value');
        assert.strictEqual(valorAtual, nomeNovo, 'O nome não foi persistido corretamente.');
    });

    // --- TESTE 3: REVERTER (LIMPEZA) ---
    it('Deve reverter o nome para o original', async function() {
        if (!nomeOriginal || nomeOriginal.trim().length <= 1) this.skip();

        const nomeInput = await driver.findElement(By.name('name'));
        await nomeInput.clear();
        await nomeInput.sendKeys(nomeOriginal);

        console.log(`      > Revertendo para: ${nomeOriginal}`);
        await guardarAlteracoes(driver);

        const valorAtual = await driver.findElement(By.name('name')).getAttribute('value');
        assert.strictEqual(valorAtual, nomeOriginal, 'A reversão do nome falhou.');
    });
});