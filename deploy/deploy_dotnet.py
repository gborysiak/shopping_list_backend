"""Envoie publish\\ (voir build.ps1) sur le serveur de développement par SFTP."""
import os
import socket
from pathlib import Path

import paramiko

hostName = os.environ.get("DEPLOY_HOST")
port = 49155
userName = os.environ.get("DEPLOY_USER")
password = os.environ.get("DEPLOY_PASSWORD")
key_filename = os.environ.get("DEPLOY_KEY")
print("hostname ", hostName)

remoteFilePath = "/var/www/html/shoppinglist-dev"
publish = Path(__file__).resolve().parent.parent / "publish"
# la configuration du serveur n'est jamais écrasée
exceptions = {"appsettings.json", "appsettings.Development.json"}

if not (publish / "wwwroot" / "index.html").is_file():
    raise SystemExit(f"{publish} incomplet : lancer .\\build.ps1 -Configuration Staging")

SSH_Client = paramiko.SSHClient()
# seul un serveur déjà présent dans ~/.ssh/known_hosts est accepté (voir README.md)
SSH_Client.load_system_host_keys()
# create_connection essaie toutes les adresses ; paramiko seul s'arrête sur une IPv6 muette
sock = socket.create_connection((hostName, port), timeout=10)
SSH_Client.connect(hostname=hostName, port=port, username=userName, password=password, key_filename=key_filename, sock=sock)
sftp_client = SSH_Client.open_sftp()
sftp_client.chdir(remoteFilePath)

# supprime l'ancien site (les noms des fichiers Angular changent à chaque build)
command = f"rm -rf {remoteFilePath}/wwwroot/*"
print(command)
stdin, stdout, stderr = SSH_Client.exec_command(command)
stdout.channel.recv_exit_status()  # attendre la fin avant de copier

# les dossiers parents sont listés avant leur contenu
for path in sorted(publish.rglob("*")):
    name = path.relative_to(publish).as_posix()
    if name in exceptions:
        continue
    if path.is_dir():
        try:
            sftp_client.mkdir(name)
        except IOError:
            pass  # existe déjà
    else:
        print(name)
        sftp_client.put(str(path), name)
