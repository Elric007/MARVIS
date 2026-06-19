using System;
using System.Collections.Generic;

namespace MARVIS.Domain.Entities;

public class Conversation : BaseEntity
{
    public string Title { get; set; } = "New Conversation";
    public string UserId { get; set; } = string.Empty;
    public ICollection<Message> Messages { get; set; } = new List<Message>();
}
