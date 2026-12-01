using System.ComponentModel.DataAnnotations;

namespace dotnet_api.Models
{
    public class UserVM
    {
        // ces valeurs sont recopiées dans le courriel à l'administrateur : longueur limitée, pas de caractères de contrôle
        [Required, StringLength(100), RegularExpression(@"[^\p{C}]*")]
        public string name { get; set; }

        [Required, StringLength(50)]
        public string username { get; set; }

        [Required, StringLength(100)]
        public string Password { get; set; }

        [Required, StringLength(100), EmailAddress, RegularExpression(@"[^\p{C}]*")]
        public string email { get; set; }
    }
}
