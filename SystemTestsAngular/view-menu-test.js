import { Builder, By, until } from 'selenium-webdriver';

(async function testeVerMenu() {
    let driver = await new Builder().forBrowser('chrome').build();

    try {
        await driver.get('http://localhost:4200/stand-menu');

        let btnTodos = await driver.wait(
            until.elementLocated(By.css('.filter-btn.all')), 
            10000
        );

        let textoFiltro = await btnTodos.getText();
        if (textoFiltro.includes("Todos")) {
            console.log("SUCESSO: Filtro 'Todos' encontrado.");
        }

        try {
            await driver.wait(until.elementLocated(By.css('.product-item')), 5000);
            let listaProdutos = await driver.findElements(By.css('.product-item'));
            
            console.log(`SUCESSO: Encontrados ${listaProdutos.length} produtos.`);

            if (listaProdutos.length > 0) {
                let primeiroProduto = listaProdutos[0];
                
                let nomeProduto = await primeiroProduto.findElement(By.css('.product-name')).getText();
                console.log("Nome do 1º produto: " + nomeProduto);

                let toggle = await primeiroProduto.findElement(By.css('.toggle-switch input'));
                let estaAtivo = await toggle.getAttribute('checked');
                
                console.log("O produto está ativo? " + (estaAtivo ? "Sim" : "Não"));
            }

        } catch (e) {
            let msgVazia = await driver.findElement(By.css('.no-products'));
            console.log("AVISO: Lista vazia (mensagem 'Nenhum produto encontrado' detetada).");
        }

    } catch (erro) {
        console.error("ERRO NO TESTE:", erro);
    } finally {
        await driver.sleep(2000);
        await driver.quit();
    }
})();