using ASoftwareVersaoFisioterapiaAPI.Services.Cpf;
using ASoftwareVersaoFisioterapiaAPI.Services.SqlInjection;
using System.ComponentModel.DataAnnotations;

namespace ASoftwareVersaoFisioterapiaAPI.DTOs.Request
{
    /// <summary>
    /// Nova consulta: a procedure InsertConsultation cria o paciente (ou reaproveita o já cadastrado com
    /// o mesmo CPF para o usuário) e a consulta numa única transação.
    /// Os dados da consulta e do paciente vêm de UpdateConsultationsDTO; aqui entra só o CPF,
    /// que é informado no cadastro e não pode ser alterado depois. O usuário dono vem do token.
    /// </summary>
    public class CreateConsultationsDTO : UpdateConsultationsDTO
    {
        private string _cpf = string.Empty;

        /// <summary>Validado e salvo sem máscara.</summary>
        [Required, StringLength(11), Cpf, ValidarSqlInjection]
        public string Cpf { get => _cpf; set => _cpf = CpfAttribute.RemoverMascara(value); }
    }
}
