using System;

namespace SLib23T1080015.Models.Entities
{
    /// <summary>
    /// Tác giả của đầu sách (bảng Authors).
    /// </summary>
    public class Author
    {
        public int AuthorId { get; set; }

        public string AuthorName { get; set; } = string.Empty;

        public string? Biography { get; set; }

        public DateTime? BirthDate { get; set; }

        public DateTime? DeathDate { get; set; }

        public bool IsActive { get; set; } = true;
    }
}
