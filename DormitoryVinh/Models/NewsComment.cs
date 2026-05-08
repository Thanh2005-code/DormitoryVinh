using System;
using System.Collections.Generic;

namespace DormitoryVinh.Models;

public partial class NewsComment
{
    public int Id { get; set; }

    public int NewsId { get; set; }

    public string CommenterName { get; set; } = null!;

    public string? Email { get; set; }

    public string CommentDetail { get; set; } = null!;

    public DateTime? CreatedDate { get; set; }

    public bool? IsActive { get; set; }

    public virtual News News { get; set; } = null!;
}
