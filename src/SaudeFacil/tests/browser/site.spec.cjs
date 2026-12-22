const { test, expect } = require('@playwright/test');
const path = require('node:path');

test('cadastro, login, compra simulada, histórico e chat', async ({ page }) => {
    const base = process.env.SAUDEFACIL_BROWSER_URL || 'http://127.0.0.1:18770';
    const email = `teste-${Date.now()}@example.com`;
    await page.goto(`${base}/Conta/CadastrarCliente`);
    const campos = {
        Nome: 'Cliente Teste', Cpf: Date.now().toString().slice(-11), Telefone: '11999999999',
        Email: email, Senha: 'ExemploTeste9!', Cep: '12345678', Logradouro: 'Rua Teste',
        Numero: '1', Bairro: 'Centro', Cidade: 'Cidade', Estado: 'SP'
    };
    for (const [nome, valor] of Object.entries(campos))
        await page.locator(`main input[name="${nome}"]`).fill(valor);
    await page.getByRole('button', { name: 'Concluir Cadastro' }).click();
    await expect(page).toHaveURL(/\/Conta\/Login/);
    await page.getByPlaceholder('seuemail@exemplo.com').fill(email);
    await page.getByPlaceholder('Sua senha').fill('ExemploTeste9!');
    await page.getByRole('button', { name: 'Entrar', exact: true }).click();

    await expect(page.locator('#sf-chatbot-container')).toHaveAttribute('data-perfil', 'cliente');
    await page.getByRole('button', { name: 'Abrir assistente' }).click();
    await page.locator('#sf-chat-input').fill('Como funciona o pagamento?');
    await page.locator('#sf-chat-form').getByRole('button', { name: 'Enviar' }).click();
    await expect(page.locator('#sf-chat-messages')).toContainText('pagamento é simulado');

    await page.locator('form[action="/Carrinho/Adicionar"] button').first().click();
    await page.goto(`${base}/Carrinho`);
    await page.getByRole('button', { name: /Confirmar Pedido/ }).click();
    await expect(page).toHaveURL(/\/Carrinho\/Confirmacao\//);
    await expect(page.locator('main p').first()).toHaveText(/O número do seu pedido é:\s*\d+/);
    await page.goto(`${base}/Carrinho/MeusPedidos`);
    await expect(page.getByRole('heading', { name: /Pedido #\d+/ })).toHaveCount(1);
    await expect(page.locator('main')).toContainText('Pendente');
});

test('farmácia revisa importação e gerencia seus produtos', async ({ page, browser }) => {
    test.slow();
    const base = process.env.SAUDEFACIL_BROWSER_URL || 'http://127.0.0.1:18770';
    const identificador = Date.now().toString();
    const email = `farmacia-${identificador}@example.com`;
    await page.goto(`${base}/Conta/CadastrarFarmacia`);
    const campos = {
        NomeFantasia: 'Farmácia Teste', Cnpj: `9${identificador}`, Telefone: '1133334444',
        Email: email, Senha: 'ExemploTeste9!', Cep: '12345678', Logradouro: 'Rua Teste',
        Numero: '1', Bairro: 'Centro', Cidade: 'Cidade', Estado: 'SP'
    };
    for (const [nome, valor] of Object.entries(campos))
        await page.locator(`main input[name="${nome}"]`).fill(valor);
    await page.getByRole('button', { name: 'Cadastrar Farmácia' }).click();
    await expect(page).toHaveURL(/\/Conta\/Login/);
    await page.getByPlaceholder('seuemail@exemplo.com').fill(email);
    await page.getByPlaceholder('Sua senha').fill('ExemploTeste9!');
    await page.getByRole('button', { name: 'Entrar', exact: true }).click();
    await expect(page.locator('#sf-chatbot-container')).toHaveAttribute('data-perfil', 'farmacia');
    await page.goto(`${base}/Carrinho/MeusPedidos`);
    await expect(page).toHaveURL(/\/Conta\/AcessoNegado/);
    await expect(page.getByRole('heading', { name: 'Acesso negado' })).toBeVisible();

    await page.goto(`${base}/Farmacia/ImportarProdutos`);
    await page.locator('input[type=file]').setInputFiles(path.join(__dirname, 'importacao-teste.xlsx'));
    await page.getByRole('button', { name: 'Analisar planilha' }).click();
    await expect(page.locator('main')).toContainText('Nenhum produto foi salvo ainda');
    await expect(page.locator('main')).toContainText('Linha 3');
    await expect(page.locator('main')).toContainText(/10[,.]00/);
    await page.getByRole('button', { name: 'Confirmar importação dos produtos válidos' }).click();
    const produto = page.getByRole('row', { name: /Produto Importado/ });
    await expect(produto).toContainText('Ativo');
    const urlEdicao = await produto.getByRole('link', { name: 'Editar' }).getAttribute('href');
    const outroContexto = await browser.newContext();
    const outraPagina = await outroContexto.newPage();
    await outraPagina.goto(`${base}/Conta/CadastrarFarmacia`);
    const outraFarmacia = { ...campos, Cnpj: `8${identificador}`, Email: `outra-${identificador}@example.com` };
    for (const [nome, valor] of Object.entries(outraFarmacia))
        await outraPagina.locator(`main input[name="${nome}"]`).fill(valor);
    await outraPagina.getByRole('button', { name: 'Cadastrar Farmácia' }).click();
    await expect(outraPagina).toHaveURL(/\/Conta\/Login/);
    await outraPagina.getByPlaceholder('seuemail@exemplo.com').fill(outraFarmacia.Email);
    await outraPagina.getByPlaceholder('Sua senha').fill(outraFarmacia.Senha);
    await outraPagina.getByRole('button', { name: 'Entrar', exact: true }).click();
    expect((await outraPagina.goto(`${base}${urlEdicao}`)).status()).toBe(404);
    await outraPagina.goto(`${base}/Farmacia/Produtos`);
    const token = await outraPagina.locator('input[name=__RequestVerificationToken]').first().inputValue();
    const resposta = await outraPagina.request.post(`${base}/Farmacia/DesativarProduto`, {
        form: { id: urlEdicao.split('/').pop(), __RequestVerificationToken: token }
    });
    expect(resposta.status()).toBe(404);
    await outroContexto.close();

    await produto.getByRole('link', { name: 'Editar' }).click();
    await page.locator('input[name=Nome]').fill('Produto Editado');
    await page.locator('input[name=Estoque]').fill('7');
    await page.getByRole('button', { name: 'Salvar' }).click();
    const editado = page.getByRole('row', { name: /Produto Editado/ });
    await expect(editado).toContainText('7');
    await editado.getByRole('button', { name: 'Desativar' }).click();
    await expect(page.getByRole('row', { name: /Produto Editado/ })).toContainText('Desativado');
    await page.goto(`${base}/Home/Buscar?termo=Produto%20Editado`);
    await expect(page.locator('main')).not.toContainText('Produto Editado');
});

test('localização de referência e avaliações são identificadas corretamente', async ({ page }) => {
    const base = process.env.SAUDEFACIL_BROWSER_URL || 'http://127.0.0.1:18770';
    await page.goto(`${base}/Home/MaisProximas?lat=NaN&lon=NaN`);
    await expect(page.locator('main')).toContainText('centro de São Paulo como referência');
    await page.locator('.card').filter({ hasText: 'Farmácia Saúde & Cia' })
        .getByRole('link', { name: 'Ver Catálogo' }).click();
    await expect(page.locator('main')).toContainText('Ainda sem avaliações');
});
