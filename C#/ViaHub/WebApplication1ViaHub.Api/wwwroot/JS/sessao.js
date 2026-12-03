const statusSessao = document.getElementById("status-sessao");

async function verificarSessao() {
    try {
        const resposta = await fetch("/api/organizadores/me");

        if (resposta.status === 401) {
            window.location.replace("login.html");
            return;
        }

        if (!resposta.ok) {
            throw new Error("Falha ao verificar a sessão.");
        }
        await carregarViagensDoBanco();
        statusSessao.hidden = true;
        document.getElementById("painel-viahub").hidden = false;
    } catch {
        statusSessao.textContent = "Não foi possível verificar a sessão. Recarregue a página.";
    }
}

verificarSessao();

const botaoSair = document.getElementById("sair");

botaoSair.addEventListener("click", async function () {
    statusSessao.hidden = true;

    try {
        const resposta = await fetch("/api/organizadores/logout", {
            method: "POST"
        });

        if (resposta.ok || resposta.status === 401) {
            window.location.replace("login.html");
            return;
        }

        throw new Error("Falha ao encerrar a sessão.");
    } catch {
        statusSessao.textContent = "Não foi possível sair. Tente novamente.";
        statusSessao.hidden = false;
    }
});
