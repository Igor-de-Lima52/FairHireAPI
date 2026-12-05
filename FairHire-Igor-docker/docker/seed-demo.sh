#!/bin/bash
# Espera a API criar o banco (migrations + vagas) e então insere os dados de demonstração.
set -u

if [ -x /opt/mssql-tools18/bin/sqlcmd ]; then
  SQLCMD="/opt/mssql-tools18/bin/sqlcmd -C"
else
  SQLCMD="/opt/mssql-tools/bin/sqlcmd"
fi

tr -d '\r' < /scripts/seed-demo.sql > /tmp/seed-demo.sql

for tentativa in $(seq 1 60); do
  if $SQLCMD -S sqlserver -U sa -P "$MSSQL_SA_PASSWORD" -d FairHireDb -I -b -i /tmp/seed-demo.sql; then
    echo "Dados de demonstração inseridos."
    exit 0
  fi
  echo "Banco ainda não está pronto (tentativa $tentativa/60). Aguardando 5s..."
  sleep 5
done

echo "Não foi possível inserir os dados de demonstração."
exit 1
