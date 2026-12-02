const formulario = document.querySelector("#form-cadastro");

formulario.addEventListener("submit", async function (event) {
    event.preventDefault();

    const nome = document.getElementById("nome_usuario").value.trim();
    const email = document.getElementById("email_usuario").value.trim();
    const senha = document.getElementById("senha_usuario").value;
    const confirmacaoSenha = document.getElementById("confirmacao_senha").value;
    
    const erroCadastro = document.querySelector("#erro-cadastro");
    erroCadastro.hidden = true;
    if(senha !== confirmacaoSenha){
        erroCadastro.textContent = "As senhas não coincidem!"
        erroCadastro.hidden = false;
        return;
    }
    const dados = { nome, email, senha };

    try{
        const resposta = await fetch("/api/organizadores",{
            method: "POST",
            headers: { "Content-Type": "application/json"},
            body: JSON.stringify(dados)
        });
        
        if(resposta.ok){
            window.location.href = "login.html";
            return
        }
        else if (resposta.status === 409){
            erroCadastro.textContent = "Este e-mail já está cadastrado.";
        }
        else if (resposta.status === 400){
            const validacao = await resposta.json();
            erroCadastro.textContent = validacao.errors?.Senha?.[0]?? "Confira os dados do cadastro.";
        }
        else{
            erroCadastro.textContent = "Não foi possível concluir o cadastro"
        }
        erroCadastro.hidden = false;

    } catch{
        erroCadastro.textContent = "Não foi possível conectar à API. Tente novamente.";
        erroCadastro.hidden = false;
    }
});