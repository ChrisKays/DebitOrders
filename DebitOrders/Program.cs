using DebitOrders.src.Extensions;
using DebitOrders.src.Middleware;
using DebitOrders.src.Services;

var builder = WebApplication.CreateBuilder(args);

// Add services to the container.

builder.Services.AddControllers();
// Learn more about configuring Swagger/OpenAPI at https://aka.ms/aspnetcore/swashbuckle
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();

builder.Services.Configure<RetryOptions>(builder.Configuration.GetSection(RetryOptions.SectionName));

// in-memory for now, would need a real database for production
builder.Services.AddSingleton<IInstructionStore, InMemoryInstructionStore>();
builder.Services.AddSingleton<IPartnerGateway, SimulatedPartnerGateway>();
builder.Services.AddSingleton<IInstructionSubmissionQueue, InstructionSubmissionQueue>();
builder.Services.AddHostedService<InstructionSubmissionWorker>();

// registers the mediator, handlers and validators
builder.Services.AddAppMediator(typeof(Program).Assembly);

var app = builder.Build();

// Configure the HTTP request pipeline.
if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.UseMiddleware<ExceptionHandlingMiddleware>();

app.UseHttpsRedirection();

app.UseAuthorization();

app.MapControllers();

app.Run();

// needed so the integration tests can use Program
public partial class Program { }
