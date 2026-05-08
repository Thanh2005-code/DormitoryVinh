using System;
using System.Collections.Generic;

namespace DormitoryVinh.Models;

public partial class Building
{
    public int Id { get; set; }

    public string Name { get; set; } = null!;

    public int? Position { get; set; }

    public string? Description { get; set; }

    public string? ImageUrl { get; set; }

    public bool IsActive { get; set; }

    public virtual ICollection<Room> Rooms { get; set; } = new List<Room>();
}
