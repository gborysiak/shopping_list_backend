using dotnet_api.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using System.ComponentModel.DataAnnotations;

namespace dotnet_api.Controllers
{
    public class ProfilVM
    {
        [Required, StringLength(100), RegularExpression(@"[^\p{C}]*")]
        public string name { get; set; } = "";

        [Required, StringLength(100), EmailAddress, RegularExpression(@"[^\p{C}]*")]
        public string email { get; set; } = "";

        [Required, StringLength(100)]
        public string currentPassword { get; set; } = "";

        // vide : le mot de passe ne change pas
        [StringLength(100)]
        public string? newPassword { get; set; }
    }

    // profil de l'utilisateur connecté ; le nom de compte n'est pas modifiable
    [Route("api/profil")]
    [ApiController]
    [Authorize]
    public class ProfilController : ControllerBase
    {
        private readonly UserManager<User> userManager;
        private readonly SignInManager<User> signInManager;

        public ProfilController(UserManager<User> userManager, SignInManager<User> signInManager)
        {
            this.userManager = userManager;
            this.signInManager = signInManager;
        }

        [HttpGet]
        public async Task<IActionResult> Get()
        {
            var user = (await this.userManager.GetUserAsync(User))!;
            return Ok(new { username = user.UserName, name = user.name, email = user.Email });
        }

        [EnableRateLimiting("auth")]
        [HttpPut]
        public async Task<IActionResult> Update([FromBody] ProfilVM profil)
        {
            var user = (await this.userManager.GetUserAsync(User))!;

            // exigé pour tout changement : le courriel permet de réinitialiser le mot de passe,
            // un jeton volé ne doit pas suffire à prendre le compte
            var check = await this.signInManager.CheckPasswordSignInAsync(user, profil.currentPassword, lockoutOnFailure: true);
            if (!check.Succeeded)
                return BadRequest("Mot de passe actuel incorrect");

            var passwordChanged = !string.IsNullOrEmpty(profil.newPassword);
            if (passwordChanged)
            {
                // change le security stamp : tous les jetons sont révoqués, il faudra se reconnecter
                var changed = await this.userManager.ChangePasswordAsync(user, profil.currentPassword, profil.newPassword!);
                if (!changed.Succeeded)
                    return BadRequest(string.Join(",", changed.Errors.Select(e => e.Description)));
            }

            user.name = profil.name;
            // affecté directement : SetEmailAsync remettrait EmailConfirmed (compte validé par l'administrateur) à faux
            user.Email = profil.email;
            var result = await this.userManager.UpdateAsync(user);
            if (!result.Succeeded)
                return BadRequest(string.Join(",", result.Errors.Select(e => e.Description)));

            return Ok(new { passwordChanged });
        }
    }
}
