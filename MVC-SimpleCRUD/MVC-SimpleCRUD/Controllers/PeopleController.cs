#if POSTGRES
using Events.EF.Data.Postgres;
#else
using Events.EF.Data.MSSQL;
#endif
using Events.EF.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using MVC_SimpleCRUD.Models;
using MVC_SimpleCRUD.People;
using MVC_SimpleCRUD.Util.Extensions;
using Sieve.Models;
using Sieve.Services;

namespace MVC_SimpleCRUD.Controllers;

public class PeopleController : Controller
{
  private readonly EventsContext ctx;
  private readonly ISieveProcessor sieveProcessor;
  private readonly PagingSettings pagingSettings;

  public PeopleController(EventsContext ctx, IOptionsSnapshot<PagingSettings> pagingSettings, ISieveProcessor sieveProcessor)
  {
    this.ctx = ctx;
    this.sieveProcessor = sieveProcessor;
    this.pagingSettings = pagingSettings.Value;
  }

  public async Task<IActionResult> Index(int page = 1, int pageSize = 0, string? sorts = null, string? searchText = null,
                                        CancellationToken cancellationToken = default)
  {
    if (page < 1)
    {
      page = 1;
    }

    if (pageSize <= 0)
    {
      pageSize = pagingSettings.PageSize;
    }

    sorts = sorts.NullIfWhiteSpace() ?? nameof(PersonInfo.LastNameTranscription);

    var sieveModel = new SieveModel
    {
      Page = page,
      PageSize = pageSize,
      Sorts = sorts
    };

    int totalCount = await ctx.People.CountAsync(cancellationToken);

    var query = ctx.People
                    .Select(p => new PersonInfo
                    {
                      Id = p.Id,
                      FirstName = p.FirstName,
                      LastName = p.LastName,
                      FirstNameTranscription = p.FirstNameTranscription,
                      LastNameTranscription = p.LastNameTranscription,
                      BirthDate = p.BirthDate,
                      CountryName = p.CountryCodeNavigation.Name,
                    });

    int filteredCount;
    searchText = searchText.NullIfWhiteSpace();
    if (searchText is not null)
    {
      sieveModel.Filters = $"({nameof(PersonInfo.FirstNameTranscription)}|{nameof(PersonInfo.LastNameTranscription)}|{nameof(PersonInfo.CountryName)})@=*{searchText}";
      filteredCount = await sieveProcessor.Apply(sieveModel, query, applyPagination: false, applySorting: false)
                                          .CountAsync(cancellationToken);
    }
    else
    {
      filteredCount = totalCount;
    }

    var pagingInfo = new PagingInfo
    {
      FilteredItemsCount = filteredCount,
      TotalItemsCount = totalCount,
      ItemsPerPage = pageSize,
      CurrentPage = page,
      Sorts = sorts,
      SearchText = searchText
    };

    if (pagingInfo.CurrentPage > pagingInfo.TotalPages)
    {
      page = pagingInfo.CurrentPage = pagingInfo.TotalPages;
      sieveModel.Page = page;
    }

    if (filteredCount > 0)
    {
      query = sieveProcessor.Apply(sieveModel, query);
      var people = await query.ToListAsync(cancellationToken);
      var model = new PagedList<PersonInfo>(people, pagingInfo);
      return View(model);
    }
    else
    {
      return View(new PagedList<PersonInfo>(new(), pagingInfo));
    }
  }

  [HttpGet]
  public async Task<IActionResult> Create(int page = 1, int pageSize = 0, string? sorts = null, string? searchText = null)
  {
    var model = new PersonForm
    {
      Page = page,
      PageSize = pageSize,
      Sorts = sorts,
      SearchText = searchText
    };

    await PrepareDropDownLists(model.CountryCode);
    return View(model);
  }

  [HttpPost]
  [ValidateAntiForgeryToken]
  public async Task<IActionResult> Create(PersonForm model)
  {
    if (!ModelState.IsValid)
    {
      await PrepareDropDownLists(model.CountryCode);
      return View(model);
    }

    var person = new Person();
    CopyToPerson(model, person);
    ctx.People.Add(person);

    try
    {
      await ctx.SaveChangesAsync();
      ShowToast($"Person {person.FirstNameTranscription} {person.LastNameTranscription} added.");
      return RedirectToIndex(model);
    }
    catch (DbUpdateException exc)
    {
      ModelState.AddModelError(string.Empty, exc.InnerException?.Message ?? exc.Message);
      await PrepareDropDownLists(model.CountryCode);
      return View(model);
    }
  }

  [HttpGet]
  public async Task<IActionResult> Edit(int id, int page = 1, int pageSize = 0, string? sorts = null, string? searchText = null)
  {
    var person = await ctx.People.AsNoTracking().FirstOrDefaultAsync(p => p.Id == id);
    if (person is null)
    {
      ShowToast($"Person with id {id} was not found.", Constants.ToastVariants.Danger, Constants.ToastTitles.Error);
      return RedirectToAction(nameof(Index), new { page, pageSize, sorts, searchText });
    }

    var model = CreateForm(person, page, pageSize, sorts, searchText);
    await PrepareDropDownLists(model.CountryCode);
    return View(model);
  }

  [HttpPost]
  [ValidateAntiForgeryToken]
  public async Task<IActionResult> Edit(int id, PersonForm model)
  {
    if (model.Id != id)
    {
      return BadRequest();
    }

    if (!ModelState.IsValid)
    {
      await PrepareDropDownLists(model.CountryCode);
      return View(model);
    }

    var person = await ctx.People.FindAsync(id);
    if (person is null)
    {
      ShowToast($"Person with id {id} was not found.", Constants.ToastVariants.Danger, Constants.ToastTitles.Error);
      return RedirectToIndex(model);
    }

    CopyToPerson(model, person);

    try
    {
      await ctx.SaveChangesAsync();
      ShowToast($"Person {person.FirstNameTranscription} {person.LastNameTranscription} updated.");
      return RedirectToIndex(model);
    }
    catch (DbUpdateException exc)
    {
      ModelState.AddModelError(string.Empty, exc.InnerException?.Message ?? exc.Message);
      await PrepareDropDownLists(model.CountryCode);
      return View(model);
    }
  }

  [HttpPost]
  [ValidateAntiForgeryToken]
  public async Task<IActionResult> Delete(int id, int page = 1, int pageSize = 0, string? sorts = null, string? searchText = null)
  {
    var person = await ctx.People.FindAsync(id);
    if (person is null)
    {
      ShowToast($"Person with id {id} was not found.", Constants.ToastVariants.Danger, Constants.ToastTitles.Error);
      return RedirectToAction(nameof(Index), new { page, pageSize, sorts, searchText });
    }

    string personName = $"{person.FirstNameTranscription} {person.LastNameTranscription}";
    ctx.People.Remove(person);

    try
    {
      await ctx.SaveChangesAsync();
      ShowToast($"Person {personName} deleted.");
    }
    catch (DbUpdateException exc)
    {
      ShowToast($"Person {personName} could not be deleted. {exc.InnerException?.Message ?? exc.Message}", Constants.ToastVariants.Danger, Constants.ToastTitles.Error);
    }

    return RedirectToAction(nameof(Index), new { page, pageSize, sorts, searchText });
  }

  private async Task PrepareDropDownLists(string? selectedCountryCode = null)
  {
    var countries = await ctx.Countries
                          .OrderBy(d => d.Name)
                          .Select(d => new { d.Name, d.Code })
                          .ToListAsync();

    ViewBag.Countries = new SelectList(countries, nameof(Country.Code), nameof(Country.Name), selectedCountryCode);
  }

  private static PersonForm CreateForm(Person person, int page, int pageSize, string? sorts, string? searchText)
  {
    return new PersonForm
    {
      Id = person.Id,
      FirstName = person.FirstName,
      LastName = person.LastName,
      FirstNameTranscription = person.FirstNameTranscription,
      LastNameTranscription = person.LastNameTranscription,
      AddressLine = person.AddressLine,
      PostalCode = person.PostalCode,
      City = person.City,
      AddressCountry = person.AddressCountry,
      Email = person.Email,
      ContactPhone = person.ContactPhone,
      BirthDate = person.BirthDate,
      DocumentNumber = person.DocumentNumber,
      CountryCode = person.CountryCode,
      Page = page,
      PageSize = pageSize,
      Sorts = sorts,
      SearchText = searchText
    };
  }

  private static void CopyToPerson(PersonForm model, Person person)
  {
    person.FirstName = model.FirstName.NullIfWhiteSpace();
    person.LastName = model.LastName.NullIfWhiteSpace();
    person.FirstNameTranscription = model.FirstNameTranscription;
    person.LastNameTranscription = model.LastNameTranscription;
    person.AddressLine = model.AddressLine.NullIfWhiteSpace();
    person.PostalCode = model.PostalCode.NullIfWhiteSpace();
    person.City = model.City.NullIfWhiteSpace();
    person.AddressCountry = model.AddressCountry.NullIfWhiteSpace();
    person.Email = model.Email.NullIfWhiteSpace();
    person.ContactPhone = model.ContactPhone.NullIfWhiteSpace();
    person.BirthDate = model.BirthDate!.Value;
    person.DocumentNumber = model.DocumentNumber;
    person.CountryCode = model.CountryCode;
  }

  private RedirectToActionResult RedirectToIndex(PersonForm model)
  {
    return RedirectToAction(nameof(Index), new
    {
      page = model.Page,
      pageSize = model.PageSize,
      sorts = model.Sorts,
      searchText = model.SearchText
    });
  }

  private void ShowToast(string message, string variant = Constants.ToastVariants.Success, string title = Constants.ToastTitles.Notification)
  {
    TempData[Constants.TempDataKeys.ToastMessage] = message;
    TempData[Constants.TempDataKeys.ToastVariant] = variant;
    TempData[Constants.TempDataKeys.ToastTitle] = title;
  }
}
