# Bonnes pratiques : gestion des secrets

**Règle de base : un secret ne doit jamais se trouver dans un fichier que git peut suivre.**
Un commit poussé sur un dépôt public est à considérer comme lu, même s'il est supprimé ensuite.

## 1. Séparer les secrets de la configuration

| Environnement | Où mettre le secret |
|---|---|
| Développement .NET | `dotnet user-secrets` (hors du dépôt, mais non chiffré) |
| Serveur Linux | `/etc/shopping-list.env`, propriétaire `root`, droits `600` |
| CI GitHub | « Actions secrets » |
| Scripts Python | variables d'environnement (voir `deploy/README.md`) |
| Angular | **aucun secret** : tout le code envoyé au navigateur est lisible |

`appsettings*.json` ne contient que des réglages sans valeur sensible.

## 2. Bloquer l'erreur avant le commit

- **Contrôle automatique** : hook `pre-commit` avec [gitleaks](https://github.com/gitleaks/gitleaks), et le même contrôle dans la CI, car un hook local se contourne. Vérifier avec un faux secret qu'un mot de passe dans une chaîne de connexion est détecté, et ajouter une règle sinon.
- **GitHub** : activer « Secret scanning » et « Push protection » dans les réglages de sécurité du dépôt. Ils reconnaissent surtout les clés de services connus et ne remplacent pas gitleaks pour un mot de passe de base.
- **`.gitignore`** : `.env`, `*.key`, `*.pem`. Il ne protège pas un fichier déjà suivi.
- **Avant chaque commit** : relire `git diff --staged` et éviter `git add -A` à l'aveugle.

### En place dans ce dépôt

| Élément | Rôle |
|---|---|
| `.githooks/pre-commit` | refuse un commit dont les changements indexés contiennent un secret |
| `.github/workflows/ci.yml` (job `secrets`) | même contrôle sur tout l'historique |
| `.gitleaks.toml` | règles par défaut et mots de passe de chaînes de connexion |
| `.gitleaksignore` | anciennes alertes de l'historique ; ne rien y ajouter pour faire passer un nouveau commit |

Après chaque nouveau clone :

```powershell
winget install Gitleaks.Gitleaks        # puis rouvrir le terminal
git config core.hooksPath .githooks
```

En cas de refus : retirer le secret du fichier. Pour un faux positif avéré, ajouter le commentaire `gitleaks:allow` sur la ligne.

## 3. Limiter les dégâts

- Un mot de passe différent par environnement et par service, généré au hasard et gardé dans un gestionnaire de mots de passe.
- Un compte de base limité aux données pour l'application (`SELECT, INSERT, UPDATE, DELETE`), voir `DOCUMENTATION.md`.
- Une base qui n'écoute que sur `127.0.0.1`.

## 4. En cas de fuite

1. Changer le secret immédiatement, avant tout le reste.
2. Mettre à jour la configuration partout où il est utilisé, puis vérifier que l'ancien est refusé.
3. Vérifier les journaux d'accès.
4. Nettoyer l'historique git seulement ensuite, si c'est utile. Cela ne remplace jamais le changement.

Changer la clé JWT (`SecretKey`) invalide tous les jetons : les utilisateurs doivent se reconnecter.
