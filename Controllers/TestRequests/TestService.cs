namespace Autobase.Controllers.TestRequests;

public class TestService
{
    public TestResponse GetByReference(string reference)
    {
        var testRecord = new TestRepository().GetByReference(reference);
        return new TestResponse
        {
            Test = testRecord.Text
        };
    }
}
