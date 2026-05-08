using System;
using System.Collections.Generic;

namespace DormitoryVinh.Models;

public partial class RoomReview
{
    public int Id { get; set; }

    public int RoomId { get; set; }

    public string StudentName { get; set; } = null!;

    public string? Email { get; set; }

    public string ReviewContent { get; set; } = null!;

    public int Rating { get; set; }

    public DateTime? CreatedDate { get; set; }

    public bool? IsActive { get; set; }

    public int? StudentId { get; set; }

    public virtual Room Room { get; set; } = null!;

    public virtual Student? Student { get; set; }
}
