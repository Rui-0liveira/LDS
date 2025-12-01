import { Builder, By, until } from 'selenium-webdriver';

(async function testeVerPedidos() {
    let driver = await new Builder().forBrowser('chrome').build();

    try {
        await driver.get('http://localhost:4200/orders-page'); 

        try {
            await driver.wait(until.elementLocated(By.css('.orders-panel')), 10000);
            console.log("Painel de pedidos carregado.");
        } catch (e) {
            console.log("Aviso: Painel não apareceu (pode ser necessário selecionar um Stand primeiro).");
            return; 
        }

        let colunaPreparacao = await driver.findElements(By.css('.orders-column:first-child .order-card'));
        console.log(`Em Preparação: ${colunaPreparacao.length} pedidos.`);

        if (colunaPreparacao.length > 0) {
            let nomeItem = await colunaPreparacao[0].findElement(By.css('.item-name')).getText();
            console.log(`Primeiro item em preparação: ${nomeItem}`);
        }

        let colunaConcluidos = await driver.findElements(By.css('.orders-column:last-child .order-card'));
        console.log(`Concluídos: ${colunaConcluidos.length} pedidos.`);

    } catch (erro) {
        console.error("ERRO NO TESTE:", erro);
    } finally {
        await driver.sleep(2000);
        await driver.quit();
    }
})();