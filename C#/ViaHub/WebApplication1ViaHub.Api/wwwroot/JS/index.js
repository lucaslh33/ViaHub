const botaoAbrir = document.getElementById("abrir_modal");
const modalViagem = document.getElementById("modal_viagem");
const listaViagens = document.getElementById("lista_viagens");
const formViagem = document.getElementById("form_viagem");
const tituloModalViagem = document.getElementById("titulo_viagem");
const botaoSalvarViagem = document.getElementById("salvar_viagem");
const botaoEditarViagem = document.getElementById("editar_viagem");
formViagem.addEventListener("submit", cadastrarViagem);
const embarqueDetalhes = document.getElementById("embarque_detalhes");
const paradasDetalhes = document.getElementById("paradas_detalhes");
const painelDetalhes = document.getElementById("painel_detalhes");
const painelLista = document.getElementById("painel_lista");
const botaoVoltar = document.getElementById("voltar_viagens");
const botaoCancelarViagem = document.getElementById("cancelar_viagem");
let viagemAberta = null;
const tituloDetalhes = document.getElementById("titulo_detalhes");
const dataDetalhes = document.getElementById("data_detalhes");
const saidaDetalhes = document.getElementById("saida_detalhes");
const terminoDetalhes = document.getElementById("termino_detalhes");
const precoDetalhes = document.getElementById("preco_detalhes");
const barraOcupacaoDetalhes = document.getElementById("barra_ocupacao");
const buscaPassageiro = document.getElementById("buscar_passageiro");
const filtrosPassageiros = document.getElementById("filtros_passageiros");
const listaPassageiros = document.getElementById("lista_passageiros");
const passageirosVazio = document.getElementById("passageiros_vazio");
const botaoAdicionarParada = document.getElementById("adicionar_parada");
const paradasExtras = document.getElementById("paradas_extras");
const mapaPoltronas = document.getElementById("mapa_poltronas");
const modalReserva = document.getElementById("modal_reserva");
const tituloReserva = document.getElementById("titulo_reserva");
const formReserva = document.getElementById("form_reserva");

let poltronaSelecionada = null;
let reservaEmTroca = null;
let trocaEmAndamento = false;
let viagemEmEdicao = null;

let viagens = [];

botaoAbrir.addEventListener("click", () => abrirFormularioViagem());
botaoEditarViagem.addEventListener("click", () => abrirFormularioViagem(viagemAberta));
document.getElementById("fechar_modal_viagem").addEventListener("click", () => {
  modalViagem.close();
});
function adicionarContadorCaracteres(input) {
    input.maxLength = 100;

    const contador = document.createElement("small");
    input.after(contador);

    function atualizar() {
        contador.textContent = `${input.value.length}/${input.maxLength}`;
    }

    input.addEventListener("input", atualizar);
    atualizar();

        return atualizar;
}

const atualizarContadorembarque = adicionarContadorCaracteres(
    document.getElementById("embarque")
);
const atualizarContadorParada = adicionarContadorCaracteres(
    document.getElementById("parada")
);


function abrirFormularioViagem(viagem = null) {
  viagemEmEdicao = viagem;
  formViagem.reset();
  paradasExtras.replaceChildren();
  tituloModalViagem.textContent = viagem ? "Editar viagem" : "Nova viagem";
  botaoSalvarViagem.textContent = viagem ? "Salvar alterações" : "Continuar";

  if (viagem) {
    const campos = formViagem.elements;
    campos.destino.value = viagem.destino;
    campos.embarque.value = viagem.embarque;
    campos.data_viagem.value = viagem.saida;
    campos.termino_viagem.value = viagem.termino ?? "";
    campos.qtde_poltrona.value = viagem.vagas;
    campos.preco_viagem.value = viagem.preco ?? "";
    const [primeiraParada = "", ...outrasParadas] = viagem.paradas ?? [];
    document.getElementById("parada").value = primeiraParada;
    outrasParadas.forEach(adicionarCampoParada);
    }
    atualizarContadorembarque();
    atualizarContadorParada();

  modalViagem.showModal();
}

function adicionarCampoParada(valor = "") {
  const campo = document.createElement("label");
  campo.className = "campo";
  campo.textContent = `Parada ${paradasExtras.children.length + 2}`;

  const input = document.createElement("input");
  input.type = "text";
  input.name = "parada";
  input.value = valor;

  campo.append(input);
  adicionarContadorCaracteres(input);
  paradasExtras.append(campo);
  return input;
}

botaoAdicionarParada.addEventListener("click", () => {
  adicionarCampoParada().focus();
});

async function cadastrarViagem(evento) {
  evento.preventDefault();

  const campoPreco = document.getElementById("preco_viagem");

  const viagem = {
    destino: document.getElementById("destino").value,
    embarque: document.getElementById("embarque").value,
    paradas: new FormData(formViagem)
      .getAll("parada")
      .map((parada) => parada.trim())
      .filter(Boolean),
    saida: document.getElementById("data_viagem").value,
    termino: document.getElementById("termino_viagem").value,
    vagas: Number(document.getElementById("qtde_poltrona").value),
    preco: campoPreco.value === "" ? null : campoPreco.valueAsNumber,
    status: "agendada",
  };

  const erroDatas = regrasViagem.validarDatas(viagem);
  if (erroDatas) {
    alert(erroDatas);
    return;
  }

  if (viagemEmEdicao) {
    if (!viagens.includes(viagemEmEdicao)) {
      alert("Essa viagem já foi encerrada.");
      modalViagem.close();
      voltarParaViagens();
      return;
    }

    if (!regrasViagem.comportaReservas(viagemEmEdicao, viagem.vagas)) {
      alert("A quantidade de poltronas precisa incluir todas as poltronas reservadas.");
      return;
      }


      const idViagem = viagemEmEdicao.idViagem;

      if (!idViagem) {
          alert("regarregue o painel para carregar o ID da viagem");
          return;
      }

      botaoSalvarViagem.disabled = true;

      try {
          const resposta = await fetch(`/api/viagens/${idViagem}`, {
              method: "PUT",
              headers: { "Content-Type": "application/json" },
              body: JSON.stringify({
                  destino: viagem.destino.trim(),
                  dataViagem: viagem.saida,
                  dataTermino: viagem.termino,
                  embarque: viagem.embarque.trim(),
                  paradas: viagem.paradas,
                  quantidadePoltrona: viagem.vagas,
                  precoPorPessoa: viagem.preco,
              }),
          });

          if (resposta.status !== 204) {
              alert("Não foi possível salvar as alterações.");
              return;
          }
      } catch (erro) {
          console.error(erro);
          alert("Não foi possível conectar à API.");
          return;
      } finally {
          botaoSalvarViagem.disabled = false;
      }

    Object.assign(viagemEmEdicao, viagem);
    mostrarPainelDaViagem();
  } else {
      botaoSalvarViagem.disabled = true;

      try {
          const resposta = await fetch("/api/viagens", {
              method: "POST",
              headers: { "Content-Type": "application/json" },
              body: JSON.stringify({
                  destino: viagem.destino.trim(),
                  dataViagem: viagem.saida,
                  dataTermino: viagem.termino,
                  embarque: viagem.embarque.trim(),
                  paradas: viagem.paradas,
                  quantidadePoltrona: viagem.vagas,
                  precoPorPessoa: viagem.preco,
              })
          });
          if (resposta.status !== 201) {
              alert(resposta.status === 401 ? "Entre novamente para cadastrar a viagem." : "Não foi possível cadastrar a viagem.");
              return;
          }

          const { idViagem } = await resposta.json();
          viagem.idViagem = idViagem;

          viagens.push(viagem);
      } catch {
          alert("Não foi possível conectar à API.");
          return;
      } finally {
          botaoSalvarViagem.disabled = false;
      }

  }


  mostrarViagens();
  modalViagem.close();
}
async function carregarViagensDoBanco() {
    try {
        const resposta = await fetch("/api/viagens", { cache: "no-store" });

        if (!resposta.ok) {
            throw new Error(`HTTP ${resposta.status}`);
        }

        const viagensDoBanco = await resposta.json();

        viagens = viagensDoBanco.map((viagem) => ({
            idViagem: viagem.idViagem,
            destino: viagem.destino,
            embarque: viagem.embarque ?? "",
            paradas: viagem.paradas ?? [],
            saida: viagem.dataViagem,
            termino: viagem.dataTermino,
            vagas: viagem.quantidadePoltrona,
            preco: viagem.precoPorPessoa,
            status: "agendada",
            quantidadeReservasAtivas: viagem.quantidadeReservasAtivas,
        }));
        viagens = regrasViagem.viagensNaoEncerradas(viagens);
        mostrarViagens();
    } catch (erro){
        console.error(erro);
        listaViagens.textContent = "Não foi possível carregar as viagens.";
    }
}



function mostrarViagens() {
  const disponiveis = viagens
    .filter((viagem) => viagem.status === "agendada" && viagem.vagas > 0)
    .sort((a, b) => {
      const diferenca = Date.parse(a.saida) - Date.parse(b.saida);

      return diferenca || a.destino.localeCompare(b.destino, "pt-BR");
    });

  listaViagens.replaceChildren();

  if (disponiveis.length === 0) {
    listaViagens.textContent = "Nenhuma viagem disponível no momento.";
    return;
  }

  const agora = Date.now();
  const temSaidaFutura = (viagem) => Date.parse(viagem.saida) > agora;

  const futuras = disponiveis.filter(temSaidaFutura);
  const outras = disponiveis.filter((viagem) => !temSaidaFutura(viagem));

  const proximaViagem = futuras[0];
  const ordemDosCards = [...futuras, ...outras];

  for (const viagem of ordemDosCards) {
    const card = document.createElement("article");
    card.className = "card_viagem";

    const cabecalho = document.createElement("div");
    cabecalho.className = "card_cabecalho";

    const destino = document.createElement("h3");
    destino.textContent = viagem.destino;
    cabecalho.append(destino);

    if (Number.isFinite(viagem.preco)) {
      const preco = document.createElement("span");
      preco.className = "card_preco";
      preco.textContent = formatarPreco(viagem.preco);
      cabecalho.append(preco);
    }

    const { data, hora } = formatarDataSaida(viagem.saida);

    const dataCard = document.createElement("p");
    dataCard.textContent = data;

    const horaCard = document.createElement("p");
    horaCard.textContent = `Saída às ${hora}`;

      const reservadas = Array.isArray(viagem.reservas)
          ? regrasViagem.reservasAtivas(viagem).length
          : viagem.quantidadeReservasAtivas ?? 0;
    const vagasCard = document.createElement("div");
    vagasCard.className = "card_ocupacao";

    const textoOcupacao = document.createElement("span");
    textoOcupacao.textContent = `Poltronas reservadas: ${reservadas} de ${viagem.vagas}`;

    const barraOcupacao = document.createElement("meter");
    barraOcupacao.max = viagem.vagas;
    barraOcupacao.value = reservadas;
    barraOcupacao.setAttribute("aria-label", "Ocupação das poltronas");

    vagasCard.append(textoOcupacao, barraOcupacao);

    const detalhesViagem = document.createElement("button");
    detalhesViagem.type = "button";
    detalhesViagem.textContent = "Abrir painel";
    detalhesViagem.className = "card_acao";

      detalhesViagem.addEventListener("click", async () => {

          try {
              const resposta = await fetch(`/api/viagens/${viagem.idViagem}/reservas`, {
                  cache: "no-store",
              });
              if (!resposta.ok) {
                  throw new Error(`HTTP ${resposta.status}`);
              }
              viagem.reservas = await resposta.json();
          } catch (erro) {
              console.error(erro);
              alert("Não foi possível carregar as reservas da viagem");
              return;
          }

      viagemAberta = viagem;
      buscaPassageiro.value = "";
      selecionarFiltro("ativas");
      mostrarPainelDaViagem();
      painelLista.hidden = true;
      painelDetalhes.hidden = false;
      botaoVoltar.focus();
    });

    const rodape = document.createElement("div");
    rodape.className = "card_rodape";
    rodape.append(detalhesViagem);

    if (viagem === proximaViagem) {
      const selo = document.createElement("p");
      selo.className = "selo_saida";
      selo.textContent = "Próxima saída";
      rodape.append(selo);
    }

    const horario = document.createElement("div");
    horario.className = "card_horario";
    horario.append(dataCard, horaCard);
    card.append(cabecalho, horario, vagasCard, rodape);
    listaViagens.append(card);
  }
}

function voltarParaViagens() {
  mostrarViagens();
  painelDetalhes.hidden = true;
  painelLista.hidden = false;
  viagemAberta = null;
  reservaEmTroca = null;
}

botaoVoltar.addEventListener("click", voltarParaViagens);

botaoCancelarViagem.addEventListener("click", async () => {
    if (!viagemAberta || botaoCancelarViagem.disabled) return;

    const { idViagem, destino, saida } = viagemAberta;

    if (!idViagem) {
        alert("Recarregue o painel para carregar o ID da viagem.");
        return;
    }

    const { data, hora } = formatarDataSaida(saida);
    if (!confirm(`Cancelar a viagem para ${destino} de ${data} às ${hora}?`)) return;

    botaoCancelarViagem.disabled = true;

    try {
        const resposta = await fetch(`/api/viagens/${idViagem}/cancelar`, {
            method: "PATCH",
        });

        if (resposta.status !== 204) {
            alert("Não foi possível cancelar a viagem.");
            return;
        }

        viagens = viagens.filter((viagem) => viagem.idViagem !== idViagem);
        voltarParaViagens();
    } catch (erro) {
        console.error(erro);
        alert("Não foi possível conectar à API.");
    } finally {
        botaoCancelarViagem.disabled = false;
    }
});

function formatarDataSaida(valor) {
  const saida = new Date(valor);

  return {
    data: saida.toLocaleDateString("pt-BR", { dateStyle: "long" }),
    hora: saida.toLocaleTimeString("pt-BR", { timeStyle: "short" }),
  };
}

function formatarPreco(valor) {
  return valor.toLocaleString("pt-BR", { style: "currency", currency: "BRL" });
}

function formatarNumeroPoltrona(numero) {
  return String(numero).padStart(2, "0");
}

function mostrarPainelDaViagem() {
  const { destino, saida, termino, embarque, paradas = [], preco, vagas } = viagemAberta;
  const { data, hora } = formatarDataSaida(saida);

  tituloDetalhes.textContent = destino;
  dataDetalhes.textContent = data;
  saidaDetalhes.textContent = `Saída às ${hora}`;
    terminoDetalhes.hidden = !termino;
    if (termino) {
        const { data, hora } = formatarDataSaida(termino);
        terminoDetalhes.textContent = `Término: ${data} às ${hora}`;
    }
  precoDetalhes.hidden = !Number.isFinite(preco);
  if (!precoDetalhes.hidden) precoDetalhes.textContent = `${formatarPreco(preco)} por passageiro`;
    embarqueDetalhes.textContent = `Embarque: ${embarque || "Não informado"}`;
  paradasDetalhes.textContent = paradas.length ? `Paradas: ${paradas.join(" \u2192 ")}` : "Paradas: Nenhuma cadastrada";

  const { ativas, disponiveis, pendentes, confirmadas, percentual } = regrasViagem.ocupacao(viagemAberta);

  document.getElementById("total_reservas").textContent = ativas.length;
  document.getElementById("total_disponiveis").textContent = disponiveis;
  document.getElementById("total_pendentes").textContent = pendentes;
  document.getElementById("total_confirmados").textContent = confirmadas;
  document.getElementById("total_lugares").textContent = vagas === 1 ? "1 lugar" : `${vagas} lugares`;
  document.getElementById("total_passageiros").textContent = ativas.length === 1 ? "1 ativo" : `${ativas.length} ativos`;
  document.getElementById("ocupacao_detalhes").textContent = `${ativas.length} de ${vagas} ${vagas === 1 ? "vaga ocupada" : "vagas ocupadas"}`;
  document.getElementById("percentual_ocupacao").textContent = `${percentual}% do ônibus`;
  barraOcupacaoDetalhes.max = vagas;
  barraOcupacaoDetalhes.value = ativas.length;

  mostrarPoltronas(vagas, ativas);
  mostrarPassageiros();
}

function selecionarFiltro(filtro) {
  for (const botao of filtrosPassageiros.querySelectorAll("button")) {
    botao.setAttribute("aria-pressed", String(botao.dataset.filtro === filtro));
  }
}

filtrosPassageiros.addEventListener("click", (evento) => {
  const botao = evento.target.closest("button[data-filtro]");
  if (botao) {
    selecionarFiltro(botao.dataset.filtro);
    mostrarPassageiros();
  }
});

buscaPassageiro.addEventListener("input", mostrarPassageiros);

function normalizarBusca(texto) {
  return texto.normalize("NFD").replace(/\p{Diacritic}/gu, "").toLocaleLowerCase("pt-BR");
}

function mostrarPassageiros() {
  const busca = normalizarBusca(buscaPassageiro.value.trim());
  const filtro = filtrosPassageiros.querySelector('[aria-pressed="true"]').dataset.filtro;
  const reservas = viagemAberta.reservas ?? [];
  const filtradas = reservas.filter((reserva) => {
    if (filtro === "canceladas" ? !reserva.cancelada : reserva.cancelada) return false;
    if (filtro === "pendentes" && reserva.pagamentoConfirmadoEm) return false;
    if (filtro === "confirmados" && !reserva.pagamentoConfirmadoEm) return false;

    return normalizarBusca(reserva.nome).includes(busca) ||
      formatarNumeroPoltrona(reserva.poltrona).includes(busca);
  }).sort((a, b) => a.poltrona - b.poltrona);

  listaPassageiros.replaceChildren();
  passageirosVazio.hidden = filtradas.length > 0;
  passageirosVazio.textContent = reservas.length === 0 && !busca && filtro === "ativas"
    ? "Selecione uma poltrona livre no mapa para cadastrar o primeiro passageiro."
    : "Nenhuma reserva encontrada.";

  for (const reserva of filtradas) {
    const item = document.createElement("li");
    item.className = "passageiro";

    const numero = document.createElement("span");
    numero.className = "numero_passageiro";
    numero.textContent = formatarNumeroPoltrona(reserva.poltrona);
    numero.setAttribute("aria-label", `Poltrona ${reserva.poltrona}`);

    const dados = document.createElement("div");
    dados.className = "dados_passageiro";
    const nome = document.createElement("strong");
    nome.textContent = reserva.nome;
    const telefone = document.createElement("span");
    telefone.textContent = reserva.telefone;
      dados.append(nome, telefone);
      if (Number.isFinite(reserva.valorReserva)) {
          const valor = document.createElement("span");
          valor.textContent = `Valor da reserva: ${formatarPreco(reserva.valorReserva)}`;
          dados.append(valor);
      }

    const acoes = document.createElement("div");
    acoes.className = "acoes_passageiro";
    const situacao = document.createElement("span");
    situacao.className = "selo_detalhes";
    if (reserva.cancelada) {
      situacao.textContent = "Cancelada";
    } else if (reserva.pagamentoConfirmadoEm) {
      situacao.classList.add("pagamento_confirmado");
      situacao.textContent = "Confirmado";
    } else {
      situacao.classList.add("pagamento_pendente");
      situacao.textContent = "Pendente";
        acoes.append(criarAcaoReserva("Confirmar pagamento", async (evento) => {
            const viagem = viagemAberta;
            const botao = evento.currentTarget;
            botao.disabled = true;

            try {
                const resposta = await fetch(
                    `/api/viagens/${viagem.idViagem}/reservas/${reserva.idReserva}/confirmar-pagamento`,
                    { method: "PATCH" }
                );

                if (!resposta.ok) {
                    alert(`Não foi possível confirmar o pagamento. Código ${resposta.status}.`)
                    return;
                }

                const { pagamentoConfirmadoEm } = await resposta.json();
                reserva.pagamentoConfirmadoEm = pagamentoConfirmadoEm;

                if (viagemAberta === viagem) {
                    mostrarPainelDaViagem();
                }
            } catch (erro) {
                console.error(erro);
                alert("Não foi possível conectar à API.");
            } finally {
                botao.disabled = false;
            }
        }));
    }
    acoes.prepend(situacao);

      if (!reserva.cancelada) {
          const textoTroca = reservaEmTroca === reserva
              ? "Cancelar troca"
              : "Trocar poltrona";

          acoes.append(criarAcaoReserva(textoTroca, () => {
              if (trocaEmAndamento) return;

              reservaEmTroca = reservaEmTroca === reserva ? null : reserva;
              mostrarPassageiros();

              if (reservaEmTroca) {
                  alert("Selecione uma poltrona livre no mapa.")
              }
          }));

        const cancelar = criarAcaoReserva("x", async (evento) => {
            const viagem = viagemAberta;

            if (!confirm(`Cancelar a reserva de ${reserva.nome} na poltrona ${reserva.poltrona}?`)) {
                return;
            }

            const botao = evento.currentTarget;
            botao.disabled = true;

            try {
                const resposta = await fetch(
                    `/api/viagens/${viagem.idViagem}/reservas/${reserva.idReserva}/cancelar`,
                    { method: "PATCH" }
                );

                if (resposta.status !== 204) {
                    alert(`Não foi possível cancelar a reserva. Código ${resposta.status}.`);
                    return;
                }

                if (viagemAberta === viagem) {
                    atualizarReserva(reserva, regrasViagem.cancelarReserva);
                }
            } catch (erro) {
                console.error(erro);
                alert("Não foi possível conectar à API.");
            } finally {
                botao.disabled = false;
            }
        }); 


      cancelar.setAttribute("aria-label", `Cancelar reserva de ${reserva.nome}`);
      acoes.append(cancelar);
    }

    item.append(numero, dados, acoes);
    listaPassageiros.append(item);
  }
}

function criarAcaoReserva(texto, acao) {
  const botao = document.createElement("button");
  botao.type = "button";
  botao.textContent = texto;
  botao.addEventListener("click", acao);
  return botao;
}

function atualizarReserva(reserva, acao) {
  if (!viagens.includes(viagemAberta)) {
    voltarParaViagens();
    return;
  }

  if (!acao(reserva)) return;


  mostrarPainelDaViagem();
  buscaPassageiro.focus();
}

function mostrarPoltronas(quantidade, reservas) {
  mapaPoltronas.replaceChildren();

  const ocupadas = new Set(reservas.map((reserva) => reserva.poltrona));
  const colunas = [1, 2, 4, 5];
  let fundo = null;

  for (let numero = 1; numero <= quantidade; numero++) {
    const poltrona = document.createElement("li");
    const botao = document.createElement("button");
    const ocupada = ocupadas.has(numero);

    botao.type = "button";
    botao.className = "poltrona";
    botao.textContent = formatarNumeroPoltrona(numero);
    botao.disabled = ocupada;
    botao.setAttribute(
      "aria-label",
      `Poltrona ${numero}, ${ocupada ? "ocupada" : "livre"}`,
    );

    botao.addEventListener("click", async () => {
        if (trocaEmAndamento) return;

        if (reservaEmTroca) {
            await trocarPoltrona(viagemAberta, reservaEmTroca, numero);
            return
        }
      poltronaSelecionada = numero;
      tituloReserva.textContent = `Reservar poltrona ${numero}`;
        formReserva.reset();
        formReserva.elements.valorReserva.value = viagemAberta.preco ?? "";
      modalReserva.showModal();
    });

    poltrona.append(botao);

    if (quantidade === 45 && numero === 41) {
      const fileira = document.createElement("li");
      fileira.className = "fileira_fundo";

      fundo = document.createElement("ol");
      fundo.className = "poltronas_fundo";
      fundo.start = 41;

      fileira.append(fundo);
      mapaPoltronas.append(fileira);
    }

    if (fundo) {
      fundo.append(poltrona);
    } else {
      poltrona.style.gridColumn = colunas[(numero - 1) % 4];
      mapaPoltronas.append(poltrona);
    }
  }
}

async function trocarPoltrona(viagem, reserva, numeroPoltrona) {
    trocaEmAndamento = true;

    try {
        const resposta = await fetch(
            `/api/viagens/${viagem.idViagem}/reservas/${reserva.idReserva}/poltrona`,
            {
                method: "PATCH",
                headers: { "Content-Type": "application/json" },
                body: JSON.stringify({ numeroPoltrona }),
            }
        );

        if (resposta.status === 409) {
            alert("Essa poltrona já está reservada. Escolha outra.");
            return;
        }

        if (resposta.status !== 204) {
            alert(`Não foi possível trocar a poltrona. Código ${resposta.status}.`);
            return;
        }

        reserva.poltrona = numeroPoltrona;

        if (viagemAberta === viagem) {
            reservaEmTroca = null;
            mostrarPainelDaViagem();
        }
    } catch (erro) {
        console.error(erro);
        alert("Não foi possível conectar à API.");
    } finally {
        trocaEmAndamento = false;
    }
}

formReserva.addEventListener("submit", async (evento) => {
    evento.preventDefault();

    const viagem = viagemAberta;
    const poltrona = poltronaSelecionada;

    if (!viagens.includes(viagem) || poltrona === null || !viagem?.idViagem) {
        alert("Abra uma viagem salva e selecione uma poltrona.");
        return;
    }

    const dados = new FormData(formReserva);
    const nome = String(dados.get("nome") ?? "").trim();
    const telefone = String(dados.get("telefone") ?? "").trim();
    const campoValor = formReserva.elements.valorReserva;
    const valorReserva = campoValor.value === "" ? null : campoValor.valueAsNumber;

    if (!nome || !telefone) {
        alert("Preencha o nome e o telefone do passageiro.");
        return;
    }

    const botao = evento.submitter;
    if (botao) botao.disabled = true;

    try {
        const resposta = await fetch(`/api/viagens/${viagem.idViagem}/reservas`, {
            method: "POST",
            headers: { "Content-Type": "application/json" },
            body: JSON.stringify({ nome, telefone, numeroPoltrona: poltrona, valorReserva }),
        });

        if (resposta.status === 409) {
            alert("Essa poltrona já está reservada.");
            return;
        }

        if (resposta.status !== 201) {
            alert(`Não foi possível salvar a reserva. Código: ${resposta.status}.`);
            return;
        }

        const { idReserva, valorReserva: valorSalvo } = await resposta.json();
        viagem.reservas ??= [];
        viagem.reservas.push({ idReserva, poltrona, nome, telefone, valorReserva: valorSalvo });

        modalReserva.close();
        poltronaSelecionada = null;
        mostrarPainelDaViagem();
    } catch (erro) {
        console.error(erro);
        alert("Não foi possível confirmar a reserva.");
    } finally {
        if (botao) botao.disabled = false;
    }
});

function removerViagensEncerradas() {
  const restantes = regrasViagem.viagensNaoEncerradas(viagens);

  if (restantes.length === viagens.length) return false;

  viagens = restantes;

  return true;
}

removerViagensEncerradas();
mostrarViagens();

setInterval(() => {
  if (removerViagensEncerradas()) mostrarViagens();
}, 3_000);
