using Microsoft.AspNetCore.Http;
using System.Text.Json;
using Soenneker.Tests.Unit;

namespace Soenneker.Extensions.Dictionaries.IHeader.Tests;

public sealed class IHeaderDictionaryExtensionTests : UnitTest
{
    [Test]
    public async System.Threading.Tasks.Task SerializesSingleAndMultipleValues()
    {
        var headers = new HeaderDictionary { ["X-One"] = "one", ["X-Many"] = new[] { "two", "three" } };
        using var result = JsonDocument.Parse(headers.ToJsonString());
        await Assert.That(result.RootElement.GetProperty("X-One").GetString()).IsEqualTo("one");
        await Assert.That(result.RootElement.GetProperty("X-Many")[1].GetString()).IsEqualTo("three");
    }

    [Test]
    public async System.Threading.Tasks.Task Escapes_keys_and_preserves_null_single_values()
    {
        var headers = new HeaderDictionary { ["X-\"key"] = "a\nb", ["X-Null"] = new string?[] { null } };
        using var result = JsonDocument.Parse(headers.ToJsonString());
        await Assert.That(result.RootElement.GetProperty("X-\"key").GetString()).IsEqualTo("a\nb");
        await Assert.That(result.RootElement.GetProperty("X-Null").ValueKind).IsEqualTo(JsonValueKind.Null);
    }
}
