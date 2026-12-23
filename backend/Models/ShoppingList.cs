using Microsoft.EntityFrameworkCore;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace dotnet_api.Models
{
    [Table("shoppinglists")]
    public class ShoppingList
    {
        [Key]
        public int Id {  get; set; }

        [Required]
        [RegularExpression(@"[\s\S]{0,100}", ErrorMessage = "100 caractères maximum")]
        public string Name { get; set; }

        // positionné côté serveur depuis le JWT, jamais lu du client
        public int OwnerId { get; set; }

        // liste mise de côté (null = active) ; positionné uniquement par les routes d'archive
        public DateTime? ArchivedAt { get; set; }

        //public ShoppingListItem[] ShoppingListItem { get; set; }
        [MaxLength(500)]
        public ICollection<ShoppingListItem> ShoppingListItem { get; set; }

        //public User[]? owners { get; set; }

        //public User[]?  sharedWith { get; set; }

        //shoppingListActions?: Action[]; /
    }
}
