(function () {
    "use strict";

    const sugestoes = {
        visitante: ["Como buscar produtos?", "Como me cadastrar?", "Como funciona a receita?"],
        cliente: ["Como usar o carrinho?", "Como funciona o pagamento?", "Como funciona a receita?"],
        farmacia: ["Como importar estoque?", "Como gerenciar produtos?", "Como redefinir minha senha?"]
    };

    function responder(perfil, texto) {
        const pergunta = texto.normalize("NFD").replace(/[\u0300-\u036f]/g, "").toLowerCase();
        if (/dose|dosagem|sintoma|diagnostic|tratamento|posso tomar|remedio para/.test(pergunta))
            return "Posso ajudar apenas com o uso do site. Para dúvidas sobre saúde ou medicamentos, procure um profissional de saúde.";
        if (/receita|prescri/.test(pergunta))
            return "Este site é educativo. Para itens que exigem receita, confirme a simulação no carrinho. Nenhuma receita é enviada ou verificada.";
        if (/pagamento|pagar|pix|cartao|cobranca/.test(pergunta))
            return "O pagamento é simulado: nenhuma cobrança é realizada.";
        if (/senha|redefinir|recuperar/.test(pergunta))
            return perfil === "farmacia"
                ? "Uma pessoa administradora pode redefinir a senha da farmácia pelo terminal local, conforme o README."
                : "A recuperação de senha pelo site ainda não está disponível.";
        if (perfil === "farmacia" && /gerenciar|editar|desativar/.test(pergunta) && /produto|estoque|medicamento/.test(pergunta))
            return "Acesse Meus Produtos no menu para consultar, editar ou desativar os produtos da sua farmácia.";
        if (/importar|importacao|planilha|excel|estoque/.test(pergunta))
            return perfil === "farmacia"
                ? "Acesse Importar no menu e envie uma planilha .xlsx. Revise a prévia e confirme os produtos válidos. O limite é 5 MB e 5.000 produtos."
                : "A importação de estoque está disponível para usuários com perfil de farmácia.";
        if (/carrinho|sacola|pedido|comprar|compra/.test(pergunta))
            return perfil === "farmacia"
                ? "O carrinho e a simulação de pedidos são destinados ao perfil de cliente."
                : "Adicione produtos ao carrinho, entre como cliente e confirme a simulação. O pagamento não é real.";
        if (perfil === "farmacia" && /cadastr/.test(pergunta) && /produto|medicamento/.test(pergunta))
            return "Para cadastrar produtos em lote, use a opção Importar no menu da farmácia.";
        if (/cadastrar|cadastro|conta|registrar/.test(pergunta))
            return perfil === "visitante"
                ? "Use as opções de cadastro no menu para criar uma conta de cliente ou farmácia."
                : "Você já está conectado. As opções disponíveis dependem do seu perfil.";
        if (/buscar|busca|pesquisar|produto|medicamento|farmacia|proxima/.test(pergunta))
            return perfil === "farmacia"
                ? "Para cadastrar produtos em lote, use a opção Importar no menu da farmácia."
                : "Use a busca no site para encontrar produtos ou a opção Mais Próximas para consultar farmácias.";
        if (/oi\b|ola\b|bom dia|boa tarde|boa noite/.test(pergunta))
            return "Olá! Posso ajudar com dúvidas sobre o funcionamento do site.";
        return "Não encontrei uma resposta para essa pergunta. Tente uma das sugestões ou pergunte sobre cadastro, busca, carrinho, receitas ou importação.";
    }

    if (typeof module !== "undefined" && module.exports)
        module.exports = { responder, sugestoes };

    if (typeof document === "undefined")
        return;

    document.addEventListener("DOMContentLoaded", function () {
        const container = document.getElementById("sf-chatbot-container");
        if (!container) return;
        const perfil = Object.hasOwn(sugestoes, container.dataset.perfil) ? container.dataset.perfil : "visitante";
        const box = document.getElementById("sf-chat-box");
        const toggle = document.getElementById("sf-chat-toggle-btn");
        const messages = document.getElementById("sf-chat-messages");
        const form = document.getElementById("sf-chat-form");
        const input = document.getElementById("sf-chat-input");
        const options = document.getElementById("sf-chat-suggestions");

        function adicionar(texto, usuario) {
            const balao = document.createElement("div");
            balao.className = usuario
                ? "align-self-end p-2 rounded-3 text-white"
                : "align-self-start p-2 rounded-3 bg-white border";
            if (usuario) balao.style.backgroundColor = "var(--sf-primary)";
            balao.textContent = texto;
            messages.appendChild(balao);
            messages.scrollTop = messages.scrollHeight;
        }

        function enviar(texto) {
            texto = texto.trim();
            if (!texto) return;
            adicionar(texto, true);
            adicionar(responder(perfil, texto), false);
        }

        function abrir(aberto) {
            box.classList.toggle("d-none", !aberto);
            box.classList.toggle("d-flex", aberto);
            toggle.setAttribute("aria-expanded", String(aberto));
            if (aberto) input.focus();
            else toggle.focus();
        }

        const saudacao = perfil === "farmacia" ? "Olá, farmácia!"
            : perfil === "cliente" ? "Olá, cliente!" : "Olá!";
        adicionar(`${saudacao} Posso ajudar com o uso do site. Não envio mensagens a serviços externos.`, false);
        sugestoes[perfil].forEach(function (texto) {
            const botao = document.createElement("button");
            botao.type = "button";
            botao.className = "btn btn-sm btn-outline-secondary";
            botao.textContent = texto;
            botao.addEventListener("click", function () { enviar(texto); });
            options.appendChild(botao);
        });
        toggle.addEventListener("click", function () { abrir(box.classList.contains("d-none")); });
        document.getElementById("sf-chat-close-btn").addEventListener("click", function () { abrir(false); });
        box.addEventListener("keydown", function (event) {
            if (event.key === "Escape") {
                event.preventDefault();
                abrir(false);
            }
        });
        form.addEventListener("submit", function (event) {
            event.preventDefault();
            enviar(input.value);
            input.value = "";
            input.focus();
        });
    });
})();
