const assert = require("node:assert/strict");
const path = require("node:path");
const { responder, sugestoes } = require(path.join(__dirname, "..", "src", "SaudeFacil.WebUI", "wwwroot", "js", "chatbot.js"));

function test(name, fn) {
    fn();
    console.log(`OK: ${name}`);
}

test("as respostas de estoque dependem do perfil", () => {
    assert.match(responder("farmacia", "Como importar estoque?"), /planilha/i);
    assert.match(responder("cliente", "Como importar estoque?"), /perfil de farmácia/i);
    assert.match(responder("farmacia", sugestoes.farmacia[1]), /meus produtos/i);
});

test("o chat descreve simulações e não fornece orientação clínica", () => {
    assert.match(responder("cliente", "Como funciona a receita?"), /nenhuma receita/i);
    assert.match(responder("cliente", "Como pagar com PIX?"), /simulado/i);
    assert.match(responder("cliente", "Qual a dose para dor?"), /profissional de saúde/i);
});

test("perguntas desconhecidas têm resposta explícita", () => {
    assert.match(responder("visitante", "Qual é a cor do céu?"), /não encontrei/i);
});
