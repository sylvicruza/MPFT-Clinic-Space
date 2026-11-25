using System.Runtime.Versioning;
using Mpft.ClinicSpace.Web.Controllers;

namespace Mpft.ClinicSpace.Web.Tests;

public class ProjectSmokeTests
{
    [Fact]
    public void WebProjectTargetsNet10()
    {
        var targetFramework = typeof(HomeController).Assembly
            .GetCustomAttributes(typeof(TargetFrameworkAttribute), inherit: false)
            .Cast<TargetFrameworkAttribute>()
            .Single();

        Assert.Equal(".NETCoreApp,Version=v10.0", targetFramework.FrameworkName);
    }
}
