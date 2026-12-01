using Microsoft.AspNetCore.Identity;

namespace dotnet_api.Models
{
    public class Role : IdentityRole<int>
    {
        // même nom que dans le frontend (ROLE_NAME.ROLE_ADMIN)
        public const string Admin = "ROLE_ADMIN";
    }
}
