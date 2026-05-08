using System;
using System.Collections.Generic;

namespace DormitoryVinh.Models;

public partial class Incident
{
    public int Id { get; set; }

    public int StudentId { get; set; }

    public int RoomId { get; set; }

    public string Title { get; set; } = null!;

    public string Description { get; set; } = null!;

    public DateTime CreatedDate { get; set; }

    public int Status { get; set; }

    public string? Subject { get; set; }

    public virtual Room Room { get; set; } = null!;

    public virtual Student Student { get; set; } = null!;
}
