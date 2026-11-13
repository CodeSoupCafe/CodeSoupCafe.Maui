namespace CodeSoupCafe.Maui.Infrastructure.Models
{
  using System;

  public class ClientLeadDetails
  {
    //[JsonProperty("email")]
    public string? Email { get; set; }

    //[JsonProperty("dateCreated")]
    public DateTime DateCreated { get; set; } = DateTime.UtcNow;
  }
}