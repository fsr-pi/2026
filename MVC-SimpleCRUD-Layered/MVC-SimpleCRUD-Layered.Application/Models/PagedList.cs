namespace MVC_SimpleCRUD_Layered.Application.Models;

public record PagedList<T>(List<T> Data, PagingInfo PagingInfo);
