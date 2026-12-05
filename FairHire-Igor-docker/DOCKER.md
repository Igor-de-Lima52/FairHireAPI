# Rodando o FairHire com Docker

Os arquivos abaixo ficam na **raiz do repositório**, ao lado do `FairHire.sln`:

| Arquivo | Para que serve |
|---|---|
| `Dockerfile` | Build multi-stage da API (.NET 8 SDK → runtime ASP.NET, usuário sem root, porta 8080) |
| `.dockerignore` | Deixa `bin/`, `obj/`, testes, docs e `global.json` fora da imagem |
| `docker-compose.yml` | Sobe SQL Server 2022, a API e os dados de demonstração |
| `docker/seed-demo.sql` | Cria 30 candidaturas de exemplo com perfil profissional e autodeclaração consentida |
| `docker/seed-demo.sh` | Espera a API criar o banco e então roda o SQL acima |
| `.gitattributes` | Mantém o `.sh` com quebra de linha Unix, mesmo no Windows |

## Subir tudo

```bash
docker compose up --build
```

Na primeira vez, o processo leva alguns minutos, porque precisa baixar o SQL Server e compilar a API. Quando o container `fairhire-demo-data` mostrar `Dados de demonstração inseridos.`, está pronto:

- Swagger: http://localhost:8080/swagger
- Health check: http://localhost:8080/health
- Login Admin: `demo.admin@example.test` / `FairHire!Demo2026`

A API sobe em `Development` para que o Swagger fique ligado e, ao iniciar, ela aplica as migrations, cria as vagas, os critérios, os papéis e o Admin de demonstração. Todas as senhas e chaves do compose são **apenas para desenvolvimento**.

## Só a imagem da API

Para usar um SQL Server que já existe:

```bash
docker build -t fairhire-api .
docker run -p 8080:8080 \
  -e ASPNETCORE_ENVIRONMENT=Development \
  -e Database__SeedOnStartup=true \
  -e "ConnectionStrings__DefaultConnection=Server=<host>,1433;Database=FairHireDb;User Id=<usuario>;Password=<senha>;TrustServerCertificate=True" \
  -e "Jwt__SecretKey=<pelo-menos-32-caracteres>" \
  -e Identity__DevelopmentAdmin__Email=demo.admin@example.test \
  -e "Identity__DevelopmentAdmin__Password=FairHire!Demo2026" \
  -e "Identity__DevelopmentAdmin__DisplayName=Demo Administrator" \
  fairhire-api
```

## Postman

Importe `FairHire.postman_collection.json` e o ambiente `FairHire - Docker (8080)`. Rode as pastas em ordem ou use **Run collection**: os scripts salvam os tokens e escolhem a candidatura, a vaga e a próxima etapa sozinhos.

O login aceita 5 tentativas a cada 10 minutos por IP. Cada execução completa usa 3, então espere 10 minutos entre duas execuções seguidas.

## Comandos úteis

```bash
docker compose logs -f api      # acompanhar a API
docker compose down             # parar tudo
docker compose down -v          # parar e apagar o banco (recomeça do zero)
```

**Mac com Apple Silicon (M1/M2/M3):** a imagem do SQL Server é só x86. Ative "Use Rosetta for x86/amd64 emulation" nas configurações do Docker Desktop.
