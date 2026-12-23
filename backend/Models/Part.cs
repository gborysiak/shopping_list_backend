using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace dotnet_api.Models
{
    public class Part   
    {
        [DatabaseGenerated(DatabaseGeneratedOption.Identity)]
        public int id { get; set; }
        [RegularExpression(@"[\s\S]{0,100}", ErrorMessage = "100 caractères maximum")]
        public string name { get; set; }

        public int categoryId { get; set; }
        //public Category category { get; set; }

        public DateTime dateCreated { get; set; }

        // positionné côté serveur depuis le JWT, jamais lu du client
        public int OwnerId { get; set; }


    }
}
