 -- Projeto: Sistema ASoftware
 -- Discentes: Austregíselo Junior
 
  -- Criando banco de dados e tabelas
CREATE DATABASE IF NOT EXISTS FisioDB;
USE FisioDB;

drop table if exists `sessao`;
drop table if exists `consulta`;
drop table if exists `paciente`;
drop table if exists `usuario`;
drop table if exists `logger`;

   create table `usuario` (
  `idUsuario` int primary key auto_increment,
  `cpf` varchar(15) not null unique,
  `senha` varchar(64) not null,
  `nome`varchar(100) not null,
  `telefone` varchar(20) not null,
  `email` varchar(100) not null unique,
  `dataCadastro` DATETIME DEFAULT (CURRENT_TIMESTAMP),
  -- Recuperacao de senha: hash do codigo enviado por e-mail, validade e tentativas erradas
  `codigoRecuperacao` varchar(64) null,
  `codigoExpiraEm` DATETIME null,
  `codigoTentativas` int not null default 0);

    CREATE TABLE `paciente` (
  `idPaciente` int primary key auto_increment,
  `nome`varchar(100) not null,
  `telefone` varchar(20) not null,
  `cpf` varchar(15) not null unique,
  `dataCadastro` DATETIME DEFAULT (CURRENT_TIMESTAMP),
  `fk_idUsuario` INT NOT NULL,
	constraint `fk_paciente_usuario` FOREIGN KEY (`fk_idUsuario`) REFERENCES usuario(`idUsuario`));
      
    create table `consulta` (
  `idConsulta` int primary key auto_increment,
  `dataConsulta` DATETIME NOT NULL,
  `duracaoMinutos` int not null default 60,
  `categoria` varchar(100) not null,
  `statusPagamento` varchar(50) not null,
  `valorConsulta` DECIMAL(10,2) not null,
  `valorPago` DECIMAL(10,2) not null,
  `vencimento` DATE not null,
  `fk_idUsuario` INT NOT NULL,
  `fk_idPaciente` INT NOT NULL,
	constraint `fk_consulta_usuario` FOREIGN KEY (`fk_idUsuario`) REFERENCES usuario(`idUsuario`),
	constraint `fk_consulta_paciente` FOREIGN KEY (`fk_idPaciente`) REFERENCES paciente(`idPaciente`),
	constraint `chk_consulta_categoria` check (`categoria` in ('ComDesconto', 'SemDesconto')),
    constraint `chk_consulta_statusPagamento` check (`statusPagamento` in ('Pago', 'Pendente')),
    constraint `chk_consulta_valorConsulta` check (`valorConsulta` >=0),
    constraint `chk_consulta_valorPago` check (`valorPago` >=0));
    
     create table `logger`(
   `idlog` INT PRIMARY KEY AUTO_INCREMENT,
   `mensagem` VARCHAR(255),
   `data` DATETIME DEFAULT (CURRENT_TIMESTAMP));

    -- Sessao do usuario: cada token JWT emitido no login tem um identificador unico (jti).
    -- A API so aceita o token se a sessao estiver ativa (nao revogada e nao expirada),
    -- o que permite invalidar o token no logout e na troca de senha.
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
drop procedure if exists InsertUsuario;
Delimiter %%
Create procedure InsertUsuario(in p_cpf varchar(15), in p_senha varchar(64), in p_nome varchar(100), in p_telefone varchar(20), in p_email varchar(100), out p_idUsuario int)
begin
	INSERT INTO usuario (cpf, senha, nome, telefone, email)
	VALUES (p_cpf, SHA2(p_senha, 256), p_nome, p_telefone, p_email);

	-- Devolve o id gerado para a API
	set p_idUsuario = LAST_INSERT_ID();
end %%
Delimiter ;
-- Call InsertUsuario(@cpf, @senha, @nome, @telefone, @email, @idUsuario);

-- Atualizar usuario -- 
drop procedure if exists AtualizarUsuario;
Delimiter %%
Create procedure AtualizarUsuario(in p_idUsuario int, in p_telefone varchar(20), in p_email varchar(100))
begin
	update usuario 
		set telefone = p_telefone, email = p_email
		where idUsuario = p_idUsuario;
end %%
Delimiter ;
-- Call AtualizarUsuario(@id, @telefone, @email);

-- Listar usuarios --
drop procedure if exists GetAllUsuario;
Delimiter %%
Create procedure GetAllUsuario()
begin
	select idUsuario, cpf, senha, nome, telefone, email
	from usuario
    order by dataCadastro;
end %%
Delimiter ;
-- Call GetAllUsuario();

-- Listar usuarios by id--
drop procedure if exists GetByIdUsuario;
Delimiter %%
Create procedure GetByIdUsuario(in p_idUsuario int)
begin
	select idUsuario, cpf, senha, nome, telefone, email
	from usuario
    where idUsuario = p_idUsuario;
end %%
Delimiter ;
-- Call GetByIdUsuario(@id);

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
drop procedure if exists DeleteUsuario;
Delimiter %%
Create procedure DeleteUsuario(in p_idUsuario int)
begin
	declare v_existe int;

	select count(*) into v_existe
	from usuario
	where idUsuario = p_idUsuario;

	if v_existe = 0 then
		signal sqlstate '45000'
			set message_text = 'Usuario nao encontrado';
	end if;

	-- A trigger trg_before_delete_usuario remove consultas e pacientes
	delete from usuario
	where idUsuario = p_idUsuario;
end %%
Delimiter ;
-- Call DeleteUsuario(@id);




																					-- CRUD de Paciente --
-- Adicionar paciente -- 
drop procedure if exists InsertPaciente;
Delimiter %%
Create procedure InsertPaciente(in p_nome varchar(100), in p_telefone varchar(20), in p_cpf varchar(15), in p_fkidUsuario int, out p_idPaciente int)
begin
	INSERT INTO paciente (nome, telefone, cpf, fk_idUsuario)
	VALUES (p_nome, p_telefone, p_cpf, p_fkidUsuario);

	-- Devolve o id gerado para a API
	set p_idPaciente = LAST_INSERT_ID();
end %%
Delimiter ;
-- Call InsertPaciente(@nome, @telefone, @cpf, @id, @idPaciente);

-- Atualizar pacientes (somente do usuario logado) --
drop procedure if exists AtualizarPaciente;
Delimiter %%
Create procedure AtualizarPaciente(in p_idPaciente int, in p_idUsuario int, in p_nome varchar(100), in p_telefone varchar(20))
begin
	update paciente
		set nome = p_nome, telefone = p_telefone
		where idPaciente = p_idPaciente
		  and fk_idUsuario = p_idUsuario;
end %%
Delimiter ;
-- Call AtualizarPaciente(@id, @idUsuario, @nome, @telefone);

-- Listar pacientes do usuario logado --
drop procedure if exists GetAllPacientes;
Delimiter %%
Create procedure GetAllPacientes(in p_idUsuario int)
begin
	select idPaciente, nome, telefone, cpf, fk_idUsuario
	from paciente
	where fk_idUsuario = p_idUsuario
    order by dataCadastro;
end %%
Delimiter ;
-- Call GetAllPacientes(@idUsuario);

-- Listar paciente by id (somente do usuario logado) --
drop procedure if exists GetByIdPaciente;
Delimiter %%
Create procedure GetByIdPaciente(in p_idPaciente int, in p_idUsuario int)
begin
	select idPaciente, nome, telefone, cpf, fk_idUsuario
	from paciente
    where idPaciente = p_idPaciente
      and fk_idUsuario = p_idUsuario;
end %%
Delimiter ;
-- Call GetByIdPaciente(@id, @idUsuario);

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
drop procedure if exists DeletePaciente;
Delimiter %%
Create procedure DeletePaciente(in p_idPaciente int, in p_idUsuario int)
begin
	declare v_existe int;

	-- Paciente de outro usuario e tratado como inexistente
	select count(*) into v_existe
	from paciente
	where idPaciente = p_idPaciente
	  and fk_idUsuario = p_idUsuario;

	if v_existe = 0 then
		signal sqlstate '45000'
			set message_text = 'Paciente nao encontrado';
	end if;

	-- A trigger trg_before_delete_paciente remove consultas do paciente
	delete from paciente
	where idPaciente= p_idPaciente;
end %%
Delimiter ;
-- Call DeletePaciente(@id, @idUsuario);


																					-- CRUD de Consulta --
-- Adicionar consulta (agendamento) -- 
drop procedure if exists InsertConsulta;
Delimiter %%
Create procedure InsertConsulta(in p_dataConsulta datetime, in p_duracaoMinutos int, in p_categoria varchar(100), in p_statusPagamento varchar(50), in p_valorConsulta DECIMAL(10,2), in p_valorPago DECIMAL(10,2), in p_vencimento date, in p_fkidUsuario int, in p_fkidPaciente int, out p_idConsulta int)
begin
	declare v_pacienteDoUsuario int;
	declare v_conflito int;

	-- 1. Nao permite agendar no passado
	if p_dataConsulta < now() then
		signal sqlstate '45000'
			set message_text = 'Nao e possivel agendar consulta em data passada';
	end if;

	-- 2. O paciente precisa ser deste usuario
	select count(*) into v_pacienteDoUsuario
	from paciente
	where idPaciente = p_fkidPaciente
	  and fk_idUsuario = p_fkidUsuario;

	if v_pacienteDoUsuario = 0 then
		signal sqlstate '45000'
			set message_text = 'Paciente nao pertence a este usuario';
	end if;

	-- 3. Conflito de horario com outra consulta do mesmo usuario
	select count(*) into v_conflito
	from consulta
	where fk_idUsuario = p_fkidUsuario
	  and p_dataConsulta < date_add(dataConsulta, interval duracaoMinutos minute)
	  and date_add(p_dataConsulta, interval p_duracaoMinutos minute) > dataConsulta;

	if v_conflito > 0 then
		signal sqlstate '45000'
			set message_text = 'Conflito de horario com outra consulta';
	end if;

	INSERT INTO consulta (dataConsulta, duracaoMinutos, categoria, statusPagamento, valorConsulta, valorPago, vencimento, fk_idUsuario, fk_idPaciente)
	VALUES (p_dataConsulta, p_duracaoMinutos, p_categoria, p_statusPagamento, p_valorConsulta, p_valorPago, p_vencimento, p_fkidUsuario, p_fkidPaciente);

	-- Devolve o id gerado para a API
	set p_idConsulta = LAST_INSERT_ID();
end %%
Delimiter ;

-- Atualizar consultas por ID (Reagendamento, somente do usuario logado) --
drop procedure if exists AtualizarConsultaPorID;
Delimiter %%
Create procedure AtualizarConsultaPorID(in p_idConsulta int, in p_idUsuario int, in p_dataConsulta datetime, in p_duracaoMinutos int, in p_categoria varchar(100), in p_statusPagamento varchar(50), in p_valorConsulta DECIMAL(10,2), in p_valorPago DECIMAL(10,2), in p_vencimento date)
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
			set message_text = 'Consulta nao encontrada';
	end if;

	-- 2. So valida data passada quando a consulta esta sendo reagendada
	if p_dataConsulta <> v_dataAtual and p_dataConsulta < now() then
		signal sqlstate '45000'
			set message_text = 'Nao e possivel agendar consulta em data passada';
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
			set message_text = 'Conflito de horario com outra consulta';
	end if;

	-- 4. Atualiza a consulta
	update consulta 
		set dataConsulta = p_dataConsulta, duracaoMinutos = p_duracaoMinutos, categoria = p_categoria,
		    statusPagamento = p_statusPagamento, valorConsulta = p_valorConsulta, valorPago = p_valorPago,
		    vencimento = p_vencimento
		where idConsulta = p_idConsulta;
end %%
Delimiter ;

-- Listar consultas do usuario logado --
drop procedure if exists GetAllConsultas;
Delimiter %%
Create procedure GetAllConsultas(in p_idUsuario int)
begin
	select idConsulta, dataConsulta, duracaoMinutos, categoria, statusPagamento, valorConsulta, valorPago, vencimento, fk_idUsuario, fk_idPaciente
	from consulta
	where fk_idUsuario = p_idUsuario
    order by dataConsulta;
end %%
Delimiter ;
-- Call GetAllConsultas(@idUsuario);

-- Deletar Consulta (com validacao, somente do usuario logado) --
drop procedure if exists DeleteConsulta;
Delimiter %%
Create procedure DeleteConsulta(in p_idConsulta int, in p_idUsuario int)
begin
	declare v_existe int;

	select count(*) into v_existe
	from consulta
	where idConsulta = p_idConsulta
	  and fk_idUsuario = p_idUsuario;

	if v_existe = 0 then
		signal sqlstate '45000'
			set message_text = 'Consulta nao encontrada';
	end if;

	delete from consulta
	where idConsulta = p_idConsulta;
end %%
Delimiter ;
-- Call DeleteConsulta(@id, @idUsuario);


																						-- Fluxos --
-- Login --
-- Valida as credenciais e abre a sessao do token JWT gerado pela API (p_jti),
-- valida por p_minutos a partir de agora.
drop procedure if exists Login;
Delimiter %%
Create procedure Login(in p_cpf varchar(15), in p_senha varchar(64), in p_jti varchar(36), in p_minutos int)
begin
	declare v_idUsuario int;

	set v_idUsuario = (select idUsuario
	                   from usuario
	                   where cpf = p_cpf
	                     and senha = SHA2(p_senha, 256));

	if v_idUsuario is null then
		insert into logger (mensagem)
		values (concat('Falha de login para o CPF ', p_cpf));

		signal sqlstate '45000'
			set message_text = 'CPF ou senha inválidos';
	end if;

	-- Remove sessoes antigas (expiradas ou encerradas) do usuario; o historico fica no logger
	delete from sessao
	where fk_idUsuario = v_idUsuario
	  and (revogada = true or expiraEm < now());

	insert into sessao (jti, fk_idUsuario, expiraEm)
	values (p_jti, v_idUsuario, date_add(now(), interval p_minutos minute));

	insert into logger (mensagem)
	values (concat('Login do usuario ', v_idUsuario));

	select idUsuario, nome, email
	from usuario
	where idUsuario = v_idUsuario;
end %%
Delimiter ;

-- Validar sessao --
-- Chamado pela API a cada requisicao autenticada: devolve 1 se o token ainda vale, 0 se nao
drop procedure if exists ValidarSessao;
Delimiter %%
Create procedure ValidarSessao(in p_jti varchar(36))
begin
	select count(*)
	from sessao
	where jti = p_jti
	  and revogada = false
	  and expiraEm > now();
end %%
Delimiter ;
-- Call ValidarSessao(@jti);

-- Logout --
-- Revoga a sessao do token; a partir dai a API rejeita o token mesmo antes de expirar
drop procedure if exists RegistrarLogout;
Delimiter %%
Create procedure RegistrarLogout(in p_jti varchar(36))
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
-- Call RegistrarLogout(@jti);

-- Recuperar senha por e-mail (etapa 1) --
-- Confere CPF + e-mail e guarda o hash do codigo de 6 digitos gerado pela API, valido por p_minutos.
-- A senha atual NAO e alterada aqui: so muda quando o codigo for confirmado em AtualizarSenha.
-- Devolve o nome do usuario para a API montar o e-mail.
drop procedure if exists RecuperarSenha;
Delimiter %%
Create procedure RecuperarSenha(in p_cpf varchar(15), in p_email varchar(100), in p_codigo varchar(6), in p_minutos int)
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
			set message_text = 'CPF ou e-mail inválidos';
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
-- Call RecuperarSenha(@cpf, @email, @codigo, @minutos);

-- Atualizar senha (etapa 2) --
-- Recebe CPF, codigo recebido por e-mail, nova senha e confirmacao.
-- O codigo vale uma vez, expira e e invalidado apos 5 tentativas erradas.
drop procedure if exists AtualizarSenha;
Delimiter %%
Create procedure AtualizarSenha(in p_cpf varchar(15), in p_codigo varchar(6), in p_novaSenha varchar(64), in p_confirmacao varchar(64))
begin
	declare v_idUsuario int;
	declare v_codigo varchar(64);
	declare v_expiraEm datetime;
	declare v_tentativas int;
	declare v_senhaAtual varchar(64);

	select idUsuario, codigoRecuperacao, codigoExpiraEm, codigoTentativas, senha
	into v_idUsuario, v_codigo, v_expiraEm, v_tentativas, v_senhaAtual
	from usuario
	where cpf = p_cpf;

	-- Sem pedido de recuperacao, codigo expirado ou tentativas esgotadas
	if v_idUsuario is null or v_codigo is null or v_expiraEm < now() or v_tentativas >= 5 then
		signal sqlstate '45000'
			set message_text = 'Código de recuperação inválido ou expirado';
	end if;

	if v_codigo <> SHA2(p_codigo, 256) then
		update usuario
			set codigoTentativas = codigoTentativas + 1
			where idUsuario = v_idUsuario;

		insert into logger (mensagem)
		values (concat('Codigo de recuperacao incorreto para o usuario ', v_idUsuario));

		signal sqlstate '45000'
			set message_text = 'Código de recuperação inválido ou expirado';
	end if;

	if p_novaSenha <> p_confirmacao then
		signal sqlstate '45000'
			set message_text = 'A confirmação não confere com a nova senha';
	end if;

	if char_length(p_novaSenha) < 6 then
		signal sqlstate '45000'
			set message_text = 'A nova senha deve ter no mínimo 6 caracteres';
	end if;

	if SHA2(p_novaSenha, 256) = v_senhaAtual then
		signal sqlstate '45000'
			set message_text = 'A nova senha deve ser diferente da senha atual';
	end if;

	-- O codigo e descartado apos o uso.
	-- A trigger trg_after_update_usuario_senha registra a troca no logger e encerra as sessoes abertas.
	update usuario
		set senha = SHA2(p_novaSenha, 256),
		    codigoRecuperacao = null,
		    codigoExpiraEm = null,
		    codigoTentativas = 0
		where idUsuario = v_idUsuario;
end %%
Delimiter ;
-- Call AtualizarSenha(@cpf, @codigo, @novaSenha, @confirmacao);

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
drop procedure if exists GetQtdPacientesPorUsuario;
Delimiter %%
Create procedure GetQtdPacientesPorUsuario(in p_idUsuario  int)
begin
   select count(*) from paciente 
		where fk_idUsuario = p_idUsuario;
end %%
Delimiter ;
-- Call GetQtdPacientesPorUsuario(@id);

-- Obter Quantidade de Consultas por Paciente (somente do usuario logado) --
drop procedure if exists GetConsultasPorPacientes;
Delimiter %%
Create procedure GetConsultasPorPacientes(in p_idPaciente int, in p_idUsuario int)
begin
   select count(*) from consulta
		where fk_idPaciente = p_idPaciente
		  and fk_idUsuario = p_idUsuario;
end %%
Delimiter ;
-- Call GetConsultasPorPacientes(@id, @idUsuario);

-- Obter Tabela simples do usuario logado --
drop procedure if exists GetTableSimples;
Delimiter %%
Create procedure GetTableSimples(in p_idUsuario int)
begin
	select c.idConsulta, p.idPaciente, p.nome, p.telefone, p.cpf, c.dataConsulta
	from consulta c
	inner join paciente p on p.idPaciente = c.fk_idPaciente
	where c.fk_idUsuario = p_idUsuario
	order by c.dataConsulta;
end %%
Delimiter ;
-- Call GetTableSimples(@idUsuario);

-- Listar proximas consultas do usuario --
drop procedure if exists GetProximasConsultas;
Delimiter %%
Create procedure GetProximasConsultas(in p_idUsuario int)
begin
	select c.idConsulta, p.nome as paciente, c.dataConsulta, c.duracaoMinutos,
	       c.categoria, c.statusPagamento, c.valorConsulta
	from consulta c
	inner join paciente p on p.idPaciente = c.fk_idPaciente
	where c.fk_idUsuario = p_idUsuario
	  and c.dataConsulta >= now()
	order by c.dataConsulta;
end %%
Delimiter ;





