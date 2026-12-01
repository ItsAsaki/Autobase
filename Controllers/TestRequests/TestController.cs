using Autobase.Controllers.HttpTemplates;
using Microsoft.AspNetCore.Mvc;

namespace Autobase.Controllers.TestRequests;

[ApiController]
public class TestController : ControllerBase
{
    [HttpGet(GetTemplates.Test)]
    public TestResponse Get()
    {
        return new TestService().GetByReference("");
    }
}

public class TestResponse
{
    public required string Test { get; set; }
}
