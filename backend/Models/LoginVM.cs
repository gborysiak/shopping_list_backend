namespace dotnet_api.Models
{
    public class LoginVM
    {
        public string Username { get; set; }
        public string Password { get; set; }
    }

    public class LoginResponseVM
    {
        public string Username { get; set; }
        public string Token { get; set; }
        public string? Name { get; set; }
        public string? Email { get; set; }
        // [{ name }] : sert au frontend à afficher l'administration ; l'API vérifie les rôles dans le jeton
        public object[] Roles { get; set; } = [];
    }
}
