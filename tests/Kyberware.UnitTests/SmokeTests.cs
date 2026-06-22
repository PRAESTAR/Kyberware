using FluentAssertions;
using Kyberware.Shared.Results;

namespace Kyberware.UnitTests;

public class SmokeTests
{
    [Fact]
    public void Result_Success_IsSuccess()
    {
        var result = Result.Success();

        result.IsSuccess.Should().BeTrue();
        result.IsFailure.Should().BeFalse();
        result.Error.Should().BeNull();
    }

    [Fact]
    public void Result_Failure_CarriesError()
    {
        var error = AppError.NotFound("entity neexistuje");

        var result = Result.Failure(error);

        result.IsSuccess.Should().BeFalse();
        result.IsFailure.Should().BeTrue();
        result.Error.Should().Be(error);
        error.Kind.Should().Be(AppErrorKind.NotFound);
    }
}
