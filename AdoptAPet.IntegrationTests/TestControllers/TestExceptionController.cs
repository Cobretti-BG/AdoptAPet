namespace AdoptAPet.IntegrationTests.TestControllers
{
    using Microsoft.AspNetCore.Mvc;

    public class TestExceptionController : Controller
    {
        [HttpGet]
        public IActionResult Throw()
        {
            throw new InvalidOperationException("SensitiveTestExceptionDetails123");
        }
    }
}