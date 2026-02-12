using ARA.Victim.Controllers;

var builder = WebApplication.CreateBuilder(args);

// Add services to the container.
builder.Services.AddControllers();

// .NET 8 Standard Swagger Setup (Swashbuckle)
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();

var app = builder.Build();

// Configure the HTTP request pipeline.
// (We enable Swagger even in Release mode so you can see it in Minikube)
app.UseSwagger();
app.UseSwaggerUI();

app.MapControllers();

app.Run();