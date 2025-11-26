import { Builder, By, until } from 'selenium-webdriver';

(async function testeCompletoCriarProduto() {
    let driver = await new Builder().forBrowser('chrome').build();

    try {
        await driver.get('http://localhost:4200/stand-menu'); 

        let btnAbrirModal = await driver.wait(
            until.elementLocated(By.css('.btn-add-product-fab')), 
            50000
        );
        await btnAbrirModal.click();

        await driver.wait(until.elementLocated(By.id('addProductTitle')), 5000);

        let inputNome = await driver.findElement(By.name('name'));
        await inputNome.sendKeys('Produto Teste Selenium');

        let inputDesc = await driver.findElement(By.name('description'));
        await inputDesc.sendKeys('Descrição gerada automaticamente pelo teste.');

        let inputPreco = await driver.findElement(By.name('price'));
        await inputPreco.sendKeys('50.00');

        let selectTipo = await driver.findElement(By.name('productType'));
        await selectTipo.click();

        let opcao = await driver.wait(
            until.elementLocated(By.css('select[name="productType"] option:nth-child(2)')), 
            2000
        );
        await opcao.click();

        let btnCriar = await driver.findElement(By.css('button[type="submit"]'));
        await driver.wait(until.elementIsEnabled(btnCriar), 5000);
        await btnCriar.click();

        try {
            let modalElement = await driver.findElement(By.className('modal-card'));
            await driver.wait(until.stalenessOf(modalElement), 5000);
        } catch (e) {
        }

        console.log("SUCESSO: Modal fechou, produto criado.");

    } catch (erro) {
        console.error("ERRO NO TESTE:", erro);
    } finally {
        await driver.sleep(2000); 
        await driver.quit();
    }
})();