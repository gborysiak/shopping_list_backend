using System.Net.Mail;

namespace dotnet_api.Services
{
    // Courriels liés aux comptes, par le relais local (postfix) sans authentification.
    public class AccountMailer(IConfiguration configuration, IHostEnvironment environment, ILogger<AccountMailer> logger)
    {
        public string Admin => configuration["Mail:Admin"] ?? "postmaster@borysiak.com";

        // adresse publique de l'application, pour les liens ; jamais déduite de la requête (Host falsifiable)
        public string? AppUrl => (configuration["App:Url"] ?? configuration["Cors:Origins:0"])?.TrimEnd('/');

        // renvoie false (et journalise) si le message n'a pas pu partir
        public async Task<bool> TrySend(string to, string subject, string body)
        {
            try
            {
                // développement : Mail:Directory remplace l'envoi par un fichier texte ; ignoré ailleurs
                var directory = configuration["Mail:Directory"];
                if (environment.IsDevelopment() && !string.IsNullOrWhiteSpace(directory))
                {
                    var folder = Directory.CreateDirectory(Path.Combine(environment.ContentRootPath, directory));
                    var file = Path.Combine(folder.FullName, $"mail-{DateTime.Now:yyyyMMdd-HHmmss}-{Guid.NewGuid():N}.txt");
                    await File.WriteAllTextAsync(file, $"À : {to}\nObjet : {subject}\n\n{body}\n");
                    logger.LogInformation("Courriel écrit dans {File}", file);
                    return true;
                }

                using var message = new MailMessage(configuration["Mail:From"] ?? Admin, to, subject, body);
                using var client = new SmtpClient(configuration["Mail:Host"] ?? "localhost", configuration.GetValue("Mail:Port", 25));
                using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(15));
                await client.SendMailAsync(message, timeout.Token);
                return true;
            }
            catch (Exception ex) when (ex is SmtpException or OperationCanceledException or FormatException
                or ArgumentException or IOException or UnauthorizedAccessException)
            {
                logger.LogError(ex, "Envoi d'un courriel impossible");
                return false;
            }
        }
    }
}
