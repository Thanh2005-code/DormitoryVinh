using System;
using System.Collections.Generic;

namespace DormitoryVinh.Models;

public partial class Category
{
    public int Id { get; set; }

    public string Title { get; set; } = null!;

    public string? Alias { get; set; }

    public int? Position { get; set; }

    public bool? IsActive { get; set; }

    public virtual ICollection<News> News { get; set; } = new List<News>();
}
