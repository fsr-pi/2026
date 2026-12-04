namespace MVC_SimpleCRUD_Layered.Application.People;

public class PeopleIndexRequest
{
  public int Page { get; set; } = 1;

  public int PageSize { get; set; }

  public string? Sorts { get; set; }

  public string? SearchText { get; set; }
}
