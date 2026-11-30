-- Migracao para bancos ja criados com a versao anterior do ScriptConsultaMais.sql
-- (a que tinha a constraint uq_paciente_cpf_usuario, criada por Migracao_CpfPacientePorUsuario.sql).
-- Antes: o CPF do paciente era unico por usuario (o mesmo CPF podia ser paciente de profissionais diferentes).
-- Agora: o CPF do paciente e unico no sistema inteiro e nao pode ser alterado.
--
-- 1. Rode a consulta abaixo. Se ela listar algum CPF, ele esta cadastrado para mais de um profissional:
--    resolva (exclua o paciente duplicado) antes de continuar, senao a nova constraint nao e criada.
-- 2. Rode o restante deste arquivo.
-- 3. Depois, rode de novo o bloco "Adicionar consulta" (procedure InsertConsultation) do ScriptConsultaMais.sql.

use ConsultaMais;

select cpf, count(*) as profissionais, group_concat(idPaciente) as pacientes
from paciente
group by cpf
having count(*) > 1;

alter table paciente drop index `uq_paciente_cpf_usuario`;

alter table paciente add constraint `uq_paciente_cpf` unique (`cpf`);

-- O CPF do paciente e imutavel (nenhum update pode altera-lo)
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
