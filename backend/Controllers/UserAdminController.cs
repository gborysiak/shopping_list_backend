using dotnet_api.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace dotnet_api.Controllers
{
    // Administration des comptes, réservée au rôle ROLE_ADMIN.
    // État d'un compte : bloqué = LockoutEnd très éloigné (le verrouillage après échecs ne dure que quelques minutes) ;
    // EmailConfirmed = « déjà validé par un administrateur », ce qui distingue une demande en attente d'un compte bloqué.
    [Route("api/User")]
    [ApiController]
    [Authorize(Roles = Role.Admin)]
    public class UserAdminController : ControllerBase
    {
        private readonly UserManager<User> userManager;
        private readonly RoleManager<Role> roleManager;

        public UserAdminController(UserManager<User> userManager, RoleManager<Role> roleManager)
        {
            this.userManager = userManager;
            this.roleManager = roleManager;
        }

        [HttpGet]
        public async Task<IActionResult> List()
        {
            var me = this.userManager.GetUserId(User);
            var admins = (await this.userManager.GetUsersInRoleAsync(Role.Admin)).Select(u => u.Id).ToHashSet();
            var users = await this.userManager.Users.AsNoTracking().OrderBy(u => u.UserName).ToListAsync();

            // projection explicite : ni hachage de mot de passe ni security stamp
            return Ok(users.Select(u => new
            {
                id = u.Id,
                username = u.UserName,
                name = u.name,
                email = u.Email,
                createdAt = u.createdAt,
                status = !IsBlocked(u) ? "active" : u.EmailConfirmed ? "blocked" : "pending",
                isAdmin = admins.Contains(u.Id),
                isSelf = u.Id.ToString() == me
            }));
        }

        // accepte une demande ou débloque un compte
        [HttpPost("{id:int}/approve")]
        public Task<IActionResult> Approve(int id) => Change(id, user =>
        {
            user.LockoutEnd = null;
            user.AccessFailedCount = 0;
            user.EmailConfirmed = true;
            return Task.FromResult(IdentityResult.Success);
        });

        [HttpPost("{id:int}/block")]
        public Task<IActionResult> Block(int id) => Change(id, user =>
        {
            user.LockoutEnabled = true;
            user.LockoutEnd = DateTimeOffset.MaxValue;
            user.EmailConfirmed = true;
            return Task.FromResult(IdentityResult.Success);
        });

        [HttpPost("{id:int}/admin")]
        public Task<IActionResult> AddAdmin(int id) => Change(id, async user =>
        {
            if (IsBlocked(user))
                return IdentityResult.Failed(new IdentityError { Description = "Compte non actif" });

            if (!await this.roleManager.RoleExistsAsync(Role.Admin))
                await this.roleManager.CreateAsync(new Role { Name = Role.Admin });

            return await this.userManager.AddToRoleAsync(user, Role.Admin);
        });

        [HttpDelete("{id:int}/admin")]
        public Task<IActionResult> RemoveAdmin(int id) => Change(id, user => this.userManager.RemoveFromRoleAsync(user, Role.Admin));

        // refuse une demande ou supprime un compte ; ses listes restent en base
        [HttpDelete("{id:int}")]
        public async Task<IActionResult> Delete(int id)
        {
            var (user, error) = await Target(id);
            if (user == null)
                return error!;

            return Result(await this.userManager.DeleteAsync(user));
        }

        private async Task<IActionResult> Change(int id, Func<User, Task<IdentityResult>> change)
        {
            var (user, error) = await Target(id);
            if (user == null)
                return error!;

            var result = await change(user);
            if (result.Succeeded)
                // enregistre le compte et révoque ses jetons : le changement s'applique tout de suite
                result = await this.userManager.UpdateSecurityStampAsync(user);

            return Result(result);
        }

        // un administrateur n'agit jamais sur son propre compte : il en reste donc toujours au moins un
        private async Task<(User?, IActionResult?)> Target(int id)
        {
            if (id.ToString() == this.userManager.GetUserId(User))
                return (null, BadRequest("Impossible sur votre propre compte"));

            var user = await this.userManager.FindByIdAsync(id.ToString());
            return user == null ? (null, NotFound()) : (user, null);
        }

        private IActionResult Result(IdentityResult result) =>
            result.Succeeded ? Ok() : BadRequest(string.Join(",", result.Errors.Select(e => e.Description)));

        private static bool IsBlocked(User user) => user.LockoutEnd > DateTimeOffset.UtcNow.AddYears(1);
    }
}
