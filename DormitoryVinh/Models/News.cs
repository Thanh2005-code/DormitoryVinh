using System;
using System.Collections.Generic;

namespace DormitoryVinh.Models;

public partial class News
{
    public int Id { get; set; }

    public string Title { get; set; } = null!;

    public string? Alias { get; set; }

    public int? CategoryId { get; set; }

    public int? AccountId { get; set; }

    public string? ShortDescription { get; set; }

    public string? ContentDetail { get; set; }

    public string? ImageUrl { get; set; }

    public bool? IsFeatured { get; set; }

    public bool? IsActive { get; set; }

    public int? ViewsCount { get; set; }

    public DateTime? CreatedDate { get; set; }

    public virtual Account? Account { get; set; }

    public virtual Category? Category { get; set; }

    public virtual ICollection<NewsComment> NewsComments { get; set; } = new List<NewsComment>();
}
