BackOffice
=========

Projeto Angular mínimo criado para servir como BackOffice.

Como levantar com docker-compose:

```bash
# constrói imagens e sobe serviços (inclui frontoffice, api, db e backoffice)
docker compose up --build
```

O serviço `backoffice` expõe a app em http://localhost:4200 quando levantado.

Observações:
- O `docker-compose.yml` já referencia `./BackOffice` como build context.
- A imagem de desenvolvimento usa o comando `ng serve`; a primeira vez instala dependências.
