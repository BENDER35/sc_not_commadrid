# Configuración del mirror bidireccional (GitHub <-> GitLab)

Este repo incluye automatización para espejo bidireccional:

- **GitHub Actions** (`.github/workflows/mirror-gitlab.yml`): empuja el repo a GitLab en cada push.
- **GitLab CI** (`.gitlab-ci.yml`): empuja el repo a GitHub en cada push.

## 1) Secrets en GitHub
En GitHub: `Settings > Secrets and variables > Actions` crear:

- `GITLAB_MIRROR_TOKEN`: token de GitLab con permiso `write_repository`
- `GITLAB_MIRROR_REPO`: `https://gitlab.com/BENDER_5000/sc_not_commadrid.git`

## 2) Variables en GitLab
En GitLab: `Settings > CI/CD > Variables` crear:

- `GITHUB_MIRROR_TOKEN` (masked/protected según convenga): token de GitHub con permiso `repo`
- `GITHUB_MIRROR_REPO`: `github.com/BENDER35/sc_not_commadrid.git`

## 3) Prueba
- Hacer un commit en GitHub y verificar que llega a GitLab.
- Hacer un commit en GitLab y verificar que llega a GitHub.

## Nota
Los tokens no se guardan en el repositorio. Si no se configuran, los workflows fallarán con un mensaje explícito.
