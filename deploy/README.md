# Scripts de déploiement et de données

| Script | Rôle | Variables d'environnement |
|---|---|---|
| `update-db.ps1` (+ `update-db.sh`) | Génère `deploy.sql` et migre la base du serveur | aucune (paramètres `-Server`, `-Database`) |
| `deploy_dotnet.py` | Envoie `..\publish` sur le serveur de développement | `DEPLOY_HOST`, `DEPLOY_USER`, `DEPLOY_PASSWORD`, `DEPLOY_KEY` (chemin de la clé privée, hors du dépôt) |
| `copy_staging_to_dev.py` | Copie les données de staging vers le développement | `DEV_USER`, `DEV_PASSWORD`, `STAGING_USER`, `STAGING_PASSWORD` |
| `update_shoppinglist.py` | Remet une liste de staging en « non acheté » | `STAGING_USER`, `STAGING_PASSWORD` |

Les identifiants viennent de variables d'environnement. Ne jamais les écrire dans ces fichiers.

`copy_staging_to_dev.py` **supprime** les données du compte de développement avant de copier.

## Vérification des serveurs

**SSH (`deploy_dotnet.py`)** : le serveur doit figurer dans `~/.ssh/known_hosts`, sinon le script s'arrête. Une fois, depuis PowerShell :

```powershell
ssh -p 49155 <utilisateur>@<serveur>
```

Comparer l'empreinte affichée avec celle du serveur (`ssh-keygen -lf /etc/ssh/ssh_host_ed25519_key.pub`, exécuté sur le serveur) avant d'accepter.

**HTTPS (`copy_staging_to_dev.py`)** : pour joindre l'API locale, exporter une fois la partie publique du certificat de développement :

```powershell
dotnet dev-certs https --export-path $HOME\.aspnet\localhost.pem --format PEM
$env:DEV_CA_BUNDLE = "$HOME\.aspnet\localhost.pem"
```
