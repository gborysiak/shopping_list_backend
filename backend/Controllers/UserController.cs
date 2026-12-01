using dotnet_api.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.IdentityModel.Tokens;
using System.IdentityModel.Tokens.Jwt;
using System.Net.Mail;
using System.Security.Claims;
using System.Text;

namespace dotnet_api.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    public class UserController : Controller
    {
        private readonly UserManager<User> userManager;
        private readonly SignInManager<User> signInManager;
        private readonly string secretkey;
        IConfiguration configuration;
        private readonly ILogger<UserController> logger;
        private readonly IHostEnvironment environment;

        public UserController(UserManager<User> userManager, SignInManager<User> signInManager, IConfiguration configuration, ILogger<UserController> logger, IHostEnvironment environment)
        {
            this.environment = environment;
            this.userManager = userManager;
            this.signInManager = signInManager;
            this.configuration = configuration;
            this.logger = logger;

            this.secretkey = this.configuration.GetValue<string>("SecretKey");
        }
        // invalide tous les jetons de l'utilisateur (security stamp)
        [Authorize]
        [HttpPost("logout")]
        public async Task<IActionResult> Logout()
        {
            var user = await this.userManager.GetUserAsync(User);
            if (user != null)
                await this.userManager.UpdateSecurityStampAsync(user);

            return Ok();
        }

        [EnableRateLimiting("auth")]
        [HttpPost("subscribe")]
        public async Task<IActionResult> Subscribe([FromBody] UserVM user)
        {
            User newuser = new User();

            if (!ModelState.IsValid)
                return BadRequest("Données invalides");

            newuser.UserName = user.username;
            newuser.Email =user.email;
            newuser.name = user.name;
            newuser.createdAt = DateTime.Now;
            // demande d'inscription : le compte reste bloqué tant que l'administrateur ne l'a pas activé
            newuser.LockoutEnd = DateTimeOffset.MaxValue;

            var result = await this.userManager.CreateAsync(newuser, user.Password);

            if (!result.Succeeded)
                return BadRequest("Erreur dans la création de l'utilisateur : " + string.Join(",", result.Errors.Select(error => error.Description)));

            try
            {
                await this.SendRegistrationMail(newuser);
            }
            catch (Exception ex) when (ex is SmtpException or OperationCanceledException or FormatException or IOException or UnauthorizedAccessException)
            {
                // sans courriel personne ne verrait la demande : on l'annule pour qu'elle puisse être refaite
                this.logger.LogError(ex, "Envoi du courriel d'inscription impossible");
                await this.userManager.DeleteAsync(newuser);
                return StatusCode(StatusCodes.Status503ServiceUnavailable, "Demande non envoyée, réessayez plus tard");
            }

            return Ok();
        }

        // envoi par le relais local (postfix), sans authentification
        private async Task SendRegistrationMail(User user)
        {
            var admin = this.configuration["Mail:Admin"] ?? "postmaster@borysiak.com";
            var body = $"""
                Nouvelle demande d'inscription

                Utilisateur : {user.UserName}
                Nom         : {user.name}
                Courriel    : {user.Email}

                Pour l'accepter ou la refuser : application, menu « Utilisateur ».
                """;

            const string subject = "Liste de courses : demande d'inscription";

            // développement : Mail:Directory remplace l'envoi par un fichier texte ; ignoré ailleurs
            var directory = this.configuration["Mail:Directory"];
            if (this.environment.IsDevelopment() && !string.IsNullOrWhiteSpace(directory))
            {
                var folder = Directory.CreateDirectory(Path.Combine(this.environment.ContentRootPath, directory));
                var file = Path.Combine(folder.FullName, $"inscription-{DateTime.Now:yyyyMMdd-HHmmss}-{user.Id}.txt");
                await System.IO.File.WriteAllTextAsync(file, $"À : {admin}\nObjet : {subject}\n\n{body}\n");
                this.logger.LogInformation("Demande d'inscription écrite dans {File}", file);
                return;
            }

            using var message = new MailMessage(this.configuration["Mail:From"] ?? admin, admin, subject, body);
            using var client = new SmtpClient(this.configuration["Mail:Host"] ?? "localhost", this.configuration.GetValue("Mail:Port", 25));
            using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(15));
            await client.SendMailAsync(message, timeout.Token);
        }

        [EnableRateLimiting("auth")]
        [HttpPost("login")]
        public async Task<IActionResult> Login([FromBody] LoginVM user)
        {
            if (!ModelState.IsValid)
                return BadRequest("Données invalides");

            var dbUser = await this.userManager.FindByNameAsync(user.Username);
            if (dbUser != null)
            {
                // pas de cookie Identity: l'authentification se fait uniquement par JWT
                var result = await this.signInManager.CheckPasswordSignInAsync(dbUser, user.Password, lockoutOnFailure: true);

                if (result.Succeeded)
                {
                    var roles = await this.userManager.GetRolesAsync(dbUser);
                    return Ok(new LoginResponseVM
                    {
                        Username = user.Username,
                        Token = await this.GenerateToken(dbUser, roles),
                        Roles = roles.Select(role => new { name = role }).ToArray<object>()
                    });
                }
            }

            return BadRequest("Erreur dans l'authentification de l'utilisateur");
        }

        private async Task<string> GenerateToken(User user, IList<string> roles)
        {
            var tokenHandler = new JwtSecurityTokenHandler();
            var key = Encoding.UTF8.GetBytes(this.secretkey);
            var tokenDescriptor = new SecurityTokenDescriptor
            {
                Subject = new ClaimsIdentity(new Claim[]
                {
                    new Claim(ClaimTypes.NameIdentifier, user.Id.ToString()),
                    new Claim(ClaimTypes.Name, user.UserName!),
                    new Claim(this.userManager.Options.ClaimsIdentity.SecurityStampClaimType, await this.userManager.GetSecurityStampAsync(user))
                }.Concat(roles.Select(role => new Claim(ClaimTypes.Role, role)))),
                Issuer = this.configuration["Jwt:Issuer"],
                Audience = this.configuration["Jwt:Audience"],
                Expires = DateTime.UtcNow.AddMinutes(this.configuration.GetValue("Jwt:ExpiresMinutes", 1440)),
                SigningCredentials = new SigningCredentials(new SymmetricSecurityKey(key), SecurityAlgorithms.HmacSha256Signature)
            };

            var token = tokenHandler.CreateToken(tokenDescriptor);
            return tokenHandler.WriteToken(token);
        }
    }
}
