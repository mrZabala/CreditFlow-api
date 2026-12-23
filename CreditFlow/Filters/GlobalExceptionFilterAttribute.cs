using CreditFlow.Common.Exceptions;
using CreditFlow.Common.Models;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;
using Microsoft.Extensions.Logging;
using Microsoft.EntityFrameworkCore;
using System;
using System.Collections.Generic;
using System.Net;

namespace CreditFlow.Filters
{
    public class GlobalExceptionFilterAttribute : ExceptionFilterAttribute
    {
        private readonly ILogger<GlobalExceptionFilterAttribute> _logger;

        public GlobalExceptionFilterAttribute(ILogger<GlobalExceptionFilterAttribute> logger)
        {
            _logger = logger;
        }

        public override void OnException(ExceptionContext context)
        {
            var exception = context.Exception;
            var path = context.HttpContext.Request.Path;
            var method = context.HttpContext.Request.Method;

            ErrorResponse errorResponse;
            int statusCode;

            switch (exception)
            {
                case DbUpdateConcurrencyException:
                    statusCode = StatusCodes.Status409Conflict;
                    errorResponse = new ErrorResponse
                    {
                        Code = "ERR_CONCURRENCY",
                        Message = "El registro fue modificado por otro usuario. Recarga los datos e intenta nuevamente.",
                        StatusCode = statusCode
                    };
                    _logger.LogWarning(exception, "Conflicto de concurrencia en {Method} {Path}", method, path);
                    break;
                // 1. Errores controlados de reglas de negocio (lanzados con ErrorCatalog o BusinessException)
                case BusinessException businessEx:
                    statusCode = (int)businessEx.StatusCode;
                    errorResponse = new ErrorResponse
                    {
                        Code = businessEx.Code,
                        Message = businessEx.Message,
                        StatusCode = statusCode
                    };
                    _logger.LogWarning(
                        "Error de negocio en {Method} {Path} | Código: {Code} | Mensaje: {Message}",
                        method, path, businessEx.Code, businessEx.Message);
                    break;

                // 2. Registros no encontrados desde repositorio genérico
                case KeyNotFoundException notFoundEx:
                    statusCode = StatusCodes.Status404NotFound;
                    errorResponse = new ErrorResponse
                    {
                        Code = "ERR_NOT_FOUND",
                        Message = notFoundEx.Message,
                        StatusCode = statusCode
                    };
                    _logger.LogWarning("Recurso no encontrado en {Method} {Path}: {Message}", method, path, notFoundEx.Message);
                    break;

                // 3. Errores inesperados de infraestructura, SQL Server o código
                default:
                    statusCode = StatusCodes.Status500InternalServerError;
                    errorResponse = new ErrorResponse
                    {
                        Code = "ERR_INTERNAL_SERVER",
                        Message = "Ha ocurrido un error interno inesperado al procesar la solicitud.",
                        StatusCode = statusCode
                    };
                    _logger.LogError(
                        exception,
                        "Excepción no controlada en {Method} {Path}",
                        method, path);
                    break;
            }

            context.Result = new ObjectResult(errorResponse)
            {
                StatusCode = statusCode
            };

            // Indica a ASP.NET Core que la excepción ya fue manejada y no debe propagarse
            context.ExceptionHandled = true;
        }
    }
}