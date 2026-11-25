 -- Projeto: Consulta Mais
 -- Discentes: Austregíselo Junior
 
  -- Criando banco de dados e tabelas
CREATE DATABASE IF NOT EXISTS ConsultaMais;
USE ConsultaMais;
--  drop database ConsultaMais;

-- Codigos de erro dos SIGNALs (MYSQL_ERRNO), convertidos em status HTTP pela API (MySqlExceptionHandler):
--   50400 = requisicao invalida (400), 50404 = registro nao encontrado (404), 50409 = conflito de horario (409)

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
  `cpf` varchar(11) not null unique,
  `dataCadastro` DATETIME DEFAULT (CURRENT_TIMESTAMP),
  `cep`varchar(100),
  `statusPagamento` varchar(20) not null,
  `fk_idUsuario` INT NOT NULL,
	constraint `fk_paciente_usuario` FOREIGN KEY (`fk_idUsuario`) REFERENCES usuario(`idUsuario`),
    constraint `chk_paciente_statusPagamento` check (`statusPagamento` in ('Regular', 'Inadimplente')));
      
    create table `consulta` (
  `idConsulta` int primary key auto_increment,
  `dataConsulta` DATETIME NOT NULL,
  `duracaoMinutos` int not null default 50,
  `categoria` bool default 0,
  `valorConsulta` DECIMAL(10,2) not null,
  `valorDesconto` DECIMAL(10,2) not null,
  `valorPago` DECIMAL(10,2) not null,
  `diaVencimento` TINYINT UNSIGNED NOT NULL,
  `fk_idUsuario` INT NOT NULL,
  `fk_idPaciente` INT NOT NULL,
	constraint `fk_consulta_usuario` FOREIGN KEY (`fk_idUsuario`) REFERENCES usuario(`idUsuario`),
	constraint `fk_consulta_paciente` FOREIGN KEY (`fk_idPaciente`) REFERENCES paciente(`idPaciente`),
	constraint `chk_consulta_categoria` check (`categoria` in ('0', '1')),
    constraint `chk_consulta_valorConsulta` check (`valorConsulta` >=0),
    constraint `chk_consulta_valorDesconto` check (`valorDesconto` >=0),
    constraint `chk_consulta_valorPago` check (`valorPago` >=0),
    constraint `chk_consulta_diaVencimento` check (`diaVencimento` between 1 and 30));
    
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
			set message_text = 'Usuario nao encontrado', mysql_errno = 50404;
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
Create procedure InsertPatient(in p_nome varchar(100), in p_telefone varchar(20), in p_cpf varchar(11), in p_cep varchar(100), in p_statusPagamento varchar(20), in p_fkidUsuario int, out p_idPaciente int)
begin
	INSERT INTO paciente (nome, telefone, cpf, cep, statusPagamento, fk_idUsuario)
	VALUES (p_nome, p_telefone, p_cpf, p_cep, p_statusPagamento, p_fkidUsuario);

	-- Devolve o id gerado para a API
	set p_idPaciente = LAST_INSERT_ID();
end %%
Delimiter ;
-- Call InsertPatient(@nome, @telefone, @cpf, @cep, @statusPagamento, @id, @idPaciente);

-- Atualizar pacientes (somente do usuario logado) --
drop procedure if exists UpdatePatient;
Delimiter %%
Create procedure UpdatePatient(in p_idPaciente int, in p_idUsuario int, in p_nome varchar(100), in p_telefone varchar(20), in p_cep varchar(100), in p_statusPagamento varchar(20))
begin
	update paciente
		set nome = p_nome, telefone = p_telefone, cep = p_cep, statusPagamento = p_statusPagamento
		where idPaciente = p_idPaciente
		  and fk_idUsuario = p_idUsuario;
end %%
Delimiter ;
-- Call UpdatePatient(@id, @idUsuario, @nome, @telefone, @cep, @p_statusPagamento);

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
			set message_text = 'Paciente nao encontrado', mysql_errno = 50404;
	end if;

	-- A trigger trg_before_delete_paciente remove consultas do paciente
	delete from paciente
	where idPaciente= p_idPaciente;
end %%
Delimiter ;
-- Call DeletePatient(@id, @idUsuario);


																					-- CRUD de Consulta --
-- Adicionar consulta (agendamento) -- 
drop procedure if exists InsertConsultation;
Delimiter %%
Create procedure InsertConsultation(in p_dataConsulta datetime, in p_duracaoMinutos int, in p_categoria bool, in p_valorConsulta DECIMAL(10,2), in p_valorDesconto DECIMAL(10,2), in p_valorPago DECIMAL(10,2), in p_diaVencimento TINYINT UNSIGNED, in p_fkidUsuario int, in p_fkidPaciente int, out p_idConsulta int)
begin
	declare v_pacienteDoUsuario int;
	declare v_conflito int;

	-- 1. O paciente precisa ser deste usuario
	select count(*) into v_pacienteDoUsuario
	from paciente
	where idPaciente = p_fkidPaciente
	  and fk_idUsuario = p_fkidUsuario;

	if v_pacienteDoUsuario = 0 then
		signal sqlstate '45000'
			set message_text = 'Paciente nao pertence a este usuario', mysql_errno = 50400;
	end if;

	-- 2. Conflito de horario com outra consulta do mesmo usuario
	select count(*) into v_conflito
	from consulta
	where fk_idUsuario = p_fkidUsuario
	  and p_dataConsulta < date_add(dataConsulta, interval duracaoMinutos minute)
	  and date_add(p_dataConsulta, interval p_duracaoMinutos minute) > dataConsulta;

	if v_conflito > 0 then
		signal sqlstate '45000'
			set message_text = 'Conflito de horario com outra consulta', mysql_errno = 50409;
	end if;

	INSERT INTO consulta (dataConsulta, duracaoMinutos, categoria, valorConsulta, valorDesconto, valorPago, diaVencimento, fk_idUsuario, fk_idPaciente)
	VALUES (p_dataConsulta, p_duracaoMinutos, p_categoria, p_valorConsulta, p_valorDesconto, p_valorPago, p_diaVencimento, p_fkidUsuario, p_fkidPaciente);

	-- Devolve o id gerado para a API
	set p_idConsulta = LAST_INSERT_ID();
end %%
Delimiter ;

-- Atualizar consultas por ID (Reagendamento, somente do usuario logado) --
drop procedure if exists UpdateConsultationById;
Delimiter %%
Create procedure UpdateConsultationById(in p_idConsulta int, in p_idUsuario int, in p_dataConsulta datetime, in p_duracaoMinutos int, in p_categoria bool, in p_valorConsulta DECIMAL(10,2), in p_valorDesconto DECIMAL(10,2), in p_valorPago DECIMAL(10,2), in p_diaVencimento TINYINT UNSIGNED)
begin
	declare v_idUsuario int;
	declare v_dataAtual datetime;
	declare v_conflito int;

	-- 1. Busca o usuario e a data atual da consulta (consulta de outro usuario e tratada como inexistente)
	select fk_idUsuario, dataConsulta
	into v_idUsuario, v_dataAtual
	from consulta
	where idConsulta = p_idConsulta
	  and fk_idUsuario = p_idUsuario;

	if v_idUsuario is null then
		signal sqlstate '45000'
			set message_text = 'Consulta nao encontrada', mysql_errno = 50404;
	end if;

	-- 2. So valida data passada quando a consulta esta sendo reagendada
	if p_dataConsulta <> v_dataAtual and p_dataConsulta < now() then
		signal sqlstate '45000'
			set message_text = 'Nao e possivel agendar consulta em data passada', mysql_errno = 50400;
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
			set message_text = 'Conflito de horario com outra consulta', mysql_errno = 50409;
	end if;

	-- 4. Atualiza a consulta
	update consulta 
		set dataConsulta = p_dataConsulta, duracaoMinutos = p_duracaoMinutos, categoria = p_categoria,
			valorConsulta = p_valorConsulta, valorDesconto = p_valorDesconto, valorPago = p_valorPago,
		    diaVencimento = p_diaVencimento
		where idConsulta = p_idConsulta;
end %%
Delimiter ;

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
			set message_text = 'Consulta nao encontrada', mysql_errno = 50404;
	end if;

	delete from consulta
	where idConsulta = p_idConsulta;
end %%
Delimiter ;
-- Call DeleteConsultation(@id, @idUsuario);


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
-- Chamado pela API a cada requisicao autenticada: devolve 1 se o token ainda vale, 0 se nao
drop procedure if exists ValidateSession;
Delimiter %%
Create procedure ValidateSession(in p_jti varchar(36))
begin
	select count(*)
	from sessao
	where jti = p_jti
	  and revogada = false
	  and expiraEm > now();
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
	select c.idConsulta, p.idPaciente, p.nome, p.telefone, p.cpf, c.dataConsulta, p.statusPagamento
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
	select c.categoria, c.valorConsulta, c.valorDesconto, c.valorPago, c.diaVencimento
	from consulta c
	inner join paciente p on p.idPaciente = c.fk_idPaciente
	where c.fk_idUsuario = p_idUsuario
	order by c.dataConsulta;
end %%
Delimiter ;
-- Call GetAllConsultationDetail(@idUsuario);

-- Obter valor da consulta (somente do usuario logado) --
-- categoria = 1: aplica o desconto (valorConsulta - valorDesconto, nunca abaixo de zero)
-- categoria = 0: devolve o valorConsulta sem desconto
drop procedure if exists GetConsultationValue;
Delimiter %%
Create procedure GetConsultationValue(in p_idConsulta int, in p_idUsuario int)
begin
	declare v_existe int;

	-- Consulta de outro usuario e tratada como inexistente
	select count(*) into v_existe
	from consulta
	where idConsulta = p_idConsulta
	  and fk_idUsuario = p_idUsuario;

	if v_existe = 0 then
		signal sqlstate '45000'
			set message_text = 'Consulta nao encontrada', mysql_errno = 50404;
	end if;

	select case
	           when categoria = 1 then greatest(valorConsulta - valorDesconto, 0)
	           else valorConsulta
	       end as valorConsulta
	from consulta
	where idConsulta = p_idConsulta;
end %%
Delimiter ;
-- Call GetConsultationValue(@idConsulta, @idUsuario);

-- Definir status de pagamento do paciente (somente do usuario logado) --
-- p_regular = true: statusPagamento passa a ser 'Regular'
-- p_regular = false: statusPagamento passa a ser 'Inadimplente'
-- Devolve o statusPagamento gravado
drop procedure if exists SetPatientPaymentStatus;
Delimiter %%
Create procedure SetPatientPaymentStatus(in p_idPaciente int, in p_idUsuario int, in p_regular bool)
begin
	declare v_existe int;

	-- Paciente de outro usuario e tratado como inexistente
	select count(*) into v_existe
	from paciente
	where idPaciente = p_idPaciente
	  and fk_idUsuario = p_idUsuario;

	if v_existe = 0 then
		signal sqlstate '45000'
			set message_text = 'Paciente nao encontrado', mysql_errno = 50404;
	end if;

	update paciente
		set statusPagamento = if(p_regular, 'Regular', 'Inadimplente')
		where idPaciente = p_idPaciente;

	select statusPagamento
	from paciente
	where idPaciente = p_idPaciente;
end %%
Delimiter ;
-- Call SetPatientPaymentStatus(@idPaciente, @idUsuario, true);






