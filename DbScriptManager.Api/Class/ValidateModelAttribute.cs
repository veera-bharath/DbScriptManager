using DbScriptManager.Domain.Constants;
using DbScriptManager.SharedKernel.Model.Response;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;

namespace DbScriptManager.Api.Class;

/// <summary>Turns model-binding and DataAnnotations failures into a ResponseModel 400 with field errors.</summary>
public sealed class ValidateModelAttribute : ActionFilterAttribute
{
    public override void OnActionExecuting(ActionExecutingContext context)
    {
        if (context.ModelState.IsValid)
        {
            return;
        }

        var errors = context.ModelState
            .Where(entry => entry.Value?.Errors.Count > 0)
            .ToDictionary(
                entry => entry.Key,
                entry => entry.Value!.Errors.Select(e => e.ErrorMessage).ToArray());

        context.Result = new BadRequestObjectResult(ResponseModel.FailureResponse(
            (int)GeneralConstants.ResponseErrorCode.BadRequest, GeneralConstants.ValidationFailed, errors: errors));
    }
}
