namespace Autobase.Controllers.TestRequests;

public class TestRepository
{
    private readonly Dictionary<string, TestRecord> _storage = new();

    public TestRepository()
    {
        _storage.Add("", new TestRecord
        {
            Text = "Made by Asaki (あさき)",
            Reference = "0000"
        });
    }

    public TestRecord GetByReference(string reference)
    {
        if (_storage.TryGetValue(reference, out var record))
            return record;

        throw new KeyNotFoundException("Could not find reference");
    }
}

public class TestRecord
{
    public required string Reference { get; set; }
    public required string Text { get; set; }
}