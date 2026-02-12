using ARA.Worker.Extensions;
using Microsoft.Extensions.Hosting;

// 1. Create the builder
var builder = Host.CreateApplicationBuilder(args);

// 2. Configure Services (The "What")
// Calls your static class in Extensions/ConfigureServices.cs
builder.AddWorkerServices();

// 3. Build the Host
var host = builder.Build();

// 4. Configure Pipeline (The "How")
// Calls your static class in Extensions/ConfigurePipeline.cs
host.UseWorkerPipeline();

// 5. Run the application
host.Run();