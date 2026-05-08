using System;
using System.Collections.Generic;

namespace DormitoryVinh.Models;

public partial class Contract
{
    public int Id { get; set; }

    public string? ContractCode { get; set; }

    public int StudentId { get; set; }

    public int RoomId { get; set; }

    public DateTime StartDate { get; set; }

    public DateTime EndDate { get; set; }

    public DateTime CreatedDate { get; set; }

    public int Status { get; set; }

    public int? ApprovedBy { get; set; }

    public string? Note { get; set; }

    public virtual Account? ApprovedByNavigation { get; set; }

    public virtual Room Room { get; set; } = null!;

    public virtual Student Student { get; set; } = null!;
}
