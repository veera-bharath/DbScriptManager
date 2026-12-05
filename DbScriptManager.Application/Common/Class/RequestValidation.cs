using System.ComponentModel.DataAnnotations;
using DbScriptManager.Domain.Constants;
using DbScriptManager.Domain.Exception;

namespace DbScriptManager.Application.Common.Class;

/// <summary>
/// Checks the DataAnnotations on a SharedKernel request. Services call this first, so every caller
/// (controllers, and later MCP tools) gets the same rules declared once on the request class.
/// </summary>
internal static class RequestValidation
{
    public static void Validate(object request)
    {
        var results = new List<ValidationResult>();
        if (Validator.TryValidateObject(request, new ValidationContext(request), results, validateAllProperties: true))
        {
            return;
        }

        var errors = results
            .SelectMany(r => r.MemberNames.DefaultIfEmpty(string.Empty), (r, member) => (member, r.ErrorMessage ?? string.Empty))
            .GroupBy(e => e.member)
            .ToDictionary(g => g.Key, g => g.Select(e => e.Item2).ToArray());

        throw new DomainBadRequestsException(GeneralConstants.ValidationFailed, errors);
    }
}
