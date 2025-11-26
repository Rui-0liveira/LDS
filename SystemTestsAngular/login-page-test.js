import { Builder, By, until } from 'selenium-webdriver';

(async function testeLogin() {
    let driver = await new Builder().forBrowser('chrome').build();

    try {
        await driver.get('http://localhost:4200/login');

        let inputEmail = await driver.wait(
            until.elementLocated(By.id('email')), 
            10000
        );
        await inputEmail.sendKeys('stand@example.com');

        let inputPassword = await driver.findElement(By.id('password'));
        await inputPassword.sendKeys('123456');

        let btnLogin = await driver.findElement(By.css('button[type="submit"]'));
        await driver.wait(until.elementIsEnabled(btnLogin), 5000);
        await btnLogin.click();

        await driver.wait(until.urlContains('stand'), 10000);

        console.log("SUCESSO: Login efetuado e redirecionado.");

    } catch (erro) {
        console.error("ERRO NO TESTE:", erro);
    } finally {
        await driver.sleep(2000);
        await driver.quit();
    }
})();