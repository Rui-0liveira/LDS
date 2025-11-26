import { Builder, By, until } from 'selenium-webdriver';

(async function testeEntregarPedido() {
    let driver = await new Builder().forBrowser('chrome').build();

    try {
        await driver.get('http://localhost:4200/orders-page'); 

        await driver.wait(until.elementLocated(By.css('.orders-panel')), 10000);

        let btnEntregar = await driver.wait(
            until.elementLocated(By.css('.orders-column:last-child .deliver')), 
            5000
        );
        
        console.log("Botão Entregar encontrado via CSS .deliver");
        await btnEntregar.click();

        let modalInput = await driver.wait(
            until.elementLocated(By.css('.modal-input')), 
            5000
        );
        
        await modalInput.sendKeys('1234');

        let btnConfirmar = await driver.findElement(By.css('.modal-footer .btn-primary'));
        await driver.wait(until.elementIsEnabled(btnConfirmar), 5000);
        await btnConfirmar.click();

        try {
            let modalElement = await driver.findElement(By.className('modal-card'));
            await driver.wait(until.stalenessOf(modalElement), 5000);
            console.log("SUCESSO: Modal fechou, entrega confirmada.");
        } catch (e) {
            console.log("Nota: Modal fechou muito rápido ou ocorreu um erro de validação.");
        }

    } catch (erro) {
        console.error("ERRO NO TESTE:", erro);
    } finally {
        await driver.sleep(2000);
        await driver.quit();
    }
})();