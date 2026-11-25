using Mpft.ClinicSpace.Web.Configuration;

const string seedArgument = "--seed-demo";
var seedDemo = args.Contains(seedArgument);
var builder = WebApplication.CreateBuilder(args.Where(arg => arg != seedArgument).ToArray());
builder.Logging.AddClinicFileLogging();
builder.Services.AddClinicSpace();

var app = builder.Build();

if (seedDemo)
{
    await DemoStartup.SeedAsync(app);
    Console.WriteLine("Demo data is ready.");
    return;
}

if (app.Environment.IsDevelopment())
{
    await DemoStartup.PrepareAsync(app);
}

app.UseExceptionHandler(new ExceptionHandlerOptions
{
    ExceptionHandlingPath = "/Home/Error",
    // RequestExceptionHandler logs the exception with the reference displayed on the page.
    SuppressDiagnosticsCallback = _ => true
});

if (!app.Environment.IsDevelopment())
{
    app.UseHsts();
}

app.UseHttpsRedirection();
app.UseRouting();
app.UseAuthentication();
app.UseAuthorization();
app.UseStatusCodePagesWithReExecute("/Home/Problem", "?status={0}");

app.MapStaticAssets();

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}")
    .WithStaticAssets();

app.Run();

// Exposes the entry point to the MVC integration test host.
public partial class Program;
