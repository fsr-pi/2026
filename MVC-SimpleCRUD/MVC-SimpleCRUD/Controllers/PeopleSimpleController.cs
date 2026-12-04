#if POSTGRES
using Events.EF.Data.Postgres;
#else
using Events.EF.Data.MSSQL;
#endif
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using MVC_SimpleCRUD.People;

namespace MVC_SimpleCRUD.Controllers;

public class PeopleSimpleController : Controller
{
  private readonly EventsContext ctx;

  public PeopleSimpleController(EventsContext ctx)
  {
    this.ctx = ctx;
  }

  public IActionResult Index()
  {
    var people = ctx.People
                    .OrderBy(p => p.LastNameTranscription)
                    .Select(p => new PersonInfo
                    {
                      Id = p.Id,
                      FirstName = p.FirstName,
                      LastName = p.LastName,
                      FirstNameTranscription = p.FirstNameTranscription,
                      LastNameTranscription = p.LastNameTranscription,
                      BirthDate = p.BirthDate,
                      CountryName = p.CountryCodeNavigation.Name,
                    })
                    .ToList();
    return View(people);
  } 
}
