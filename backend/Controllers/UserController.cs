using dotnet_api.Models;
using dotnet_api.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.AspNetCore.WebUtilities;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using System.IdentityModel.Tokens.Jwt;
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
        private readonly AccountMailer mailer;

        public UserController(UserManager<User> userManager, SignInManager<User> signInManager, IConfiguration configuration, ILogger<UserController> logger, AccountMailer mailer)
        {
            this.mailer = mailer;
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

            var body = $"""
                Nouvelle demande d'inscription

                Utilisateur : {newuser.UserName}
                Nom         : {newuser.name}
                Courriel    : {newuser.Email}

                Pour l'accepter ou la refuser : application, menu « Utilisateur ».
                """;

            if (!await this.mailer.TrySend(this.mailer.Admin, "Liste de courses : demande d'inscription", body))
            {
                // sans courriel personne ne verrait la demande : on l'annule pour qu'elle puisse être refaite
                await this.userManager.DeleteAsync(newuser);
                return StatusCode(StatusCodes.Status503ServiceUnavailable, "Demande non envoyée, réessayez plus tard");
            }

            return Ok();
        }

        // mot de passe oublié : réponse identique que le compte existe ou non
        [EnableRateLimiting("auth")]
        [HttpPost("forgot-password")]
        public async Task<IActionResult> ForgotPassword([FromBody] ForgotPasswordVM request)
        {
            var url = this.mailer.AppUrl;
            if (url == null)
            {
                this.logger.LogError("App:Url non configurée : impossible d'envoyer un lien de réinitialisation");
                return Ok();
            }

            var name = this.userManager.NormalizeName(request.login);
            var email = this.userManager.NormalizeEmail(request.login);
            var users = await this.userManager.Users
                .Where(u => u.NormalizedUserName == name || u.NormalizedEmail == email)
                .Take(5)
                .ToListAsync();

            // ni les demandes en attente ni les comptes bloqués
            foreach (var user in users.Where(u => !u.IsBlocked() && u.Email != null))
            {
                var token = WebEncoders.Base64UrlEncode(Encoding.UTF8.GetBytes(await this.userManager.GeneratePasswordResetTokenAsync(user)));
                // après # : le jeton n'est pas envoyé au serveur web, donc absent de ses journaux
                var body = $"""
                    Bonjour {user.name},

                    Pour choisir un nouveau mot de passe du compte « {user.UserName} » (lien valable une heure) :
                    {url}/reset-password#id={user.Id}&token={token}

                    Si vous n'avez rien demandé, ignorez ce message.
                    """;
                var to = user.Email!;
                // sans attendre : la durée de la réponse ne révèle pas si le compte existe
                _ = Task.Run(() => this.mailer.TrySend(to, "Liste de courses : nouveau mot de passe", body));
            }

            return Ok();
        }

        [EnableRateLimiting("auth")]
        [HttpPost("reset-password")]
        public async Task<IActionResult> ResetPassword([FromBody] ResetPasswordVM request)
        {
            const string invalid = "Lien invalide ou expiré";
            var user = await this.userManager.FindByIdAsync(request.id.ToString());
            if (user == null || user.IsBlocked())
                return BadRequest(invalid);

            string token;
            try
            {
                token = Encoding.UTF8.GetString(WebEncoders.Base64UrlDecode(request.token));
            }
            catch (FormatException)
            {
                return BadRequest(invalid);
            }

            // change aussi le security stamp : les sessions ouvertes et ce lien ne sont plus valables
            var result = await this.userManager.ResetPasswordAsync(user, token, request.password);
            if (!result.Succeeded)
                return BadRequest(result.Errors.Any(e => e.Code == "InvalidToken")
                    ? invalid
                    : string.Join(",", result.Errors.Select(e => e.Description)));

            // lève un verrouillage temporaire dû à des essais ratés
            await this.userManager.SetLockoutEndDateAsync(user, null);
            await this.userManager.ResetAccessFailedCountAsync(user);

            return Ok();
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
                        Name = dbUser.name,
                        Email = dbUser.Email,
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
