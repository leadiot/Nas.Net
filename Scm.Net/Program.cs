using Com.Scm.Configure.Startup;
using Microsoft.Extensions.Hosting.WindowsServices;

namespace Com.Scm
{
    internal class Program
    {
        private static void Main(string[] args)
        {
            var builder = WebApplication.CreateBuilder(args);
            
            if (OperatingSystem.IsWindows())
            {
                builder.Services.AddWindowsService(options =>
                {
                    options.ServiceName = "Scm.Net";
                });
            }
            
            builder.ConfigureServices()
                .Build()
                .ConfigureMiddleware()
                .Run();
        }
    }
}