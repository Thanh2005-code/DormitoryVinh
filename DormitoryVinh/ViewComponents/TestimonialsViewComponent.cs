using Microsoft.AspNetCore.Mvc;

namespace DormitoryVinh.ViewComponents
{
    public class TestimonialsViewComponent : ViewComponent
    {
        public IViewComponentResult Invoke()
        {
            return View();
        }
    }
}
