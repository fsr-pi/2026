namespace Events.MVC.Models;

public record PagedList<T>(List<T> Data, PagingInfo PagingInfo);
