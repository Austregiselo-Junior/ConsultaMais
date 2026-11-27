-- Migracao para bancos ja criados com a versao anterior do ScriptConsultaMais.sql.
-- Antes: paciente.cpf era unico no sistema inteiro (cada consulta criava um paciente novo).
-- Agora: o CPF e unico por usuario (profissional), e um mesmo paciente pode ter varias consultas.
--
-- 1. Rode este arquivo uma vez.
-- 2. Depois, rode de novo o bloco "Adicionar consulta" (procedure InsertConsultation) do ScriptConsultaMais.sql.

use ConsultaMais;

-- Indice unico antigo criado pelo "cpf varchar(11) not null unique" (o MySQL o nomeia como a coluna)
alter table paciente drop index `cpf`;

alter table paciente add constraint `uq_paciente_cpf_usuario` unique (`cpf`, `fk_idUsuario`);
