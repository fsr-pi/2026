using Microsoft.AspNetCore.Mvc;

namespace MVC_SimpleCRUD.Controllers;

public class HomeController : Controller
{
    public IActionResult Index()
    {
        return View();
    }   
}
