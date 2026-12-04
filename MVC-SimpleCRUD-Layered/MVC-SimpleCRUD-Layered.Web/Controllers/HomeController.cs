using Microsoft.AspNetCore.Mvc;

namespace MVC_SimpleCRUD_Layered.Web.Controllers;

public class HomeController : Controller
{
    public IActionResult Index()
    {
        return View();
    }   
}
