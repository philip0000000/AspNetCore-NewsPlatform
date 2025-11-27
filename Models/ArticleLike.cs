using System.ComponentModel.DataAnnotations;

namespace AFHP_NewsSite.Models
{
    // One row = one user liking one article.
    // Stops user from liking two times.
    public class ArticleLike
    {
        [Key]
        public int Id { get; set; }

        // The article that gets liked
        public int ArticleId { get; set; }
        public Article Article { get; set; }

        // The user who liked the article
        public string UserId { get; set; }
        public ApplicationUser User { get; set; }
    }
}
