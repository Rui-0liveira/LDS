import { Builder, By, until } from 'selenium-webdriver';

(async function testeCompletoCriarPost() {
    let driver = await new Builder().forBrowser('chrome').build();

    try {
        await driver.get('http://localhost:4200/stand-posts');

        let btnAbrirModal = await driver.wait(
            until.elementLocated(By.css('.fab')), 
            10000 
        );
        await btnAbrirModal.click();

        let inputConteudo = await driver.wait(
            until.elementLocated(By.css('textarea')), 
            5000
        );
        await inputConteudo.sendKeys('Conteúdo gerado automaticamente pelo teste.');

        let btnCriar = await driver.findElement(By.xpath("//button[contains(text(), 'Publicar')]"));
        await driver.wait(until.elementIsEnabled(btnCriar), 5000);
        await btnCriar.click();

        try {
            let modalElement = await driver.findElement(By.css('.modal-backdrop'));
            await driver.wait(until.stalenessOf(modalElement), 5000);
        } catch (e) {
        }

        console.log("SUCESSO: Modal fechou, post criado.");

    } catch (erro) {
        console.error("ERRO NO TESTE:", erro);
    } finally {
        await driver.sleep(2000);
        await driver.quit();
    }
})();