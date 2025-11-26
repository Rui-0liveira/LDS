import { Builder, By, until } from 'selenium-webdriver';

(async function testeEditarPerfil() {
    let driver = await new Builder().forBrowser('chrome').build();

    try {
        await driver.get('http://localhost:4200/stand-profile');

        let btnToggle = await driver.wait(until.elementLocated(By.css('.btn-toggle')), 10000);
        console.log("A mudar o estado do stand...");
        await btnToggle.click();

        let inputNome = await driver.findElement(By.name('name'));
        await inputNome.clear();
        await inputNome.sendKeys('Stand Selenium Editado');

        let selectTipo = await driver.findElement(By.name('standType'));
        await selectTipo.click();
        
        let opcao = await driver.wait(until.elementLocated(By.css('select[name="standType"] option:last-child')), 2000);
        await opcao.click();

        let btnGuardar = await driver.findElement(By.css('.btn-primary'));
        await driver.wait(until.elementIsEnabled(btnGuardar), 5000);
        
        console.log("A guardar alterações...");
        await btnGuardar.click();

        let msgSucesso = await driver.wait(until.elementLocated(By.css('.success-message')), 5000);
        let textoSucesso = await msgSucesso.getText();

        console.log("SUCESSO: " + textoSucesso);

    } catch (erro) {
        console.error("ERRO NO TESTE:", erro);
    } finally {
        await driver.sleep(2000);
        await driver.quit();
    }
})();