using HelloWorld.Grains;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Orleans;
using Orleans.Configuration;
using Orleans.Hosting;
using System.Net;
using System.Threading.Tasks;

namespace OrleansSiloHost
{
    using Orleans.Persistence.Migration;

    public class Program
    {
        public static Task Main(string[] args)
        {
            return new HostBuilder()
                .UseOrleans(builder =>
                {
                    builder
                        .UseLocalhostClustering()
                        .Configure<ClusterOptions>(options =>
                        {
                            options.ClusterId = "dev";
                            options.ServiceId = "HelloWorldApp";
                        })
                        .Configure<EndpointOptions>(options => options.AdvertisedIPAddress = IPAddress.Loopback)
                        .ConfigureApplicationParts(parts => parts.AddApplicationPart(typeof(HelloArchiveGrain).Assembly).WithReferences());

                    const string SourceStorageName = "source-storage";
                    const string DestinationStorageName = "destination-storage";
                    builder
                        .AddMigrationTools()
                        .AddMigrationGrainStorage("ArchiveStorage", o =>
                            {
                                o.SourceStorageName = SourceStorageName;
                                o.DestinationStorageName = DestinationStorageName;
                                o.Mode = GrainMigrationMode.ReadDestinationWithFallback_WriteBoth;
                            })
                        .AddAzureBlobGrainStorage(
                            name: SourceStorageName,
                            configureOptions: options =>
                                {
                                    options.ConfigureBlobServiceClient("UseDevelopmentStorage=true");
                                })
                        .AddMigrationAzureBlobGrainStorage(
                            DestinationStorageName,
                            o =>
                                {
                                    o.ContainerName = "grainstate-migrated";
                                    o.ConfigureBlobServiceClient("UseDevelopmentStorage=true");
                                });
                })
                .ConfigureServices(services =>
                {
                    services.Configure<ConsoleLifetimeOptions>(options =>
                    {
                        options.SuppressStatusMessages = true;
                    });
                })
                .ConfigureLogging(builder =>
                {
                    builder.AddConsole();
                })
                .RunConsoleAsync();
        }
    }
}
