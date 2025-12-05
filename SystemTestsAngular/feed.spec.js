const { Builder, By, until } = require('selenium-webdriver');
const chrome = require('selenium-webdriver/chrome'); // Apenas as opções, sem o driver
const assert = require('assert');

const URL_BASE = 'http://localhost:4200';

describe('Sistema Angular - Feed de Posts', function() {
    this.timeout(60000); 
    
    let driver;

    before(async function() {
        console.log("   > [1/3] A configurar opções do Chrome...");
        
        let options = new chrome.Options();
        // Flags críticas para evitar bloqueios em Windows/Ambientes de Teste
        options.addArguments('--no-sandbox');
        options.addArguments('--disable-dev-shm-usage');
        options.addArguments('--disable-gpu'); 
        options.addArguments('--remote-debugging-port=9222');
        options.addArguments('--window-size=1920,1080');

        console.log("   > [2/3] A solicitar abertura do browser (Selenium Manager)...");
        try {
            // NÃO usamos require('chromedriver') nem ServiceBuilder.
            // O Builder deteta que falta o driver e o Selenium Manager resolve sozinho.
            driver = await new Builder()
                .forBrowser('chrome')
                .setChromeOptions(options)
                .build();
            console.log("   > [3/3] SUCESSO! Browser aberto.");
        } catch (e) {
            console.error("   !!! FALHA FATAL NO ARRANQUE !!!");
            console.error(e);
            throw e;
        }
    });

    after(async function() {
        if (driver) {
            console.log("   > A fechar browser...");
            await driver.quit();
        }
    });

    it('Deve fazer login e criar um post', async function() {
        console.log("   > A carregar página de login...");
        await driver.get(`${URL_BASE}/login`);
        
        // Login
        await driver.findElement(By.id('email')).sendKeys('estgcafe@example.com');
        await driver.findElement(By.id('password')).sendKeys('estg');
        await driver.findElement(By.css('button[type="submit"]')).click();
        
        console.log("   > Login submetido. À espera da sidebar...");
        await driver.wait(until.elementLocated(By.css('nav.sidebar')), 20000);
        
        // Navegar
        console.log("   > A navegar para Publicações...");
        // Seletor robusto
        let menuLink = await driver.wait(until.elementLocated(By.xpath("//nav//a[contains(., 'Publica')]")), 10000);
        await driver.executeScript("arguments[0].click();", menuLink);
        
        // Criar
        console.log("   > A abrir modal de criação...");
        let btnFab = await driver.wait(until.elementLocated(By.css('.fab')), 10000);
        await driver.executeScript("arguments[0].click();", btnFab);

        let textArea = await driver.wait(until.elementLocated(By.css('textarea')), 5000);
        await textArea.sendKeys('Teste Final Agora Vai');

        let btnPublicar = await driver.findElement(By.xpath("//button[contains(text(), 'Publicar')]"));
        await btnPublicar.click();

        // Validar
        console.log("   > A validar resultado...");
        await driver.sleep(2000);
        let corpo = await driver.findElement(By.tagName('body')).getText();
        assert.ok(corpo.includes('Teste Final Agora Vai'), 'O post não apareceu!');
        console.log("   > TUDO OK!");
    });
});