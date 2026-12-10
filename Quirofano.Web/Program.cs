using Quirofano.Web;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddWebServices();

var app = builder.Build();

if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Error");
    app.UseHsts();
}

app.UseHttpsRedirection();

app.UseRouting();

app.UseAuthorization();

app.MapStaticAssets();
app.MapRazorPages()
   .WithStaticAssets();
app.MapHealthChecks(DependencyContainer.RutaSalud).AllowAnonymous();

app.Run();

public partial class Program;
