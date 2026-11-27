-- Migracao para bancos ja criados com a versao anterior do ScriptConsultaMais.sql.
-- Adiciona o endereco do paciente: logradouro e bairro (preenchidos pela API a partir do ViaCEP)
-- e numero (digitado pelo usuario). As colunas sao opcionais, como o cep.
--
-- 1. Rode este arquivo uma vez (os pacientes ja cadastrados ficam com as colunas novas em null).
-- 2. Depois, rode de novo no ScriptConsultaMais.sql as procedures InsertPatient, UpdatePatient,
--    InsertConsultation, UpdateConsultationById e GetAllConsultationDetail.

use ConsultaMais;

alter table paciente
	add column `logradouro` varchar(150) null after `cep`,
	add column `numero` varchar(10) null after `logradouro`,
	add column `bairro` varchar(100) null after `numero`;
