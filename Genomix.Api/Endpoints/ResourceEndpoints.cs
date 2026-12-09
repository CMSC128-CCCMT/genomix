namespace Genomix.Api.Endpoints;

public static class ResourceEndpoints
{
	public static IEndpointRouteBuilder MapResourceEndpoints(this IEndpointRouteBuilder app)
	{
		app.MapUserEndpoints();
		app.MapToolEndpoints();
		app.MapJobEndpoints();
		app.MapFileEndpoints();
		app.MapAuthEndpoints();
		app.MapWorkflowEndpoints();
		return app;
	}
}
