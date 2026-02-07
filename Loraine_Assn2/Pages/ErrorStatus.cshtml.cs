using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace Loraine_Assn2.Pages
{
    public class ErrorStatusModel : PageModel
    {
        public int StatusCode { get; set; }

        public void OnGet(string? code)
        {
            if (int.TryParse(code, out int statusCode))
            {
                StatusCode = statusCode;
            }
            else
            {
                StatusCode = 500;
            }

            Response.StatusCode = StatusCode;
        }
    }
}
