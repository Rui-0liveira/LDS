import { Builder, By, until } from 'selenium-webdriver';

(async function testeVerPerfil() {
    let driver = await new Builder().forBrowser('chrome').build();

    try {
        await driver.get('http://localhost:4200/stand-profile');

        let titulo = await driver.wait(until.elementLocated(By.css('h2')), 10000);
        let textoTitulo = await titulo.getText();
        
        if(textoTitulo.includes("Editar Perfil")) {
            console.log("SUCESSO: Página de perfil carregada.");
        }

        let inputNome = await driver.findElement(By.name('name'));
        let valorNome = await inputNome.getAttribute('value');
        console.log("Nome atual do Stand: " + valorNome);

        let inputEmail = await driver.findElement(By.name('email'));
        let valorEmail = await inputEmail.getAttribute('value');
        console.log("Email atual: " + valorEmail);

        let badgeStatus = await driver.findElement(By.css('.status-badge'));
        let textoStatus = await badgeStatus.getText();
        console.log("Estado atual do Stand: " + textoStatus);

    } catch (erro) {
        console.error("ERRO NO TESTE:", erro);
    } finally {
        await driver.sleep(2000);
        await driver.quit();
    }
})();