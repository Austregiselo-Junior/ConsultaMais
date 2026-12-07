 -- Projeto: Consulta Mais
 -- Discentes: Austregíselo Junior
 
  -- Conjunto de caracteres da sessao: sem isto, o MySQL do Docker (docker-entrypoint-initdb.d) le o arquivo
  -- como latin1 e os textos acentuados das procedures (mensagens de erro) ficam corrompidos.
SET NAMES utf8mb4;

  -- Criando banco de dados e tabelas
drop database IF EXISTS ConsultaMais;
CREATE DATABASE IF NOT EXISTS ConsultaMais CHARACTER SET utf8mb4 COLLATE utf8mb4_0900_ai_ci;
USE ConsultaMais;

-- Codigos de erro dos SIGNALs (MYSQL_ERRNO), convertidos em status HTTP pela API (MySqlExceptionHandler):
--   50400 = requisicao invalida (400), 50404 = registro nao encontrado (404), 50409 = conflito (409): horario ocupado ou CPF de paciente de outro profissional

drop table if exists `sessaoDeveloper`;
drop table if exists `developer`;
drop table if exists `convite`;
drop table if exists `sessao`;
drop table if exists `consulta`;
drop table if exists `paciente`;
drop table if exists `usuario`;
drop table if exists `logger`;

    create table `usuario` (
  `idUsuario` int primary key auto_increment,
  `cpf` varchar(11) not null unique,
  `senha` varchar(255) not null,
  `nome`varchar(100) not null,
  `telefone` varchar(20) not null,
  `email` varchar(100) not null unique,
  `dataCadastro` DATETIME DEFAULT (CURRENT_TIMESTAMP),
  `codigoRecuperacao` varchar(64) null,
  `codigoExpiraEm` DATETIME null,
  `codigoTentativas` int not null default 0);

	CREATE TABLE `paciente` (
  `idPaciente` int primary key auto_increment,
  `nome`varchar(100) not null,
  `telefone` varchar(20) not null,
  -- CPF unico no sistema inteiro (independe do profissional) e imutavel (trigger trg_before_update_paciente_cpf)
  `cpf` varchar(11) not null,
  `dataCadastro` DATETIME DEFAULT (CURRENT_TIMESTAMP),
  `cep`varchar(100),
  -- Endereco: logradouro e bairro vem do ViaCEP (pela API); o numero e digitado pelo usuario
  `logradouro` varchar(150) null,
  `numero` varchar(10) null,
  `bairro` varchar(100) null,
  `statusPagamento` varchar(20) not null default 'Adimplente',
  `fk_idUsuario` INT NOT NULL,
	constraint `fk_paciente_usuario` FOREIGN KEY (`fk_idUsuario`) REFERENCES usuario(`idUsuario`),
    constraint `chk_paciente_statusPagamento` check (`statusPagamento` in ('Adimplente', 'Inadimplente')),
    -- O CPF e unico no sistema: o paciente pertence apenas ao profissional que o cadastrou
    constraint `uq_paciente_cpf` unique (`cpf`));
      
    create table `consulta` (
  `idConsulta` int primary key auto_increment,
  `dataConsulta` DATETIME NOT NULL,
  `duracaoMinutos` int not null default 50,
  `categoria` bool default 0,
  `valorConsulta` DECIMAL(10,2) not null,
  `valorDesconto` DECIMAL(10,2) not null,
  `valorFinalConsulta` DECIMAL(10,2),
  `custoConsulta` DECIMAL(10,2) not null,
  `diaVencimento` TINYINT UNSIGNED NOT NULL,
  -- Lembrete de WhatsApp enviado no dia anterior (volta a 0 quando a consulta e remarcada)
  `lembreteEnviado` BOOLEAN NOT NULL DEFAULT FALSE,
  -- Confirmacao do paciente pelo link do lembrete (volta a 'confirmacaoPendente' quando a consulta e remarcada)
  `confirmacaoConsulta` varchar(20) NOT NULL DEFAULT 'confirmacaoPendente',
  -- Token do link de confirmacao, guardado so como SHA2 (o token em texto vai apenas na mensagem do WhatsApp)
  `tokenConfirmacaoHash` char(64) NULL,
  `fk_idUsuario` INT NOT NULL,
  `fk_idPaciente` INT NOT NULL,
	constraint `fk_consulta_usuario` FOREIGN KEY (`fk_idUsuario`) REFERENCES usuario(`idUsuario`),
	constraint `fk_consulta_paciente` FOREIGN KEY (`fk_idPaciente`) REFERENCES paciente(`idPaciente`),
	constraint `chk_consulta_categoria` check (`categoria` in ('0', '1')),
    constraint `chk_consulta_valorConsulta` check (`valorConsulta` >=0),
    constraint `chk_consulta_valorDesconto` check (`valorDesconto` between 0 and 100),
    constraint `chk_consulta_valorFinalConsulta` check (`valorFinalConsulta` >=0),
    constraint `chk_consulta_custoConsulta` check (`custoConsulta` >=0),
    constraint `chk_consulta_diaVencimento` check (`diaVencimento` between 1 and 30),
    constraint `chk_consulta_confirmacaoConsulta` check (`confirmacaoConsulta` in ('confirmacaoPendente', 'confirmado')),
    constraint `uq_consulta_tokenConfirmacaoHash` unique (`tokenConfirmacaoHash`));
    
	create table `logger`(
   `idlog` INT PRIMARY KEY AUTO_INCREMENT,
   `mensagem` VARCHAR(255),
   `data` DATETIME DEFAULT (CURRENT_TIMESTAMP));

    create table `sessao` (
  `idSessao` int primary key auto_increment,
  `jti` varchar(36) not null unique,
  `fk_idUsuario` INT NOT NULL,
  `dataCriacao` DATETIME DEFAULT (CURRENT_TIMESTAMP),
  `expiraEm` DATETIME NOT NULL,
  `revogada` BOOLEAN NOT NULL DEFAULT FALSE,
	constraint `fk_sessao_usuario` FOREIGN KEY (`fk_idUsuario`) REFERENCES usuario(`idUsuario`));

    -- Convites de cadastro: so cria conta quem recebeu o link por e-mail (o token e guardado como SHA2, nunca em texto)
    create table `convite` (
  `idConvite` int primary key auto_increment,
  `email` varchar(100) not null,
  `tokenHash` char(64) not null unique,
  `dataCriacao` DATETIME DEFAULT (CURRENT_TIMESTAMP),
  `expiraEm` DATETIME NOT NULL,
  `usadoEm` DATETIME NULL);

    -- Desenvolvedor: conta separada dos usuarios (profissionais), usada so para gerar convites pela API.
    -- Criada pelo terminal (dotnet run -- criar-developer); a senha e um hash da API, nunca texto puro.
    create table `developer` (
  `idDeveloper` int primary key auto_increment,
  `login` varchar(50) not null unique,
  `senha` varchar(255) not null,
  `dataCadastro` DATETIME DEFAULT (CURRENT_TIMESTAMP));

    -- Sessoes (tokens JWT) do desenvolvedor: mesma regra da tabela `sessao`, mas ligadas a `developer`
    create table `sessaoDeveloper` (
  `idSessao` int primary key auto_increment,
  `jti` varchar(36) not null unique,
  `fk_idDeveloper` INT NOT NULL,
  `dataCriacao` DATETIME DEFAULT (CURRENT_TIMESTAMP),
  `expiraEm` DATETIME NOT NULL,
  `revogada` BOOLEAN NOT NULL DEFAULT FALSE,
	constraint `fk_sessaoDeveloper_developer` FOREIGN KEY (`fk_idDeveloper`) REFERENCES developer(`idDeveloper`));

																					-- CRUD de Usuario --
-- Adicionar usuario -- 
drop procedure if exists InsertUser;
Delimiter %%
Create procedure InsertUser(in p_cpf varchar(11), in p_senha varchar(255), in p_nome varchar(100), in p_telefone varchar(20), in p_email varchar(100), out p_idUsuario int)
begin
	INSERT INTO usuario (cpf, senha, nome, telefone, email)
	-- p_senha ja chega com o hash gerado pela API
	VALUES (p_cpf, p_senha, p_nome, p_telefone, p_email);

	-- Devolve o id gerado para a API
	set p_idUsuario = LAST_INSERT_ID();
end %%
Delimiter ;
-- Call InsertUser(@cpf, @senha, @nome, @telefone, @email, @idUsuario);

-- Atualizar usuario -- 
drop procedure if exists UpdateUser;
Delimiter %%
Create procedure UpdateUser(in p_idUsuario int, in p_telefone varchar(20), in p_email varchar(100))
begin
	update usuario
		set telefone = p_telefone, email = p_email
		where idUsuario = p_idUsuario;
end %%
Delimiter ;
-- Call UpdateUser(@id, @telefone, @email);

-- Listar usuarios: removido (expunha CPF e e-mail de todos os usuarios) --
drop procedure if exists GetAllUsuario;

-- Listar usuarios por id--
drop procedure if exists GetUserById;
Delimiter %%
Create procedure GetUserById(in p_idUsuario int)
begin
	select idUsuario, cpf, nome, telefone, email
	from usuario
    where idUsuario = p_idUsuario;
end %%
Delimiter ;
-- Call GetUserById(@id);

-- Trigger: remove consultas e pacientes antes de excluir o usuario --
drop trigger if exists trg_before_delete_usuario;
Delimiter %%
Create trigger trg_before_delete_usuario
before delete on usuario
for each row
begin
	-- 1. Consultas: as do usuario e as dos pacientes dele
	delete from consulta
	where fk_idUsuario = old.idUsuario
	   or fk_idPaciente in (select idPaciente
	                        from paciente
	                        where fk_idUsuario = old.idUsuario);

	-- 2. Pacientes do usuario
	delete from paciente
	where fk_idUsuario = old.idUsuario;

	-- 3. Sessoes do usuario
	delete from sessao
	where fk_idUsuario = old.idUsuario;

	-- 4. Registro no log
	insert into logger (mensagem)
	values (concat('Usuario ', old.idUsuario, ' (', old.cpf, ') excluido com seus pacientes e consultas'));
end %%
Delimiter ;

-- Deletar usuario (com validacao) --
drop procedure if exists DeleteUser;
Delimiter %%
Create procedure DeleteUser(in p_idUsuario int)
begin
	declare v_existe int;

	select count(*) into v_existe
	from usuario
	where idUsuario = p_idUsuario;

	if v_existe = 0 then
		signal sqlstate '45000'
			set message_text = 'Usuário não encontrado', mysql_errno = 50404;
	end if;

	-- A trigger trg_before_delete_usuario remove consultas e pacientes
	delete from usuario
	where idUsuario = p_idUsuario;
end %%
Delimiter ;
-- Call DeleteUser(@id);




																					-- CRUD de Paciente --
-- Adicionar paciente -- 
drop procedure if exists InsertPatient;
Delimiter %%
Create procedure InsertPatient(in p_nome varchar(100), in p_telefone varchar(20), in p_cpf varchar(11), in p_cep varchar(100),
	in p_logradouro varchar(150), in p_numero varchar(10), in p_bairro varchar(100),
	in p_statusPagamento varchar(20), in p_fkidUsuario int, out p_idPaciente int)
begin
	INSERT INTO paciente (nome, telefone, cpf, cep, logradouro, numero, bairro, statusPagamento, fk_idUsuario)
	VALUES (p_nome, p_telefone, p_cpf, p_cep, p_logradouro, p_numero, p_bairro, p_statusPagamento, p_fkidUsuario);

	-- Devolve o id gerado para a API
	set p_idPaciente = LAST_INSERT_ID();
end %%
Delimiter ;
-- Call InsertPatient(@nome, @telefone, @cpf, @cep, @logradouro, @numero, @bairro, @statusPagamento, @id, @idPaciente);

-- Atualizar pacientes (somente do usuario logado) --
drop procedure if exists UpdatePatient;
Delimiter %%
Create procedure UpdatePatient(in p_idPaciente int, in p_idUsuario int, in p_nome varchar(100), in p_telefone varchar(20), in p_cep varchar(100),
	in p_logradouro varchar(150), in p_numero varchar(10), in p_bairro varchar(100), in p_statusPagamento varchar(20))
begin
	update paciente
		set nome = p_nome, telefone = p_telefone, cep = p_cep,
			logradouro = p_logradouro, numero = p_numero, bairro = p_bairro,
			statusPagamento = p_statusPagamento
		where idPaciente = p_idPaciente
		  and fk_idUsuario = p_idUsuario;
end %%
Delimiter ;
-- Call UpdatePatient(@id, @idUsuario, @nome, @telefone, @cep, @logradouro, @numero, @bairro, @p_statusPagamento);

-- Trigger: o CPF do paciente e imutavel (nenhum update pode altera-lo) --
drop trigger if exists trg_before_update_paciente_cpf;
Delimiter %%
Create trigger trg_before_update_paciente_cpf
before update on paciente
for each row
begin
	if new.cpf <> old.cpf then
		signal sqlstate '45000'
			set message_text = 'O CPF do paciente não pode ser alterado', mysql_errno = 50400;
	end if;
end %%
Delimiter ;

-- Trigger: remove consultas antes de excluir o paciente --
drop trigger if exists trg_before_delete_paciente;
Delimiter %%
Create trigger trg_before_delete_paciente
before delete on paciente
for each row
begin
	-- 1.Deletando as consultas do paciente relacionado
	delete from consulta
	where fk_idPaciente = old.idPaciente;

	-- 2. Registro no log
	insert into logger (mensagem)
	values (concat('Paciente ', old.idPaciente, ' (', old.cpf, ') excluido com sucesso!'));
end %%
Delimiter ;

-- Deletar Paciente (com validacao, somente do usuario logado) --
drop procedure if exists DeletePatient;
Delimiter %%
Create procedure DeletePatient(in p_idPaciente int, in p_idUsuario int)
begin
	declare v_existe int;

	-- Paciente de outro usuario e tratado como inexistente
	select count(*) into v_existe
	from paciente
	where idPaciente = p_idPaciente
	  and fk_idUsuario = p_idUsuario;

	if v_existe = 0 then
		signal sqlstate '45000'
			set message_text = 'Paciente não encontrado', mysql_errno = 50404;
	end if;

	-- A trigger trg_before_delete_paciente remove consultas do paciente
	delete from paciente
	where idPaciente= p_idPaciente;
end %%
Delimiter ;
-- Call DeletePatient(@id, @idUsuario);


																					-- CRUD de Consulta --
-- Adicionar consulta (agendamento) junto com o paciente --
-- Cria o paciente (InsertPatient) e a consulta numa unica transacao:
-- se qualquer etapa falhar (conflito de horario...), nada e gravado.
-- Se o CPF ja e paciente do usuario, reaproveita o paciente (UpdatePatient) em vez de criar outro:
-- assim o mesmo paciente pode ter varias consultas. O CPF e unico no sistema: se ja for paciente
-- de outro profissional, a consulta e recusada.
drop procedure if exists InsertConsultation;
Delimiter %%
Create procedure InsertConsultation(
	in p_nome varchar(100), in p_telefone varchar(20), in p_cpf varchar(11), in p_cep varchar(100),
	in p_logradouro varchar(150), in p_numero varchar(10), in p_bairro varchar(100), in p_statusPagamento varchar(20),
	in p_dataConsulta datetime, in p_duracaoMinutos int, in p_categoria bool, in p_valorConsulta DECIMAL(10,2), in p_valorDesconto DECIMAL(10,2),
	in p_custoConsulta DECIMAL(10,2), in p_diaVencimento TINYINT UNSIGNED, in p_fkidUsuario int,
	out p_idPaciente int, out p_idConsulta int)
begin
	declare v_conflito int;
	declare v_valorFinalConsulta DECIMAL(10,2);
	declare v_idUsuarioDono int;

	-- Qualquer erro: desfaz o paciente/consulta ja inseridos e repassa o erro original para a API
	declare exit handler for sqlexception
	begin
		rollback;
		resignal;
	end;

	start transaction;

	-- 1. Conflito de horario com outra consulta do mesmo usuario (antes de inserir qualquer coisa)
	select count(*) into v_conflito
	from consulta
	where fk_idUsuario = p_fkidUsuario
	  and p_dataConsulta < date_add(dataConsulta, interval duracaoMinutos minute)
	  and date_add(p_dataConsulta, interval p_duracaoMinutos minute) > dataConsulta;

	if v_conflito > 0 then
		signal sqlstate '45000'
			set message_text = 'Conflito de horário com outra consulta', mysql_errno = 50409;
	end if;

	-- 2. O CPF e unico no sistema. Se ja esta cadastrado para o usuario logado, reaproveita o paciente
	--    (atualizando nome, telefone, CEP, endereco e situacao com os dados enviados); se pertence a
	--    outro profissional, recusa; senao, cria um novo
	set p_idPaciente = null;
	select idPaciente, fk_idUsuario into p_idPaciente, v_idUsuarioDono
	from paciente
	where cpf = p_cpf;

	if p_idPaciente is not null and v_idUsuarioDono <> p_fkidUsuario then
		signal sqlstate '45000'
			set message_text = 'CPF já cadastrado para outro profissional', mysql_errno = 50409;
	end if;

	if p_idPaciente is null then
		call InsertPatient(p_nome, p_telefone, p_cpf, p_cep, p_logradouro, p_numero, p_bairro, p_statusPagamento, p_fkidUsuario, p_idPaciente);
	else
		call UpdatePatient(p_idPaciente, p_fkidUsuario, p_nome, p_telefone, p_cep, p_logradouro, p_numero, p_bairro, p_statusPagamento);
	end if;

	-- 3. Cria a consulta vinculada ao paciente (novo ou ja existente)
	INSERT INTO consulta (dataConsulta, duracaoMinutos, categoria, valorConsulta, valorDesconto, custoConsulta, diaVencimento, fk_idUsuario, fk_idPaciente)
	VALUES (p_dataConsulta, p_duracaoMinutos, p_categoria, p_valorConsulta, p_valorDesconto, p_custoConsulta, p_diaVencimento, p_fkidUsuario, p_idPaciente);

	-- Devolve o id gerado para a API
	set p_idConsulta = LAST_INSERT_ID();

	-- 4. O valor final e sempre calculado pelo banco (nao vem do usuario)
	call GetConsultationFinalValue(p_idConsulta, p_fkidUsuario, v_valorFinalConsulta);

	update consulta
		set valorFinalConsulta = v_valorFinalConsulta
		where idConsulta = p_idConsulta;

	commit;
end %%
Delimiter ;
-- Call InsertConsultation(@nome, @telefone, @cpf, @cep, @logradouro, @numero, @bairro, @statusPagamento, @dataConsulta, @duracaoMinutos, @categoria, @valorConsulta, @valorDesconto, @custoConsulta, @diaVencimento, @idUsuario, @idPaciente, @idConsulta);

-- Atualizar consultas por ID (Reagendamento, somente do usuario logado) --
drop procedure if exists UpdateConsultationById;
Delimiter %%
-- Atualiza a consulta e o paciente dela (UpdatePatient) numa unica transacao:
-- se qualquer etapa falhar (data passada, conflito de horario...), nada e gravado.
Create procedure UpdateConsultationById(
	in p_idConsulta int, in p_idUsuario int,
	in p_nome varchar(100), in p_telefone varchar(20), in p_cep varchar(100),
	in p_logradouro varchar(150), in p_numero varchar(10), in p_bairro varchar(100), in p_statusPagamento varchar(20),
	in p_dataConsulta datetime, in p_duracaoMinutos int, in p_categoria bool, in p_valorConsulta DECIMAL(10,2), in p_valorDesconto DECIMAL(10,2),
	in p_custoConsulta DECIMAL(10,2), in p_diaVencimento TINYINT UNSIGNED)
begin
	declare v_idUsuario int;
	declare v_idPaciente int;
	declare v_dataAtual datetime;
	declare v_conflito int;
	declare v_valorFinalConsulta DECIMAL(10,2);

	-- Qualquer erro: desfaz o que ja foi alterado e repassa o erro original para a API
	declare exit handler for sqlexception
	begin
		rollback;
		resignal;
	end;

	start transaction;

	-- 1. Busca o usuario, o paciente e a data atual da consulta (consulta de outro usuario e tratada como inexistente)
	select fk_idUsuario, fk_idPaciente, dataConsulta
	into v_idUsuario, v_idPaciente, v_dataAtual
	from consulta
	where idConsulta = p_idConsulta
	  and fk_idUsuario = p_idUsuario;

	if v_idUsuario is null then
		signal sqlstate '45000'
			set message_text = 'Consulta não encontrada', mysql_errno = 50404;
	end if;

	-- 2. So valida data passada quando a consulta esta sendo reagendada
	if p_dataConsulta <> v_dataAtual and p_dataConsulta < now() then
		signal sqlstate '45000'
			set message_text = 'Não é possível agendar consulta em data passada', mysql_errno = 50400;
	end if;

	-- 3. Conflito de horario com outra consulta do mesmo usuario
	select count(*) into v_conflito
	from consulta
	where fk_idUsuario = v_idUsuario
	  and idConsulta <> p_idConsulta
	  and p_dataConsulta < date_add(dataConsulta, interval duracaoMinutos minute)
	  and date_add(p_dataConsulta, interval p_duracaoMinutos minute) > dataConsulta;

	if v_conflito > 0 then
		signal sqlstate '45000'
			set message_text = 'Conflito de horário com outra consulta', mysql_errno = 50409;
	end if;

	-- 4. Atualiza o paciente da consulta
	call UpdatePatient(v_idPaciente, p_idUsuario, p_nome, p_telefone, p_cep, p_logradouro, p_numero, p_bairro, p_statusPagamento);

	-- 5. Atualiza a consulta
	update consulta
		set dataConsulta = p_dataConsulta, duracaoMinutos = p_duracaoMinutos, categoria = p_categoria,
			valorConsulta = p_valorConsulta, valorDesconto = p_valorDesconto,
			custoConsulta = p_custoConsulta, diaVencimento = p_diaVencimento,
			-- Remarcou: o lembrete de WhatsApp precisa ser enviado de novo para a nova data
			lembreteEnviado = if(p_dataConsulta <> v_dataAtual, false, lembreteEnviado),
			-- Remarcou: o paciente precisa confirmar de novo e o link antigo deixa de valer
			confirmacaoConsulta = if(p_dataConsulta <> v_dataAtual, 'confirmacaoPendente', confirmacaoConsulta),
			tokenConfirmacaoHash = if(p_dataConsulta <> v_dataAtual, null, tokenConfirmacaoHash)
		where idConsulta = p_idConsulta;

	-- 6. Recalcula o valor final com os novos valores (nao vem do usuario)
	call GetConsultationFinalValue(p_idConsulta, p_idUsuario, v_valorFinalConsulta);

	update consulta
		set valorFinalConsulta = v_valorFinalConsulta
		where idConsulta = p_idConsulta;

	commit;
end %%
Delimiter ;
-- Call UpdateConsultationById(@idConsulta, @idUsuario, @nome, @telefone, @cep, @logradouro, @numero, @bairro, @statusPagamento, @dataConsulta, @duracaoMinutos, @categoria, @valorConsulta, @valorDesconto, @custoConsulta, @diaVencimento);

-- Deletar Consulta (com validacao, somente do usuario logado) --
drop procedure if exists DeleteConsultation;
Delimiter %%
Create procedure DeleteConsultation(in p_idConsulta int, in p_idUsuario int)
begin
	declare v_existe int;

	select count(*) into v_existe
	from consulta
	where idConsulta = p_idConsulta
	  and fk_idUsuario = p_idUsuario;

	if v_existe = 0 then
		signal sqlstate '45000'
			set message_text = 'Consulta não encontrada', mysql_errno = 50404;
	end if;

	delete from consulta
	where idConsulta = p_idConsulta;
end %%
Delimiter ;
-- Call DeleteConsultation(@id, @idUsuario);

-- Deletar TODAS as consultas (de todos os usuarios); usada so pela rota DELETE /Consulta/DeleteALL (apenas em Development) --
drop procedure if exists DeleteAllConsultations;
Delimiter %%
Create procedure DeleteAllConsultations(out p_total int)
begin
	delete from consulta;
	set p_total = row_count();
end %%
Delimiter ;
-- Call DeleteAllConsultations(@total);


																						-- Fluxos --
-- Login --
-- A conferencia da senha e feita na API (hash com salt). O fluxo e:
--   1. GetLoginByCpf devolve o usuario e o hash da senha;
--   2. se a senha nao confere, a API chama RegisterLoginFailure;
--   3. se confere, a API chama Login, que abre a sessao do token JWT (p_jti) valida por p_minutos.
drop procedure if exists GetLoginByCpf;
Delimiter %%
Create procedure GetLoginByCpf(in p_cpf varchar(11))
begin
	select idUsuario, nome, email, senha
	from usuario
	where cpf = p_cpf;
end %%
Delimiter ;
-- Call GetLoginByCpf(@cpf);

drop procedure if exists RegisterLoginFailure;
Delimiter %%
Create procedure RegisterLoginFailure(in p_cpf varchar(11))
begin
	insert into logger (mensagem)
	values (concat('Falha de login para o CPF ', p_cpf));
end %%
Delimiter ;
-- Call RegisterLoginFailure(@cpf);

drop procedure if exists Login;
Delimiter %%
Create procedure Login(in p_idUsuario int, in p_jti varchar(36), in p_minutos int)
begin
	-- Remove sessoes antigas (expiradas ou encerradas) do usuario; o historico fica no logger
	delete from sessao
	where fk_idUsuario = p_idUsuario
	  and (revogada = true or expiraEm < now());

	insert into sessao (jti, fk_idUsuario, expiraEm)
	values (p_jti, p_idUsuario, date_add(now(), interval p_minutos minute));

	insert into logger (mensagem)
	values (concat('Login do usuario ', p_idUsuario));
end %%
Delimiter ;
-- Call Login(@idUsuario, @jti, @minutos);

-- Validar sessao --
-- Chamado pela API a cada requisicao autenticada: devolve 1 se o token ainda vale, 0 se nao.
-- Vale para os tokens de usuario (sessao) e de desenvolvedor (sessaoDeveloper).
drop procedure if exists ValidateSession;
Delimiter %%
Create procedure ValidateSession(in p_jti varchar(36))
begin
	select (select count(*)
	        from sessao
	        where jti = p_jti
	          and revogada = false
	          and expiraEm > now())
	     + (select count(*)
	        from sessaoDeveloper
	        where jti = p_jti
	          and revogada = false
	          and expiraEm > now());
end %%
Delimiter ;
-- Call ValidateSession(@jti);

-- Logout --
-- Revoga a sessao do token; a partir dai a API rejeita o token mesmo antes de expirar
drop procedure if exists Logout;
Delimiter %%
Create procedure Logout(in p_jti varchar(36))
begin
	declare v_idUsuario int;

	set v_idUsuario = (select fk_idUsuario
	                   from sessao
	                   where jti = p_jti);

	update sessao
		set revogada = true
		where jti = p_jti;

	insert into logger (mensagem)
	values (concat('Logout do usuario ', v_idUsuario));
end %%
Delimiter ;
-- Call Logout(@jti);

-- Recuperar senha por e-mail (etapa 1) --
-- Confere CPF + e-mail e guarda o hash do codigo de 6 digitos gerado pela API, valido por p_minutos.
-- A senha atual NAO e alterada aqui: so muda quando o codigo for confirmado em UpdatePassword.
-- Devolve o nome do usuario para a API montar o e-mail.
drop procedure if exists RecoverPassword;
Delimiter %%
Create procedure RecoverPassword(in p_cpf varchar(11), in p_email varchar(100), in p_codigo varchar(6), in p_minutos int)
begin
	declare v_idUsuario int;

	set v_idUsuario = (select idUsuario
	                   from usuario
	                   where cpf = p_cpf
	                     and email = p_email);

	if v_idUsuario is null then
		insert into logger (mensagem)
		values (concat('Falha na recuperacao de senha para o CPF ', p_cpf));

		signal sqlstate '45000'
			set message_text = 'CPF ou e-mail inválidos', mysql_errno = 50400;
	end if;

	-- Um novo pedido substitui o codigo anterior e zera as tentativas
	update usuario
		set codigoRecuperacao = SHA2(p_codigo, 256),
		    codigoExpiraEm = date_add(now(), interval p_minutos minute),
		    codigoTentativas = 0
		where idUsuario = v_idUsuario;

	insert into logger (mensagem)
	values (concat('Codigo de recuperacao de senha gerado para o usuario ', v_idUsuario));

	select nome
	from usuario
	where idUsuario = v_idUsuario;
end %%
Delimiter ;
-- Call RecoverPassword(@cpf, @email, @codigo, @minutos);

-- Conferir codigo de recuperacao (etapa 2) --
-- Confere o codigo recebido por e-mail. O codigo expira e e invalidado apos 5 tentativas erradas.
-- Devolve o id e o hash da senha atual: a API usa o hash para impedir que a nova senha seja igual a atual.
drop procedure if exists CheckRecoveryCode;
Delimiter %%
Create procedure CheckRecoveryCode(in p_cpf varchar(11), in p_codigo varchar(6), out p_idUsuario int, out p_senhaAtual varchar(255))
begin
	declare v_idUsuario int;
	declare v_codigo varchar(64);
	declare v_expiraEm datetime;
	declare v_tentativas int;
	declare v_senhaAtual varchar(255);

	select idUsuario, codigoRecuperacao, codigoExpiraEm, codigoTentativas, senha
	into v_idUsuario, v_codigo, v_expiraEm, v_tentativas, v_senhaAtual
	from usuario
	where cpf = p_cpf;

	-- Sem pedido de recuperacao, codigo expirado ou tentativas esgotadas
	if v_idUsuario is null or v_codigo is null or v_expiraEm < now() or v_tentativas >= 5 then
		signal sqlstate '45000'
			set message_text = 'Código de recuperação inválido ou expirado', mysql_errno = 50400;
	end if;

	if v_codigo <> SHA2(p_codigo, 256) then
		update usuario
			set codigoTentativas = codigoTentativas + 1
			where idUsuario = v_idUsuario;

		insert into logger (mensagem)
		values (concat('Codigo de recuperacao incorreto para o usuario ', v_idUsuario));

		signal sqlstate '45000'
			set message_text = 'Código de recuperação inválido ou expirado', mysql_errno = 50400;
	end if;

	set p_idUsuario = v_idUsuario;
	set p_senhaAtual = v_senhaAtual;
end %%
Delimiter ;
-- Call CheckRecoveryCode(@cpf, @codigo, @idUsuario, @senhaAtual);

-- Atualizar senha (etapa 3) --
-- Recebe CPF, codigo e o hash da nova senha gerado pela API. Confirmacao, tamanho minimo e
-- "nova senha diferente da atual" sao validados na API. O codigo e conferido de novo aqui
-- para que a troca so aconteca com um codigo valido, e vale uma unica vez.
drop procedure if exists UpdatePassword;
Delimiter %%
Create procedure UpdatePassword(in p_cpf varchar(11), in p_codigo varchar(6), in p_novaSenha varchar(255))
begin
	declare v_idUsuario int;
	declare v_senhaAtual varchar(255);

	call CheckRecoveryCode(p_cpf, p_codigo, v_idUsuario, v_senhaAtual);

	-- O codigo e descartado apos o uso.
	-- A trigger trg_after_update_usuario_senha registra a troca no logger e encerra as sessoes abertas.
	update usuario
		set senha = p_novaSenha,
		    codigoRecuperacao = null,
		    codigoExpiraEm = null,
		    codigoTentativas = 0
		where idUsuario = v_idUsuario;
end %%
Delimiter ;
-- Call UpdatePassword(@cpf, @codigo, @novaSenhaHash);

-- Trigger: registra no logger toda troca de senha e encerra as sessoes abertas --
drop trigger if exists trg_after_update_usuario_senha;
Delimiter %%
Create trigger trg_after_update_usuario_senha
after update on usuario
for each row
begin
	if old.senha <> new.senha then
		-- Tokens emitidos com a senha antiga deixam de valer
		update sessao
			set revogada = true
			where fk_idUsuario = new.idUsuario;

		insert into logger (mensagem)
		values (concat('Senha do usuario ', new.idUsuario, ' alterada'));
	end if;
end %%
Delimiter ;

-- Obter Quantidade de Paciente por Usuário -- 
drop procedure if exists GetPatientCountByUser;
Delimiter %%
Create procedure GetPatientCountByUser(in p_idUsuario int)
begin
   select count(*) from paciente 
		where fk_idUsuario = p_idUsuario;
end %%
Delimiter ;
-- Call GetPatientCountByUser(@id);

-- Obter todas as consultas do usuario logado para tabela de consultas--
drop procedure if exists GetAllConsultationsTable;
Delimiter %%
Create procedure GetAllConsultationsTable(in p_idUsuario int)
begin
	select c.idConsulta, p.idPaciente, p.nome, p.telefone, p.cpf, c.dataConsulta, p.statusPagamento, c.confirmacaoConsulta
	from consulta c
	inner join paciente p on p.idPaciente = c.fk_idPaciente
	where c.fk_idUsuario = p_idUsuario
	order by c.dataConsulta;
end %%
Delimiter ;
-- Call GetAllConsultationsTable(@idUsuario);

-- Listar detalhes das consultas do usuario logado --
drop procedure if exists GetAllConsultationDetail;
Delimiter %%
Create procedure GetAllConsultationDetail(in p_idUsuario int)
begin
	select c.idConsulta, p.idPaciente, p.nome, p.telefone, p.cpf, p.cep, p.logradouro, p.numero, p.bairro, c.dataConsulta, c.duracaoMinutos, p.statusPagamento, c.categoria, c.valorConsulta, c.valorDesconto, c.valorFinalConsulta, c.custoConsulta, c.diaVencimento, c.confirmacaoConsulta
	from consulta c
	inner join paciente p on p.idPaciente = c.fk_idPaciente
	where c.fk_idUsuario = p_idUsuario
	order by c.dataConsulta;
end %%
Delimiter ;
-- Call GetAllConsultationDetail(@idUsuario);

-- Obter valor final da consulta (somente do usuario logado) --
-- Calcula o valorFinalConsulta a partir da categoria e devolve no parametro de saida:
-- categoria = 1: aplica o desconto percentual (valorConsulta * (1 - valorDesconto/100), nunca abaixo de zero)
-- categoria = 0: devolve o valorConsulta sem desconto
-- Chamada por InsertConsultation e UpdateConsultationById para gravar o valor final.
drop procedure if exists GetConsultationFinalValue;
Delimiter %%
Create procedure GetConsultationFinalValue(in p_idConsulta int, in p_idUsuario int, out p_valorFinalConsulta DECIMAL(10,2))
begin
	declare v_existe int;

	-- Consulta de outro usuario e tratada como inexistente
	select count(*) into v_existe
	from consulta
	where idConsulta = p_idConsulta
	  and fk_idUsuario = p_idUsuario;

	if v_existe = 0 then
		signal sqlstate '45000'
			set message_text = 'Consulta não encontrada', mysql_errno = 50404;
	end if;

	select case
	           when categoria = 1 then greatest(valorConsulta * (1 - valorDesconto/100), 0)
	           else valorConsulta
	       end
	into p_valorFinalConsulta
	from consulta
	where idConsulta = p_idConsulta;
end %%
Delimiter ;
-- Call GetConsultationFinalValue(@idConsulta, @idUsuario, @valorFinalConsulta); select @valorFinalConsulta;

-- Definir status de pagamento do paciente (somente do usuario logado) --
-- p_adimplente = true: statusPagamento passa a ser 'Adimplente'
-- p_adimplente = false: statusPagamento passa a ser 'Inadimplente'
-- Devolve o statusPagamento gravado
drop procedure if exists SetPatientPaymentStatus;
Delimiter %%
Create procedure SetPatientPaymentStatus(in p_idPaciente int, in p_idUsuario int, in p_adimplente bool)
begin
	declare v_existe int;

	-- Paciente de outro usuario e tratado como inexistente
	select count(*) into v_existe
	from paciente
	where idPaciente = p_idPaciente
	  and fk_idUsuario = p_idUsuario;

	if v_existe = 0 then
		signal sqlstate '45000'
			set message_text = 'Paciente não encontrado', mysql_errno = 50404;
	end if;

	update paciente
		set statusPagamento = if(p_adimplente, 'Adimplente', 'Inadimplente')
		where idPaciente = p_idPaciente;

	select statusPagamento
	from paciente
	where idPaciente = p_idPaciente;
end %%
Delimiter ;
-- Call SetPatientPaymentStatus(@idPaciente, @idUsuario, true);

-- Listar valores das consultas por periodo (somente do usuario logado) --
-- Usada pela Analise Financeira (grafico data x receita).
-- p_inicio / p_fim nulos = sem limite naquele lado; a data final inclui o dia inteiro.
drop procedure if exists GetConsultationsByPeriod;
Delimiter %%
Create procedure GetConsultationsByPeriod(in p_idUsuario int, in p_inicio date, in p_fim date)
begin
	if p_inicio is not null and p_fim is not null and p_inicio > p_fim then
		signal sqlstate '45000'
			set message_text = 'A data inicial deve ser anterior ou igual à data final', mysql_errno = 50400;
	end if;

	select c.dataConsulta, c.valorFinalConsulta, c.custoConsulta
	from consulta c
	where c.fk_idUsuario = p_idUsuario
	  and (p_inicio is null or c.dataConsulta >= p_inicio)
	  and (p_fim is null or c.dataConsulta < p_fim + interval 1 day)
	order by c.dataConsulta;
end %%
Delimiter ;
-- Call GetConsultationsByPeriod(@idUsuario, '2026-12-01', '2026-12-30');


																					-- Lembrete de consulta (WhatsApp) --
-- Banco ja existente (sem recriar as tabelas): ALTER TABLE consulta ADD COLUMN lembreteEnviado BOOLEAN NOT NULL DEFAULT FALSE AFTER diaVencimento;

-- Listar consultas do dia para o lembrete --
-- Usada pelo LembreteConsultaWorker da API (todos os usuarios, por isso nao filtra por p_idUsuario).
-- Devolve tambem as ja avisadas (lembreteEnviado = 1): a API nao reenvia, so mostra no resumo do endpoint de teste.
drop procedure if exists GetConsultationsForReminder;
Delimiter %%
Create procedure GetConsultationsForReminder(in p_dia date)
begin
	select c.idConsulta, c.fk_idUsuario as idUsuario, p.nome, p.telefone, c.dataConsulta,
	       u.nome as nomeProfissional, c.lembreteEnviado
	from consulta c
	inner join paciente p on p.idPaciente = c.fk_idPaciente
	inner join usuario u on u.idUsuario = c.fk_idUsuario
	where c.dataConsulta >= p_dia
	  and c.dataConsulta < p_dia + interval 1 day
	order by c.dataConsulta;
end %%
Delimiter ;
-- Call GetConsultationsForReminder(curdate() + interval 1 day);

-- Marcar lembrete como enviado --
drop procedure if exists MarkReminderSent;
Delimiter %%
Create procedure MarkReminderSent(in p_idConsulta int)
begin
	update consulta
		set lembreteEnviado = true
		where idConsulta = p_idConsulta;
end %%
Delimiter ;
-- Call MarkReminderSent(@idConsulta);


																					-- Confirmacao de consulta (link do lembrete) --
-- Banco ja existente (sem recriar as tabelas):
-- ALTER TABLE consulta
--   ADD COLUMN confirmacaoConsulta varchar(20) NOT NULL DEFAULT 'confirmacaoPendente' AFTER lembreteEnviado,
--   ADD COLUMN tokenConfirmacaoHash char(64) NULL AFTER confirmacaoConsulta,
--   ADD CONSTRAINT chk_consulta_confirmacaoConsulta CHECK (confirmacaoConsulta in ('confirmacaoPendente', 'confirmado')),
--   ADD CONSTRAINT uq_consulta_tokenConfirmacaoHash UNIQUE (tokenConfirmacaoHash);
-- Depois rode de novo as procedures UpdateConsultationById, GetAllConsultationsTable, GetAllConsultationDetail e as duas abaixo.

-- Gravar token de confirmacao --
-- Chamada pelo LembreteConsultaWorker antes de enviar o WhatsApp: cada envio gera um token novo (o anterior deixa de valer).
drop procedure if exists SetConfirmationToken;
Delimiter %%
Create procedure SetConfirmationToken(in p_idConsulta int, in p_token varchar(64))
begin
	update consulta
		set tokenConfirmacaoHash = SHA2(p_token, 256)
		where idConsulta = p_idConsulta;
end %%
Delimiter ;
-- Call SetConfirmationToken(@idConsulta, @token);

-- Confirmar consulta pelo link --
-- Chamada pela pagina publica /confirmar (sem login). So vale para consulta futura.
-- Clicar de novo no link nao da erro: devolve jaConfirmada = 1.
drop procedure if exists ConfirmConsultation;
Delimiter %%
Create procedure ConfirmConsultation(in p_token varchar(64))
begin
	declare v_idConsulta int;
	declare v_confirmacao varchar(20);

	select idConsulta, confirmacaoConsulta
	into v_idConsulta, v_confirmacao
	from consulta
	where tokenConfirmacaoHash = SHA2(p_token, 256)
	  and dataConsulta > now();

	if v_idConsulta is null then
		signal sqlstate '45000'
			set message_text = 'Link de confirmação inválido ou expirado', mysql_errno = 50404;
	end if;

	if v_confirmacao <> 'confirmado' then
		update consulta
			set confirmacaoConsulta = 'confirmado'
			where idConsulta = v_idConsulta;

		insert into logger (mensagem)
		values (concat('Consulta ', v_idConsulta, ' confirmada pelo paciente'));
	end if;

	select c.idConsulta, c.fk_idUsuario as idUsuario,
	       substring_index(trim(p.nome), ' ', 1) as paciente,
	       c.dataConsulta, u.nome as nomeProfissional,
	       (v_confirmacao = 'confirmado') as jaConfirmada
	from consulta c
	inner join paciente p on p.idPaciente = c.fk_idPaciente
	inner join usuario u on u.idUsuario = c.fk_idUsuario
	where c.idConsulta = v_idConsulta;
end %%
Delimiter ;
-- Call ConfirmConsultation(@token);


																					-- Convite de cadastro --
-- Banco ja existente (sem recriar as tabelas): rode o create table `convite` acima e as procedures abaixo.

-- Criar convite --
-- Chamada pelo comando "dotnet run -- convidar email" (so o desenvolvedor). A API gera o token e envia o link por e-mail;
-- aqui ele e guardado como SHA2 e vale p_horas. Um novo convite para o mesmo e-mail invalida os anteriores.
drop procedure if exists CreateInvite;
Delimiter %%
Create procedure CreateInvite(in p_email varchar(100), in p_token varchar(64), in p_horas int)
begin
	if exists (select 1 from usuario where email = p_email) then
		signal sqlstate '45000'
			set message_text = 'Já existe um usuário com este e-mail', mysql_errno = 50409;
	end if;

	update convite
		set expiraEm = now()
		where email = p_email
		  and usadoEm is null
		  and expiraEm > now();

	insert into convite (email, tokenHash, expiraEm)
	values (p_email, SHA2(p_token, 256), date_add(now(), interval p_horas hour));

	insert into logger (mensagem)
	values (concat('Convite de cadastro criado para ', p_email));
end %%
Delimiter ;
-- Call CreateInvite(@email, @token, 48);

-- Conferir convite --
-- Usada pela tela de cadastro ao abrir o link: devolve o e-mail do convite (que a pessoa nao pode trocar).
drop procedure if exists GetInviteEmail;
Delimiter %%
Create procedure GetInviteEmail(in p_token varchar(64))
begin
	declare v_email varchar(100);

	set v_email = (select email
	               from convite
	               where tokenHash = SHA2(p_token, 256)
	                 and usadoEm is null
	                 and expiraEm > now());

	if v_email is null then
		signal sqlstate '45000'
			set message_text = 'Convite inválido ou expirado', mysql_errno = 50404;
	end if;

	select v_email as email;
end %%
Delimiter ;
-- Call GetInviteEmail(@token);

-- Cadastrar usuario pelo convite --
-- Numa transacao: confere o convite (bloqueando a linha para ele nao ser usado duas vezes ao mesmo tempo),
-- cria o usuario com o e-mail DO CONVITE (InsertUser) e marca o convite como usado.
drop procedure if exists RegisterUserByInvite;
Delimiter %%
Create procedure RegisterUserByInvite(in p_token varchar(64), in p_cpf varchar(11), in p_senha varchar(255),
	in p_nome varchar(100), in p_telefone varchar(20), out p_idUsuario int)
begin
	declare v_idConvite int;
	declare v_email varchar(100);

	declare exit handler for sqlexception
	begin
		rollback;
		resignal;
	end;

	start transaction;

	select idConvite, email
	into v_idConvite, v_email
	from convite
	where tokenHash = SHA2(p_token, 256)
	  and usadoEm is null
	  and expiraEm > now()
	for update;

	if v_idConvite is null then
		signal sqlstate '45000'
			set message_text = 'Convite inválido ou expirado', mysql_errno = 50404;
	end if;

	call InsertUser(p_cpf, p_senha, p_nome, p_telefone, v_email, p_idUsuario);

	update convite
		set usadoEm = now()
		where idConvite = v_idConvite;

	insert into logger (mensagem)
	values (concat('Usuario ', p_idUsuario, ' cadastrado pelo convite ', v_idConvite));

	commit;
end %%
Delimiter ;
-- Call RegisterUserByInvite(@token, @cpf, @senha, @nome, @telefone, @idUsuario);


																					-- Desenvolvedor --
-- Banco ja existente (sem recriar as tabelas): rode os create table `developer` e `sessaoDeveloper` acima,
-- a procedure ValidateSession (atualizada para aceitar os dois tipos de sessao) e as procedures abaixo.

-- Criar desenvolvedor --
-- Chamada pelo comando "dotnet run -- criar-developer" (so quem tem acesso ao terminal). A senha chega com hash.
drop procedure if exists InsertDeveloper;
Delimiter %%
Create procedure InsertDeveloper(in p_login varchar(50), in p_senha varchar(255), out p_idDeveloper int)
begin
	if exists (select 1 from developer where login = p_login) then
		signal sqlstate '45000'
			set message_text = 'Já existe um desenvolvedor com este login', mysql_errno = 50409;
	end if;

	insert into developer (login, senha)
	values (p_login, p_senha);

	set p_idDeveloper = last_insert_id();

	insert into logger (mensagem)
	values (concat('Desenvolvedor ', p_login, ' criado'));
end %%
Delimiter ;
-- Call InsertDeveloper(@login, @senhaHash, @idDeveloper);

-- Login do desenvolvedor --
-- Mesmo fluxo do login de usuario: a API confere o hash da senha e, se confere, abre a sessao.
drop procedure if exists GetDeveloperLogin;
Delimiter %%
Create procedure GetDeveloperLogin(in p_login varchar(50))
begin
	select idDeveloper, login, senha
	from developer
	where login = p_login;
end %%
Delimiter ;
-- Call GetDeveloperLogin(@login);

drop procedure if exists RegisterDeveloperLoginFailure;
Delimiter %%
Create procedure RegisterDeveloperLoginFailure(in p_login varchar(50))
begin
	insert into logger (mensagem)
	values (concat('Falha de login do desenvolvedor ', p_login));
end %%
Delimiter ;
-- Call RegisterDeveloperLoginFailure(@login);

drop procedure if exists DeveloperLogin;
Delimiter %%
Create procedure DeveloperLogin(in p_idDeveloper int, in p_jti varchar(36), in p_minutos int)
begin
	delete from sessaoDeveloper
	where fk_idDeveloper = p_idDeveloper
	  and (revogada = true or expiraEm < now());

	insert into sessaoDeveloper (jti, fk_idDeveloper, expiraEm)
	values (p_jti, p_idDeveloper, date_add(now(), interval p_minutos minute));

	insert into logger (mensagem)
	values (concat('Login do desenvolvedor ', p_idDeveloper));
end %%
Delimiter ;
-- Call DeveloperLogin(@idDeveloper, @jti, @minutos);

-- Logout do desenvolvedor --
drop procedure if exists DeveloperLogout;
Delimiter %%
Create procedure DeveloperLogout(in p_jti varchar(36))
begin
	update sessaoDeveloper
		set revogada = true
		where jti = p_jti;
end %%
Delimiter ;
-- Call DeveloperLogout(@jti);
