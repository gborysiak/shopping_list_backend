#!/usr/bin/env bash
# Sauvegarde la base MariaDB puis applique deploy.sql (placé à côté de ce script).
# Usage: bash update-db.sh <nom_de_la_base>
set -euo pipefail

db="${1:?Usage: bash update-db.sh <nom_de_la_base>}"
sql="$(dirname "$0")/deploy.sql"
[ -f "$sql" ] || { echo "Fichier introuvable : $sql" >&2; exit 1; }

umask 077  # la sauvegarde contient les données des utilisateurs
backup="$HOME/${db}_$(date +%Y%m%d_%H%M%S).sql"
sudo mariadb-dump --single-transaction --routines "$db" > "$backup"
echo "Sauvegarde : $backup"

# MariaDB valide chaque ALTER TABLE immédiatement : en cas d'échec, seule la sauvegarde permet de revenir en arrière
trap 'echo "ÉCHEC. Restaurer avec : sudo mariadb $db < $backup" >&2' ERR

sed -e '1s/^\xEF\xBB\xBF//' -e 's/\r$//' "$sql" | sudo mariadb "$db"   # retire le BOM UTF-8 et les CR de Windows
sudo mariadb "$db" -e 'SELECT MigrationId FROM __EFMigrationsHistory ORDER BY MigrationId'
