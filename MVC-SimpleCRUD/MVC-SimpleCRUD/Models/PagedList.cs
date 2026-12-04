namespace MVC_SimpleCRUD.Models;

public record PagedList<T>(List<T> Data, PagingInfo PagingInfo);
