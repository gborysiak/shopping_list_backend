using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace dotnet_api.Models
{
    public class Category
    {
        [DatabaseGenerated(DatabaseGeneratedOption.Identity)]
        public int id {  get; set; }

        // RegularExpression plutôt que StringLength : EF l'ignore, donc aucune migration
        [RegularExpression(@"[\s\S]{0,100}", ErrorMessage = "100 caractères maximum")]
        public string name { get; set; }

        // positionné côté serveur depuis le JWT, jamais lu du client
        public int OwnerId { get; set; }


    }
}
