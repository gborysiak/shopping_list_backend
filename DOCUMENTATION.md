# Liste de courses : documentation technique

## 1. Vue d'ensemble

| Élément | Technologie | Emplacement |
|---|---|---|
| Frontend | Angular 21 (composants standalone), NgRx, PrimeNG 21, Tailwind, ngx-translate (fr, de, en) | `frontend/` |
| API | ASP.NET Core 10, ASP.NET Identity, JWT, EF Core 9 (Pomelo) | `backend/` |
| Base de données | MariaDB | serveur |

En production, l'API sert aussi l'application Angular depuis son dossier `wwwroot`. Il n'y a qu'un processus et qu'une origine.

```
Navigateur --HTTPS--> nginx --HTTP 127.0.0.1:5000--> API .NET --> MariaDB
                                                      ├── /api/...   contrôleurs
                                                      └── le reste   wwwroot (Angular)
```

## 2. Frontend

Les chemins de ce chapitre sont relatifs à `frontend/`.

- Démarrage : `src/main.ts`, `src/app/app.config.ts` (providers), `src/app/app.routes.ts` (routes).
- `components/` : écrans par domaine (`einkaufszettel` = liste de courses, `part` = article, `category`, `mobile`, `auth`, `settings`, `admin`, `archiv`).
- `store/` : un dossier NgRx par domaine (actions, reducer, effects, selectors).
- `service/` : appels HTTP. Les erreurs passent par `HttpErrorHandlerService`.
- `guard/` : `authGuard` (connexion requise), `roleGuard` (rôle `ROLE_ADMIN`).
- `interceptor/token-interceptor.service.ts` : ajoute le jeton ; sur un 401, efface la session et renvoie vers `/login`.
- La session (`{username, token}`) est conservée dans `localStorage['user']`.
- Adresse de l'API : `src/environments/`. `environment.ts` sert au développement ; les builds `production` et `staging` le remplacent par `environment.prod.ts` ou `environment.staging.ts` (`fileReplacements` dans `angular.json`).

## 3. API

### 3.1 Points d'entrée

Tous exigent l'en-tête `Authorization: Bearer <jeton>`, sauf `login`, `subscribe`, `forgot-password` et `reset-password`.

| Méthode | Chemin | Rôle |
|---|---|---|
| POST | `/api/User/subscribe` | Demander un compte (`name`, `username`, `password`, `email`), voir 3.5 |
| POST | `/api/User/login` | Obtenir un jeton (`username`, `password`) |
| POST | `/api/User/logout` | Révoquer tous les jetons de l'utilisateur |
| POST | `/api/User/forgot-password` | Envoyer un lien de réinitialisation (`login` : nom ou courriel) |
| POST | `/api/User/reset-password` | Changer le mot de passe (`id`, `token`, `password`) |
| GET | `/api/User` | Administrateur : lister les comptes |
| POST | `/api/User/{id}/approve`, `/api/User/{id}/block` | Administrateur : approuver ou débloquer, bloquer |
| POST, DELETE | `/api/User/{id}/admin` | Administrateur : donner ou retirer le rôle |
| DELETE | `/api/User/{id}` | Administrateur : refuser ou supprimer |
| GET, POST, PUT | `/api/Category` | Lister, créer, renommer |
| GET, DELETE | `/api/Category/{id}` | Lire, supprimer |
| GET, POST | `/api/Part` | Lister, créer |
| GET, PUT, DELETE | `/api/Part/{id}` | Lire, modifier, supprimer |
| GET, POST, PUT | `/api/ShoppingList` | Lister, créer, modifier (articles inclus) |
| GET, DELETE | `/api/ShoppingList/{id}` | Lire, supprimer |
| POST | `/api/ShoppingList/{id}/Item` | Ajouter une ligne |
| PUT, DELETE | `/api/ShoppingList/{id}/Item/{itemId}` | Modifier ou retirer une ligne |
| POST, DELETE | `/api/ShoppingList/{id}/archive` | Mettre une liste de côté, la restaurer. `GET /api/ShoppingList?archived=true` liste les listes mises de côté |
| GET, PUT | `/api/profil` | Lire et modifier son profil (`name`, `email`, `currentPassword`, `newPassword`) ; le nom de compte n'est pas modifiable |
| POST | `/api/ResetShoppingList` | Remettre toutes les lignes en « non acheté » |

`BonneAffaireController.cs` est exclu de la compilation.

### 3.2 Modèle de données

| Table | Colonnes principales |
|---|---|
| `AspNetUsers` (et tables Identity) | `Id`, `UserName`, `Email`, `name`, `createdAt`, `SecurityStamp` |
| `Categories` | `id`, `name`, `OwnerId` |
| `Parts` | `id`, `name`, `categoryId`, `dateCreated`, `OwnerId` |
| `shoppinglists` | `Id`, `Name`, `OwnerId`, `ArchivedAt` |
| `shoppinglistitem` | `Id`, `ShoppingListId`, `PartRefId`, `Quantity`, `Purchased`, `PurchaseDate` |

Chaque utilisateur ne voit et ne modifie que ses données (`OwnerId`, fixé par le serveur à partir du jeton).

### 3.3 Sécurité

- JWT signé en HS256, émetteur et audience vérifiés, durée `Jwt:ExpiresMinutes` (1440 par défaut).
- Révocation : le jeton porte le « security stamp » de l'utilisateur, vérifié en base à chaque requête.
- Verrouillage de compte après des échecs répétés (réglages Identity par défaut).
- `login`, `subscribe`, `forgot-password`, `reset-password` : 10 requêtes par minute et par adresse IP.
- Toutes les routes `/api` : 300 requêtes par minute et par utilisateur (par adresse IP sans connexion), 1 Mo par requête.
- Noms limités à 100 caractères, quantités de 0 à 100 000, 500 lignes par liste.
- En-têtes `nosniff`, `X-Frame-Options: DENY`, `Referrer-Policy`, `frame-ancestors 'none'` ; HSTS hors développement.

### 3.4 Configuration

| Clé | Variable d'environnement | Remarque |
|---|---|---|
| `SecretKey` | `SecretKey` | Obligatoire, 32 octets minimum. Jamais dans git |
| `ConnectionStrings:Default` | `ConnectionStrings__Default` | Jamais dans git |
| `AllowedHosts` | `AllowedHosts` | `localhost` par défaut : à remplacer en production |
| `Cors:Origins` | `Cors__Origins__0` | Utile seulement si le frontend est sur une autre origine |
| `Jwt:*` | `Jwt__Issuer`, `Jwt__Audience`, `Jwt__ExpiresMinutes` | Valeurs dans `appsettings.json` |
| `Mail:Admin` | `Mail__Admin` | Destinataire des demandes d'inscription (`postmaster@borysiak.com` par défaut) |
| `Mail:From` | `Mail__From` | Expéditeur (le destinataire par défaut) |
| `Mail:Host`, `Mail:Port` | `Mail__Host`, `Mail__Port` | Relais SMTP sans authentification (`localhost:25`, postfix) |
| `App:Url` | `App__Url` | Adresse publique de l'application, pour les liens des courriels. À défaut, la première valeur de `Cors:Origins` |
| `Mail:Directory` | `Mail__Directory` | Environnement `Development` seulement : écrit chaque courriel dans un fichier texte de ce dossier au lieu de l'envoyer (`mail-dev`, sous `backend/`, dans `appsettings.Development.json`). Vider la valeur pour envoyer réellement |

### 3.5 Demandes d'inscription et administration

`subscribe` crée un compte **bloqué** (`LockoutEnd` à la date maximale) et envoie un courriel à `Mail:Admin` par le relais SMTP. Si l'envoi échoue, le compte est supprimé et l'API répond 503.

Un administrateur (rôle `ROLE_ADMIN`) traite les demandes dans l'application, menu « Utilisateur » (page `/user`) : approuver, refuser, bloquer, débloquer, supprimer, donner ou retirer le rôle. Il ne peut pas agir sur son propre compte. Chaque changement révoque les jetons du compte visé. La suppression d'un compte laisse ses listes, articles et catégories en base.

Désigner le **premier administrateur** (compte existant, une seule fois), puis se reconnecter :

```sql
INSERT IGNORE INTO AspNetRoles (Name, NormalizedName, ConcurrencyStamp) VALUES ('ROLE_ADMIN', 'ROLE_ADMIN', UUID());
INSERT INTO AspNetUserRoles (UserId, RoleId)
SELECT u.Id, r.Id FROM AspNetUsers u, AspNetRoles r
WHERE u.UserName = '<utilisateur>' AND r.NormalizedName = 'ROLE_ADMIN';
```

Le demandeur reçoit un courriel quand sa demande est approuvée (pas lors d'un déblocage ni d'un refus). Si l'envoi échoue, l'approbation reste acquise et l'administrateur est averti.

### 3.6 Mot de passe oublié

Lien « Mot de passe oublié » de l'écran de connexion. La réponse est la même que le compte existe ou non ; les demandes en attente et les comptes bloqués ne reçoivent rien. Le lien `<App:Url>/reset-password#id=…&token=…` vaut une heure et une seule fois ; changer le mot de passe ferme les sessions ouvertes.

Les clés qui signent ces liens sont celles de la protection des données d'ASP.NET : si le compte du service ne peut pas les enregistrer, les liens envoyés avant un redémarrage cessent de fonctionner.

## 4. Développement

Prérequis : Node.js 24, SDK .NET 10, `dotnet tool install --global dotnet-ef --version 9.0.23`, un MariaDB accessible.

```powershell
# API (une seule fois pour les secrets)
cd C:\dev\liste_course\dotnet_api\backend
dotnet user-secrets set SecretKey "<valeur aléatoire d'au moins 32 octets>"
dotnet user-secrets set ConnectionStrings:Default "<chaîne de connexion>"
dotnet run --launch-profile https        # https://localhost:7279

# Frontend
cd C:\dev\liste_course\dotnet_api\frontend
npm ci
npm start                                # http://localhost:4200
```

Contrôles : `npm run lint`, `npx ng test --watch=false --browsers=ChromeHeadless`, `dotnet build`.

Nouvelle migration : `dotnet ef migrations add <nom>`, puis `..\deploy\update-db.ps1 -GenerateOnly`.

Secrets : après un clone, activer le contrôle avant commit (voir `SECURITE.md`).

## 5. Limites connues

- Le jeton n'est pas renouvelé : on se reconnecte après `Jwt:ExpiresMinutes` (24 h par défaut ; augmenter la valeur si nécessaire).
- Le profil ne gère pas d'avatar, et changer de courriel ne demande pas de confirmation à la nouvelle adresse.
- N'importe qui peut envoyer une demande d'inscription (10 par minute et par adresse IP) ; un administrateur les valide (voir 3.5). Pas de modification du nom ou du courriel d'un compte.
- Pas de politique CSP complète.
- Aucun test automatisé côté API.
- EF Core et `Identity.EntityFrameworkCore` restent en version 9, qui n'est plus maintenue : Pomelo n'a pas encore de version EF Core 10. Les monter ensemble dès qu'elle existe.

## 6. Déploiement sous Linux

Exemple pour Debian ou Ubuntu avec le domaine `shopping.borysiak.com`. Remplacer les valeurs entre `<…>`.

### 6.1 Adresse de l'API en production

Le build de production appelle l'adresse définie dans `src/environments/environment.prod.ts` (`https://shopping.borysiak.com/api`). Pour un autre domaine, modifier ce fichier avant de construire.

### 6.2 Préparer le serveur (une seule fois)

1. Installer le runtime **ASP.NET Core 10**. Le paquet `aspnetcore-runtime-10.0` convient s'il vient de la source qui fournit déjà .NET sur le serveur (voir la [documentation Microsoft](https://learn.microsoft.com/dotnet/core/install/linux)) ; ne pas mélanger deux sources. Sur Ubuntu 22.04 avec le dépôt `packages.microsoft.com`, qui ne le propose pas, installer à part avec le script officiel, à relancer pour chaque correctif (`apt` ne le mettra pas à jour) :

```bash
curl -fsSL https://dot.net/v1/dotnet-install.sh -o ~/dotnet-install.sh
sudo bash ~/dotnet-install.sh --channel 10.0 --runtime aspnetcore --install-dir /opt/dotnet10
```

Dans ce cas, le service utilise `/opt/dotnet10/dotnet` et la variable `DOTNET_ROOT=/opt/dotnet10`. Puis :

```bash
sudo apt install mariadb-server nginx certbot python3-certbot-nginx
sudo useradd --system --no-create-home --shell /usr/sbin/nologin shopping
sudo mkdir -p /opt/shopping-list/app
```

2. Créer la base et un compte limité aux données (les migrations passent par `sudo`) :

```sql
-- sudo mariadb
CREATE DATABASE shopping CHARACTER SET utf8mb4;
CREATE USER 'shopping'@'localhost' IDENTIFIED BY '<mot_de_passe>';
GRANT SELECT, INSERT, UPDATE, DELETE ON shopping.* TO 'shopping'@'localhost';
```

3. Créer le fichier des secrets, lisible par root seul :

```bash
sudo install -m 600 /dev/null /etc/shopping-list.env
sudo nano /etc/shopping-list.env
```

```ini
ASPNETCORE_ENVIRONMENT=Production
ASPNETCORE_URLS=http://127.0.0.1:5000
# nginx est devant : lire l'adresse IP réelle et le protocole
ASPNETCORE_FORWARDEDHEADERS_ENABLED=true
AllowedHosts=shopping.borysiak.com
Cors__Origins__0=https://shopping.borysiak.com
# générer avec : openssl rand -base64 64 | tr -d '\n'
SecretKey="<clé>"
ConnectionStrings__Default="Server=localhost;Database=shopping;User=shopping;Password=<mot_de_passe>"
```

Garder `ASPNETCORE_URLS` sur `127.0.0.1` : avec les en-têtes transférés activés, l'API ne doit pas être joignable sans passer par nginx.

4. Créer le service `/etc/systemd/system/shopping-list.service` :

```ini
[Unit]
Description=Liste de courses
After=network.target mariadb.service

[Service]
User=shopping
# indispensable : wwwroot est cherché à partir de ce dossier
WorkingDirectory=/opt/shopping-list/app
# vérifier le chemin avec : which dotnet (installation à part : /opt/dotnet10/dotnet)
ExecStart=/usr/bin/dotnet /opt/shopping-list/app/dotnet_api.dll
EnvironmentFile=/etc/shopping-list.env
Restart=on-failure
NoNewPrivileges=true
ProtectSystem=full
ProtectHome=true
PrivateTmp=true

[Install]
WantedBy=multi-user.target
```

```bash
sudo systemctl daemon-reload
sudo systemctl enable shopping-list
```

5. Configurer nginx dans `/etc/nginx/sites-available/shopping-list` :

```nginx
server {
    listen 80;
    server_name shopping.borysiak.com;

    location / {
        proxy_pass http://127.0.0.1:5000;
        proxy_set_header Host              $host;
        proxy_set_header X-Forwarded-For   $proxy_add_x_forwarded_for;
        proxy_set_header X-Forwarded-Proto $scheme;
    }
}
```

```bash
sudo ln -s /etc/nginx/sites-available/shopping-list /etc/nginx/sites-enabled/
sudo nginx -t && sudo systemctl reload nginx
sudo certbot --nginx -d shopping.borysiak.com   # certificat et redirection HTTPS
```

Le DNS du domaine doit pointer vers le serveur et les ports 80 et 443 être ouverts.

### 6.3 Livrer une version

1. **Construire** (poste Windows) :

```powershell
cd C:\dev\liste_course\dotnet_api
.\build.ps1 -Configuration Release
```

Le résultat est dans `publish\`, à la racine du dépôt. Le script le vide à chaque publication.

`-Configuration Staging` construit le même ensemble avec l'adresse de l'API de développement ; `deploy\deploy_dotnet.py` l'envoie sur ce serveur.

2. **Mettre à jour la base** (voir `deploy/update-db.ps1`) :

```powershell
cd C:\dev\liste_course\dotnet_api\deploy
.\update-db.ps1 -Server <utilisateur>@<serveur> -Database shopping
```

3. **Envoyer l'application** :

```powershell
tar -czf $env:TEMP\shopping.tar.gz -C C:\dev\liste_course\dotnet_api\publish .
scp $env:TEMP\shopping.tar.gz <utilisateur>@<serveur>:
```

4. **Installer** (serveur). La version précédente est gardée dans `app.old` :

```bash
sudo systemctl stop shopping-list
sudo rm -rf /opt/shopping-list/app.old
sudo mv /opt/shopping-list/app /opt/shopping-list/app.old
sudo mkdir /opt/shopping-list/app
sudo tar -xzf ~/shopping.tar.gz -C /opt/shopping-list/app
sudo chown -R root:root /opt/shopping-list/app
sudo chmod -R u=rwX,go=rX /opt/shopping-list/app
sudo systemctl start shopping-list
```

### 6.4 Vérifier

```bash
systemctl status shopping-list
journalctl -u shopping-list -n 50
curl -I https://shopping.borysiak.com/              # 200
curl -i https://shopping.borysiak.com/api/Category  # 401 sans jeton
```

Premier déploiement : demander un compte depuis l'écran d'inscription (mot de passe avec majuscule, minuscule, chiffre et symbole), l'activer en base (`UPDATE AspNetUsers SET LockoutEnd = NULL, EmailConfirmed = 1 WHERE UserName = '<utilisateur>';`), le désigner administrateur (voir 3.5), puis se connecter.

Si la base contenait déjà des données, les rattacher à ce compte :

```sql
SELECT Id, UserName FROM AspNetUsers;
UPDATE shoppinglists SET OwnerId = <id> WHERE OwnerId = 0;
UPDATE Parts         SET OwnerId = <id> WHERE OwnerId = 0;
UPDATE Categories    SET OwnerId = <id> WHERE OwnerId = 0;
```

### 6.5 Revenir en arrière

```bash
sudo systemctl stop shopping-list
sudo mv /opt/shopping-list/app /opt/shopping-list/app.failed
sudo mv /opt/shopping-list/app.old /opt/shopping-list/app
sudo systemctl start shopping-list
```

Si la base a été modifiée, restaurer aussi la sauvegarde créée par `update-db.sh` : `sudo mariadb shopping < ~/<sauvegarde>.sql`.

### 6.6 Dépannage

| Symptôme | Cause probable |
|---|---|
| Réponse 400 sur toutes les pages | `AllowedHosts` ne correspond pas au domaine, ou nginx ne transmet pas `Host` |
| 502 Bad Gateway | Service arrêté : lire `journalctl -u shopping-list` |
| `SecretKey manquante` ou `trop courte` | `/etc/shopping-list.env` incomplet |
| La page s'affiche mais la connexion échoue, appels vers `localhost:7279` | Build non fait en `production`, ou anciens fichiers livrés (voir 6.1 et 6.3) |
| Page blanche, `index.html` introuvable | `WorkingDirectory` incorrect |
| 429 pour tous les utilisateurs | `ASPNETCORE_FORWARDEDHEADERS_ENABLED` absent |

### 6.7 Serveur de développement : passage à .NET 10

Serveur Ubuntu 22.04, service `dotnet-api-dev`, application dans `/var/www/html/shoppinglist-dev`, API sur `127.0.0.1:8010` derrière nginx (`shopping-dev.borysiak.com`). À faire une seule fois, dans cet ordre.

1. Installer le runtime dans `/opt/dotnet10` (voir 6.2).

2. Créer `/etc/shopping-list-dev.env` (`sudo install -m 600 /dev/null /etc/shopping-list-dev.env`, puis `sudo nano`). La chaîne de connexion est celle de l'actuel `appsettings.json` du serveur :

```ini
ASPNETCORE_URLS=http://127.0.0.1:8010
ASPNETCORE_FORWARDEDHEADERS_ENABLED=true
AllowedHosts=shopping-dev.borysiak.com
Cors__Origins__0=https://shopping-dev.borysiak.com
Jwt__Issuer=dotnet_api
Jwt__Audience=shopping-list
# nouvelle clé : openssl rand -base64 64 | tr -d '\n'
SecretKey="<clé>"
ConnectionStrings__Default="<chaîne de connexion>"
```

3. Sauvegarder l'application, puis arrêter le service :

```bash
sudo cp -a /var/www/html/shoppinglist-dev ~/shoppinglist-dev.old
sudo systemctl stop dotnet-api-dev
```

4. Mettre à jour la base (`deploy/update-db.ps1`, étape 2 de la section 6.3), puis construire et envoyer depuis Windows :

```powershell
.\build.ps1 -Configuration Staging
python .\deploy\deploy_dotnet.py
```

5. Adapter le service avec `sudo systemctl edit dotnet-api-dev` :

```ini
[Service]
EnvironmentFile=/etc/shopping-list-dev.env
Environment=DOTNET_ROOT=/opt/dotnet10
# le serveur est public : jamais en Development (détails d'erreurs, description de l'API, pas de HSTS)
Environment=ASPNETCORE_ENVIRONMENT=Staging
ExecStart=
ExecStart=/opt/dotnet10/dotnet /var/www/html/shoppinglist-dev/dotnet_api.dll
NoNewPrivileges=true
ProtectSystem=full
ProtectHome=true
PrivateTmp=true
```

Ne pas définir `ASPNETCORE_ENVIRONMENT` dans `/etc/shopping-list-dev.env` : cette valeur l'emporterait sur celle du service.

6. Démarrer et vérifier (les utilisateurs doivent se reconnecter) :

```bash
sudo systemctl start dotnet-api-dev
journalctl -u dotnet-api-dev -n 50
curl -i https://shopping-dev.borysiak.com/api/Category   # 401 sans jeton
```

Ensuite, retirer les secrets de `/var/www/html/shoppinglist-dev/appsettings.json` : les variables les remplacent.

Retour arrière : `sudo systemctl revert dotnet-api-dev`, remettre le dossier sauvegardé, puis `sudo systemctl restart dotnet-api-dev`. Restaurer aussi la base si elle a été migrée (voir 6.5).

### 6.8 Serveur de développement : livrer une version

Backend et frontend partent ensemble : `build.ps1` place Angular dans le `wwwroot` de l'API.

#### Préparation (une seule fois)

Sur le poste Windows : `pip install paramiko`, et dans `~\.ssh\config` (utilisé par `ssh` et `scp`, donc par `update-db.ps1`) :

```text
Host <serveur>
    Port 49155
```

Sur le serveur, donner le dossier au compte de déploiement, lisible par le service. Le dossier est sous `/var/www/html` : **nginx (`www-data`) ne doit pas pouvoir le lire**, sinon `appsettings.json` est téléchargeable. Le service tourne donc sous un compte à part :

```bash
id shopping || sudo useradd --system --no-create-home --shell /usr/sbin/nologin shopping
sudo chown -R <utilisateur>:shopping /var/www/html/shoppinglist-dev
sudo chmod -R u=rwX,g=rX,o= /var/www/html/shoppinglist-dev
sudo find /var/www/html/shoppinglist-dev -type d -exec chmod g+s {} +
```

Puis `sudo systemctl edit dotnet-api-dev`, ajouter ce qui suit et redémarrer le service :

```ini
[Service]
User=shopping
Group=shopping
# dossier des clés qui signent les liens « mot de passe oublié »
StateDirectory=shopping-list-dev
Environment=HOME=/var/lib/shopping-list-dev
```

Vérifier avec l'adresse du site servi depuis `/var/www/html` : la réponse doit être 403 ou 404.

```bash
curl -s -o /dev/null -w "%{http_code}\n" https://<domaine>/shoppinglist-dev/appsettings.json
```

#### À chaque version

1. **Construire** (Windows, à la racine du dépôt) :

```powershell
.\build.ps1 -Configuration Staging
```

2. **Arrêter et sauvegarder** (serveur) :

```bash
sudo systemctl stop dotnet-api-dev
sudo cp -a /var/www/html/shoppinglist-dev ~/shoppinglist-dev.$(date +%F-%H%M)
```

3. **Mettre à jour la base** (Windows), avant de démarrer la nouvelle version :

```powershell
.\deploy\update-db.ps1 -Server <utilisateur>@<serveur> -Database <base>
```

La base est sauvegardée d'abord, dans le dossier personnel du serveur.

4. **Envoyer** (Windows) :

```powershell
$env:DEPLOY_HOST = '<serveur>'
$env:DEPLOY_USER = '<utilisateur>'
$env:DEPLOY_PASSWORD = Read-Host -MaskInput 'Mot de passe SSH'   # ou $env:DEPLOY_KEY = '<chemin de la clé privée>'
python .\deploy\deploy_dotnet.py
Remove-Item Env:DEPLOY_PASSWORD
```

Le script vide `wwwroot`, puis copie `publish\`. Les `appsettings*.json` du serveur sont conservés.

5. **Démarrer et vérifier** (serveur) :

```bash
sudo systemctl start dotnet-api-dev
systemctl is-active dotnet-api-dev
journalctl -u dotnet-api-dev -n 50
curl -i https://shopping-dev.borysiak.com/api/Category   # 401 sans jeton
curl https://shopping-dev.borysiak.com/robots.txt        # Disallow: /
```

Puis, dans le navigateur : connexion, listes, archive, profil, mot de passe oublié.

#### Retour arrière

```bash
sudo systemctl stop dotnet-api-dev
sudo mv /var/www/html/shoppinglist-dev ~/shoppinglist-dev.failed
sudo cp -a ~/shoppinglist-dev.<date> /var/www/html/shoppinglist-dev
sudo systemctl start dotnet-api-dev
```

Une colonne ajoutée en base peut rester ; restaurer la base seulement si la migration a modifié ou supprimé des données (voir 6.5). Les sauvegardes contiennent la configuration et les données : supprimer les anciennes.

#### Mise à jour de .NET (correctifs)

Les paquets du projet ne mettent pas à jour le runtime du serveur :

```bash
sudo bash ~/dotnet-install.sh --channel 10.0 --runtime aspnetcore --install-dir /opt/dotnet10
sudo systemctl restart dotnet-api-dev
/opt/dotnet10/dotnet --list-runtimes
```

#### Dépannage du déploiement

| Message | Cause et correction |
|---|---|
| `Database` ne correspond pas au modèle | Nom limité aux lettres, chiffres, `_` et `-` |
| `not found in known_hosts` | Se connecter une fois avec `ssh` (voir `deploy/README.md`) |
| `TimeoutError` (WinError 10060) | Port 49155 injoignable ; vérifier le pare-feu (l'IPv6 et l'IPv4 sont essayées) |
| `AuthenticationException` | `DEPLOY_PASSWORD` ou `DEPLOY_KEY` absent ou refusé |
| `PermissionError: [Errno 13]` | Droits du dossier : voir Préparation |

Après un envoi interrompu, `wwwroot` est incomplet : relancer le script ou revenir en arrière.
