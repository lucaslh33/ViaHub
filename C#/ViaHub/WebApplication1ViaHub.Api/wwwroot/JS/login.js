const formulario = document.querySelector("#form-login");

formulario.addEventListener("submit", async function (event){
    event.preventDefault();
    const email = document.querySelector("#email_login").value.trim();
    const senha = document.querySelector("#senha_login").value;

    const dados = {email, senha};
    const resposta = await fetch("/api/organizadores/login", {
    method: "POST",
    headers: { "Content-Type": "application/json"},
    body: JSON.stringify(dados)
    });

    console.log(resposta.status)
});