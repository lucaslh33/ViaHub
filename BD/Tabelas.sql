CREATE DATABASE viahub_db
GO

USE viahub_db
GO

select * from tblorganizador
select * from tblviagem

CREATE TABLE tblorganizador(
id_organizador INT PRIMARY KEY IDENTITY(1,1),
nome VARCHAR (100) NOT NULL,
email VARCHAR (100) NOT NULL UNIQUE,
senha VARCHAR (255) NOT NULL
)

CREATE TABLE tblviagem(
id_viagem INT PRIMARY KEY IDENTITY(1,1),
destino VARCHAR (100) NOT NULL,
data_viagem DATETIME2 NOT NULL,
qtde_poltrona INT NOT NULL CHECK (qtde_poltrona > 0),
id_organizador INT NOT NULL,
FOREIGN KEY (id_organizador) REFERENCES tblorganizador(id_organizador)
)

CREATE TABLE tblpViagem(
id_pViagem INT PRIMARY KEY IDENTITY(1,1),
local VARCHAR(100) NOT NULL,
tipo VARCHAR(10) NOT NULL CHECK (tipo IN ('embarque', 'parada')),
data_hora_prevista DATETIME2 NOT NULL,
id_viagem INT NOT NULL,
FOREIGN KEY (id_viagem) REFERENCES tblviagem(id_viagem)
)

CREATE TABLE tblpassageiro(
id_passageiro INT PRIMARY KEY IDENTITY(1,1),
nome_passageiro VARCHAR (100) NOT NULL,
email_passageiro VARCHAR (100) NULL,
contato_passageiro VARCHAR (20) NOT NULL
)

CREATE TABLE tblreserva(
id_reserva INT PRIMARY KEY IDENTITY(1,1),
id_passageiro INT NOT NULL,
id_viagem INT NOT NULL,
numero_poltrona INT NOT NULL CHECK (numero_poltrona > 0),
data_reserva DATETIME2 NOT NULL DEFAULT SYSDATETIME(),
status_reserva VARCHAR(10) NOT NULL DEFAULT 'ativa'
	CHECK (status_reserva IN ('ativa', 'cancelada')),

FOREIGN KEY (id_passageiro) REFERENCES tblpassageiro(id_passageiro),
FOREIGN KEY (id_viagem) REFERENCES tblviagem(id_viagem)
)

CREATE UNIQUE INDEX uq_reserva_poltrona_ativa
ON tblreserva(id_viagem, numero_poltrona)
WHERE status_reserva = 'ativa';

ALTER TABLE dbo.tblviagem
ADD status_viagem VARCHAR(10) NOT NULL
	CONSTRAINT Df_tblviagem_status DEFAULT ('agendada')
	CONSTRAINT Ck_tblviagem_status
		CHECK (status_viagem IN ('agendada', 'cancelada', 'realizada'));
GO

SELECT id_viagem, destino, id_organizador, status_viagem
FROM dbo.tblviagem;


ALTER TABLE dbo.tblviagem
ADD preco_por_pessoa DECIMAL(10, 2) NULL
    CONSTRAINT CK_tblviagem_preco CHECK (preco_por_pessoa >= 0);

ALTER TABLE dbo.tblviagem
ADD data_termino DATETIME2 NULL;
GO

ALTER TABLE dbo.tblviagem
ADD CONSTRAINT CK_tblviagem_termino
CHECK (data_termino IS NULL OR data_termino > data_viagem);
GO

ALTER TABLE dbo.tblpViagem
ALTER COLUMN data_hora_prevista DATETIME2 NULL;

ALTER TABLE dbo.tblpviagem
ADD ordem INT NOT NULL
	CONSTRAINT DF_tblpViagem_ordem DEFAULT (0);

ALTER TABLE dbo.tblreserva
ADD pagamento_confirmado_em DATETIME2 NULL;

ALTER TABLE dbo.tblreserva
ADD valor_reserva DECIMAL(10, 2) NULL
    CONSTRAINT CK_tblreserva_valor CHECK (valor_reserva >= 0);

USE viahub_db;

SELECT COL_LENGTH('dbo.tblreserva', 'valor_reserva') AS coluna;