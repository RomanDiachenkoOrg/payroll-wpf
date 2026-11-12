using Payroll.Core.Common;
using Payroll.Core.Export;
using Payroll.Core.Security;

namespace Payroll.Tests.Common;

public class EmailAddressTests
{
    [Theory]
    [InlineData("jane.doe@acme.test", true)]
    [InlineData("  Jane@Example.com ", true)]
    [InlineData("jane@", false)]
    [InlineData("jane.acme.test", false)]
    [InlineData("", false)]
    [InlineData(null, false)]
    public void Validates_format(string? value, bool expected)
    {
        Assert.Equal(expected, EmailAddress.IsValid(value));
    }

    [Fact]
    public void Normalizes_case_and_whitespace()
    {
        Assert.Equal("jane@example.com", EmailAddress.Normalize("  Jane@Example.COM "));
    }
}

public class PasswordHasherTests
{
    private readonly PasswordHasher _sut = new(1000);

    [Fact]
    public void Verifies_correct_password()
    {
        var hash = _sut.Hash("Passw0rd!");

        Assert.True(_sut.Verify("Passw0rd!", hash));
    }

    [Fact]
    public void Rejects_wrong_password()
    {
        var hash = _sut.Hash("Passw0rd!");

        Assert.False(_sut.Verify("passw0rd!", hash));
    }

    [Theory]
    [InlineData("")]
    [InlineData("plain-text")]
    [InlineData("PBKDF2$abc$xyz$123")]
    public void Rejects_malformed_hashes(string stored)
    {
        Assert.False(_sut.Verify("Passw0rd!", stored));
    }

    [Fact]
    public void Same_password_produces_different_hashes()
    {
        Assert.NotEqual(_sut.Hash("Passw0rd!"), _sut.Hash("Passw0rd!"));
    }
}

public class CsvBuilderTests
{
    [Fact]
    public void Quotes_values_with_separators_and_quotes()
    {
        var csv = new CsvBuilder()
            .AddRow("Name", "Amount")
            .AddRow("O'Brien, Liam", 1234.5m)
            .AddRow("Say \"hi\"", null)
            .ToString();

        Assert.Equal("Name,Amount\r\n\"O'Brien, Liam\",1234.50\r\n\"Say \"\"hi\"\"\",\r\n", csv);
    }

    [Fact]
    public void Formats_dates_as_iso()
    {
        var csv = new CsvBuilder().AddRow(new DateTime(2026, 3, 9)).ToString();

        Assert.Equal("2026-03-09\r\n", csv);
    }
}
