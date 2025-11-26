import { Builder, By, until } from 'selenium-webdriver';

(async function testeVerPosts() {
    let driver = await new Builder().forBrowser('chrome').build();

    try {
        await driver.get('http://localhost:4200/stand-posts');

        let elementoTitulo = await driver.wait(
            until.elementLocated(By.css('header h2')), 
            10000
        );

        let textoAtual = await elementoTitulo.getText();
        if (textoAtual === "Publicações") {
            console.log("SUCESSO: Título correto.");
        } else {
            console.error("ERRO: Título incorreto: " + textoAtual);
        }

        try {
            await driver.wait(until.elementLocated(By.css('.post')), 5000);
            let listaPosts = await driver.findElements(By.css('.post'));
            
            console.log(`SUCESSO: Encontrados ${listaPosts.length} posts.`);

            if (listaPosts.length > 0) {
                let textoPrimeiroPost = await listaPosts[0].findElement(By.css('.text')).getText();
                console.log("Texto do 1º post: " + textoPrimeiroPost);
            }

        } catch (e) {
            console.warn("AVISO: Nenhum post encontrado ou demorou muito a carregar.");
        }

    } catch (erro) {
        console.error("ERRO NO TESTE:", erro);
    } finally {
        await driver.sleep(2000);
        await driver.quit();
    }
})();