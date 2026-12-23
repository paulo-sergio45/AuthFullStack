using AuthApi.Exceptions;

namespace AuthApi.Middlewares
{
    /// <summary>Converte exceções em respostas ProblemDetails (RFC 9457).</summary>
    public class ErrorHandlerMiddleware(RequestDelegate next, ILogger<ErrorHandlerMiddleware> logger)
    {
        public async Task InvokeAsync(HttpContext httpContext)
        {
            try
            {
                await next(httpContext);
            }
            catch (Exception exception) when (!httpContext.Response.HasStarted)
            {
                var (status, message) = exception switch
                {
                    UnauthorizedException or UnauthorizedAccessException => (StatusCodes.Status401Unauthorized, exception.Message),
                    NotFoundException => (StatusCodes.Status404NotFound, exception.Message),
                    BadRequestException or SendEmailException or ArgumentsException => (StatusCodes.Status400BadRequest, exception.Message),
                    _ => (StatusCodes.Status500InternalServerError, "Ocorreu um erro inesperado. Tente novamente mais tarde."),
                };

                if (status == StatusCodes.Status500InternalServerError)
                    logger.LogError(exception, "Erro não tratado");
                else
                    logger.LogInformation("Requisição rejeitada ({Status}): {Message}", status, exception.Message);

                httpContext.Response.Clear();
                httpContext.Response.StatusCode = status;
                // nunca devolve detalhes internos (stack, mensagens do banco) em erros 500
                await httpContext.Response.WriteAsJsonAsync(new
                {
                    type = $"https://tools.ietf.org/html/rfc9110#section-15.{(status >= 500 ? "6" : "5")}",
                    title = message,
                    status,
                }, options: null, contentType: "application/problem+json");
            }
        }
    }
}
