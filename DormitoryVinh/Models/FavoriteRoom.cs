using System;
using System.Collections.Generic;

namespace DormitoryVinh.Models;

public partial class FavoriteRoom
{
    public int Id { get; set; }

    public int StudentId { get; set; }

    public int RoomId { get; set; }

    public DateTime CreatedDate { get; set; }

    public virtual Room Room { get; set; } = null!;

    public virtual Student Student { get; set; } = null!;
}
