#!/bin/bash
# Roda uma única vez, na criação do banco (docker-entrypoint-initdb.d), depois do ScriptConsultaMais.sql.
# Menor privilégio: o usuário da API só pode EXECUTAR as procedures do ConsultaMais.
# Sem SELECT/UPDATE/DELETE/DROP direto nas tabelas: se a API for invadida, o estrago fica limitado
# ao que as procedures permitem (elas rodam com as permissões de quem as criou, o root).
set -e

mysql -uroot -p"$MYSQL_ROOT_PASSWORD" <<SQL
REVOKE ALL PRIVILEGES, GRANT OPTION FROM '$MYSQL_USER'@'%';
GRANT EXECUTE ON ConsultaMais.* TO '$MYSQL_USER'@'%';
FLUSH PRIVILEGES;
SQL
