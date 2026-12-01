const formulario = document.querySelector("#form-login");

formulario.addEventListener("submit", async function (event){
    event.preventDefault();
    const email = document.querySelector("#email_login").value.trim();
    const senha = document.querySelector("#senha_login").value;

    const dados = {email, senha};
    const erroLogin = document.querySelector("#erro-login");
    erroLogin.hidden = true;
    try{
        const resposta = await fetch("/api/organizadores/login", {
        method: "POST",
        headers: { "Content-Type": "application/json"},
        body: JSON.stringify(dados)
        });

        if (resposta.ok) {
            window.location.href = "index.html";
            return;
        }
        
        if (resposta.status === 401) {
            erroLogin.textContent = "E-mail ou senha inválida";
        } else{
            erroLogin.textContent = "Não foi possível entrar. Tente novamente.";
        }
        erroLogin.hidden = false;
    } catch{
        erroLogin.textContent = "Não foi possível conectar à API. Tente novamente.";
        erroLogin.hidden = false;
    }
});